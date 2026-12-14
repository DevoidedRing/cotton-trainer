using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace CottonTrainer
{
    public class RealmShift : IDisposable
    {
        [DllImport("kernel32.dll")] static extern int VirtualQueryEx(IntPtr h, IntPtr a, out MBI m, int len);
        [StructLayout(LayoutKind.Sequential)]
        struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }

        const float Mark = 4823.25f;
        const int Beat = 5, Version = 6, HubBeat = 7, Want = 8, Active = 9, Slowed = 14, Count = 16;
        public const int ModeBuff = 1, ModeSlow = 2;

        readonly GameMemory M; readonly Func<long> player; readonly Func<bool> running; readonly Thread thread; volatile bool stop;
        public volatile bool Wanted;
        public volatile int Mode = ModeBuff;
        public volatile string State = "off";
        long link; float lastBeat = -1, hub; DateTime beatAt, onAt, scanAt = DateTime.MinValue; long scanPlayer;
        List<long> tables = new List<long>();

        public RealmShift(GameMemory m, Func<long> player, Func<bool> running)
        {
            M = m; this.player = player; this.running = running;
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "realmshift" };
        }
        public static bool ScriptInstalled(string gameDir)
        {
            try
            {
                if (gameDir == null) return false;
                string f = System.IO.Path.Combine(gameDir, "mod", "int9", "gameart", "scripts", "characters", "heroa00", "main.lua");
                return System.IO.File.Exists(f) && System.IO.File.ReadAllText(f).Contains("4823.25");
            }
            catch { return false; }
        }

        public void Start() { thread.Start(); }
        void Loop() { while (!stop) { try { Tick(); } catch { } Thread.Sleep(120); } }

        void Tick()
        {
            float[] v = link != 0 ? Values(link) : null;
            if (link != 0 && v == null) { tables.Remove(link); link = 0; }
            if (v != null && v[Beat] != lastBeat) { lastBeat = v[Beat]; beatAt = DateTime.Now; }

            if (!Wanted)
            {
                if (v != null && v[Want] != 0) Write(Want, 0);
                State = "off"; return;
            }
            if (player() == 0) { State = "load a save"; return; }
            bool beating = v != null && (DateTime.Now - beatAt).TotalSeconds < 3;
            if (!beating)
            {
                if (!running()) { State = "paused"; return; }
                State = "starting…";
                if (!Find()) return;
                v = Values(link); if (v == null) return;
            }
            hub = (hub + 1) % 100000; Write(HubBeat, hub + 1);
            if (v[Active] == 1 || v[Want] != Mode) onAt = DateTime.Now;
            if (Mode == ModeBuff && v[Want] == Mode && (v[Active] == 2 || (DateTime.Now - onAt).TotalSeconds > 3)) { Mode = ModeSlow; onAt = DateTime.Now; }
            if (v[Want] != Mode) Write(Want, Mode);
            State = v[Active] == 1 ? (Mode == ModeSlow ? "on · " + (int)v[Slowed] + " slowed" : "on") : v[Active] == 2 ? "not working" : "starting…";
        }

        bool Find()
        {
            if (Pick()) return true;
            if (player() == scanPlayer && (DateTime.Now - scanAt).TotalSeconds < 30) { if (tables.Count == 0) State = "restart the game"; return false; }
            State = "starting…"; scanPlayer = player();
            List<long> t = Scan(); scanAt = DateTime.Now;
            if (t == null) return false;
            tables = t;
            return Pick();
        }
        bool Pick()
        {
            var first = new Dictionary<long, float>();
            foreach (long a in tables) { float[] v = Values(a); if (v != null) first[a] = v[Beat]; }
            if (first.Count == 0) return false;
            Thread.Sleep(150);
            foreach (KeyValuePair<long, float> kv in first)
            {
                float[] v = Values(kv.Key);
                if (v != null && v[Beat] != kv.Value) { link = kv.Key; lastBeat = v[Beat]; beatAt = DateTime.Now; return true; }
            }
            return false;
        }

        float[] Values(long a)
        {
            byte[] b = new byte[Count * 16]; if (!M.ReadDirect(a, b, b.Length)) return null;
            float[] v = new float[Count + 1];
            for (int i = 0; i < Count; i++) { if (BitConverter.ToInt32(b, i * 16 + 8) != 3) return null; v[i + 1] = BitConverter.ToSingle(b, i * 16); }
            return v[1] == Mark && v[2] == Mark * 3 && v[3] == Mark * 5 && v[4] == Mark * 7 && v[Version] == 1 ? v : null;
        }
        void Write(int index, float value) { if (Values(link) != null) M.Write(link + (index - 1) * 16, BitConverter.GetBytes(value)); }

        List<long> Scan()
        {
            uint mark = BitConverter.SingleToUInt32Bits(Mark);
            var found = new List<long>(); long a = 0x10000, total = 0; MBI m; const int chunk = 0x100000; byte[] buf = new byte[chunk];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (a < 0x7FFFFFFFFFFF && VirtualQueryEx(M.Handle, new IntPtr(a), out m, Marshal.SizeOf(typeof(MBI))) != 0)
            {
                long b = m.Base.ToInt64(), s = m.Size.ToInt64(); if (s <= 0) break;
                if (m.State == 0x1000 && m.Protect == 0x04 && m.Type == 0x20000 && s < 0x80000000L)
                    for (long off = 0; off < s; off += chunk)
                    {
                        if (stop || !Wanted) return null;
                        int len = (int)Math.Min(chunk, s - off);
                        if (!M.ReadDirect(b + off, buf, len)) continue;
                        ReadOnlySpan<ulong> q = MemoryMarshal.Cast<byte, ulong>(new ReadOnlySpan<byte>(buf, 0, len & ~7));
                        for (int i = 0; i < q.Length; i++)
                            if ((uint)q[i] == mark && Values(b + off + i * 8L) != null) found.Add(b + off + i * 8L);
                        total += len;
                        double ahead = total / 1073741824.0 - clock.Elapsed.TotalSeconds;
                        if (ahead > 0.002) Thread.Sleep((int)Math.Min(250, Math.Ceiling(ahead * 1000)));
                    }
                a = b + s;
            }
            return found;
        }

        public void Dispose()
        {
            Wanted = false; stop = true;
            if (thread.IsAlive) thread.Join(3000);
            try { if (M.IsAlive && link != 0) Write(Want, 0); } catch { }
        }
    }
}
