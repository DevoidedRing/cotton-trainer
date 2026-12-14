using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;

namespace CottonTrainer
{
    public class BladeSpin : IDisposable
    {
        [DllImport("kernel32.dll")] static extern int VirtualQueryEx(IntPtr h, IntPtr a, out MBI m, int len);
        [StructLayout(LayoutKind.Sequential)]
        struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }

        const string NameHold = "holdTimeToFullCharge", NameWait = "buttonHeldTimeMin";
        const float HoldGame = 1.55f, HoldOurs = 0.005f, WaitGame = 0.15f, WaitOurs = 0f;
        const int Entry = 0x28, Around = 15;
        static readonly Dictionary<string, float[]> Names = new Dictionary<string, float[]>
        {
            { NameHold, new[] { HoldGame, HoldOurs } }, { NameWait, new[] { WaitGame, WaitOurs } },
            { "updateDecrement", new[] { 30f } }, { "maxChargeValue", new[] { 100f } }, { "idleTimeBeforeDrain", new[] { 0.75f } },
            { "idleTimeBeforeDrainWhenMaxed", new[] { 2.25f } }, { "unitTimeModifierWhenAiming", new[] { 0.6f } },
            { "buttonHeldTime", null }, { "currentDrainTime", null },
        };

        readonly GameMemory M; readonly Func<long> player; readonly Thread thread; volatile bool stop;
        public volatile bool Wanted;
        public volatile string State = "off";
        long hold, wait, scanPlayer; DateTime scanAt = DateTime.MinValue;

        public BladeSpin(GameMemory m, Func<long> player)
        {
            M = m; this.player = player;
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "blade-spin" };
        }
        public void Start() { thread.Start(); }
        void Loop() { while (!stop) { try { Tick(); } catch { } Thread.Sleep(250); } }

        public void Tick()
        {
            if (!Wanted) { Restore(); State = "off"; return; }
            long p = player(); if (p == 0) { State = "load a save"; return; }
            if (p != scanPlayer || !Valid())
            {
                if (p == scanPlayer && (DateTime.Now - scanAt).TotalSeconds < 20) { State = "getting ready…"; return; }
                State = "getting ready…";
                Restore(); hold = wait = 0;
                List<long[]> t = Scan(); if (t == null) return;
                scanAt = DateTime.Now; scanPlayer = p;
                if (t.Count != 1) return;
                hold = t[0][0]; wait = t[0][1];
            }
            Set(hold, NameHold, HoldOurs); Set(wait, NameWait, WaitOurs);
            State = "on";
        }

        bool Valid() { return hold != 0 && Is(hold, NameHold) && Is(wait, NameWait); }
        void Restore()
        {
            if (hold == 0) return;
            Set(hold, NameHold, HoldGame); Set(wait, NameWait, WaitGame);
        }
        void Set(long at, string name, float v)
        {
            if (!Is(at, name)) return;
            byte[] b = new byte[4]; if (!M.ReadDirect(at, b, 4) || BitConverter.ToSingle(b, 0) == v) return;
            M.Write(at, BitConverter.GetBytes(v));
        }
        bool Is(long at, string name) { float v; return NameAt(at, out v) == name && Allowed(name, v); }
        static bool Allowed(string name, float v)
        {
            float[] a = Names[name]; if (a == null) return true;
            foreach (float x in a) if (x == v) return true;
            return false;
        }

        string NameAt(long at, out float v)
        {
            v = 0;
            byte[] b = new byte[0x1C]; if (at <= 0x10000 || !M.ReadDirect(at, b, b.Length)) return null;
            long key = BitConverter.ToInt64(b, 0x10);
            if (BitConverter.ToInt32(b, 8) != 3 || BitConverter.ToInt32(b, 0x18) != 0x44 || key <= 0x10000 || key > 0x7FFFFFFFFFFF) return null;
            byte[] n = new byte[32]; if (!M.ReadDirect(key + 0x20, n, n.Length)) return null;
            int e = Array.IndexOf(n, (byte)0); if (e <= 0) return null;
            v = BitConverter.ToSingle(b, 0);
            return Encoding.ASCII.GetString(n, 0, e);
        }

        long[] Table(long at)
        {
            float v; if (NameAt(at, out v) != NameHold || !Allowed(NameHold, v)) return null;
            var seen = new Dictionary<string, long>();
            for (int i = -Around; i <= Around; i++)
            {
                string n = NameAt(at + i * Entry, out v); if (n == null || !Names.ContainsKey(n)) continue;
                if (seen.ContainsKey(n) || !Allowed(n, v)) return null;
                seen[n] = at + i * Entry;
            }
            return seen.Count == Names.Count ? new[] { at, seen[NameWait] } : null;
        }

        public List<long[]> Scan()
        {
            uint game = BitConverter.SingleToUInt32Bits(HoldGame), ours = BitConverter.SingleToUInt32Bits(HoldOurs);
            var found = new List<long[]>(); long a = 0x10000, total = 0; MBI m; const int chunk = 0x100000; byte[] buf = new byte[chunk];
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
                            if ((uint)q[i] == game || (uint)q[i] == ours) { long[] t = Table(b + off + i * 8L); if (t != null) found.Add(t); }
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
            try { if (M.IsAlive) Restore(); } catch { }
        }
    }
}
