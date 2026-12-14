using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading;

namespace CottonTrainer
{
    public class SpearTweaks : IDisposable
    {
        [DllImport("kernel32.dll")] static extern int VirtualQueryEx(IntPtr h, IntPtr a, out MBI m, int len);
        [StructLayout(LayoutKind.Sequential)]
        struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }

        const long KeyRate = unchecked((long)0xBB40116D50729C53), KeyCount = unchecked((long)0xB398A4D443E37A4E);
        const long SkillCheck = 0x014BAA9043ACBB11, SkillSwift = 0x676491E2C8F90E4C, SkillThrow = unchecked((long)0xDDFCCF6EB58F9F16);
        public const int MaxStuck = 10;
        const int PreKey = 0x10, RecLen = 0x60;
        static readonly byte[] CapOrig = { 8, 7, 6, 5 };

        class Win
        {
            public uint Orig, New; public byte[] Tail; public int MoveId;
            public long At;
            public Win(uint orig, uint now, int moveId, string tail) { Orig = orig; New = now; MoveId = moveId; Tail = Convert.FromHexString(tail.Replace(" ", "")); }
        }
        const string TailThrow = "00000000 4600FFFF 00BC662600C000BC 00BC003C663A0000 00BC1E0008000007", TailWind = "00000000 0A00FFFF 00BC004000C000BC 00BC003C663A0000 00BC1E0008000008";
        readonly Win[] wins =
        {
            new Win(0x37333400, 0x2FAE0000, 14, "00000000 0100000040000000" + TailThrow),
            new Win(0x3C003733, 0x3C002FAE, 14, "00000000 0104000040000000" + TailThrow),
            new Win(0x49800000, 0x45000000, 93, "00000000 0108000000000000" + TailWind),
            new Win(0x3C004980, 0x3C004500, 93, "00000000 010C000000000000" + TailWind),
        };
        bool winsOn, winsMissing;
        public volatile int MiniSpears = 7;

        class Rec { public long Key; public bool Counter; public float Rate; public long Min; public ushort Start; }

        readonly GameMemory M; readonly Func<long> player;
        readonly Thread thread; volatile bool stop;
        public volatile bool MoreSpears, FastThrow, Minigun;
        public Action<bool> ArmMinigun;
        bool armed;
        public volatile float Speed = 2f;
        public volatile string State = "off";
        List<Rec> recs = new List<Rec>(); bool recsOn; long scanPlayer; DateTime lastScan = DateTime.MinValue;
        long capList; string capState = "", speedState = "";

        public SpearTweaks(GameMemory m, Func<long> playerOf)
        {
            M = m; player = playerOf;
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "spear" };
        }
        public void Start() { thread.Start(); }

        void Loop()
        {
            while (!stop)
            {
                try { Tick(); } catch { }
                for (int i = 0; i < 6 && !stop; i++) { try { Arm(Minigun && SpearInHand(player())); } catch { } Thread.Sleep(100); }
            }
        }

        void Arm(bool on) { if (on == armed) return; armed = on; Action<bool> a = ArmMinigun; if (a != null) a(on); }
        bool SpearInHand(long p) { return p != 0 && CurrentWeapon(p) == "Spear"; }
        public string CurrentWeapon(long p)
        {
            long w = Q(p + 0x6660); if (w == 0) return "";
            int n = I(w + 0x310); if (n <= 0 || n > 16) return "";
            for (int i = 0; i < n; i++)
            {
                long o = Q(w + 0x210 + i * 16L), d = o == 0 ? 0 : Q(o + 8), s = d == 0 ? 0 : Q(d + 0xA0);
                byte[] b = s == 0 ? null : R(s, 16); if (b == null || b[0] == 0) continue;
                int e = Array.IndexOf(b, (byte)0);
                return System.Text.Encoding.ASCII.GetString(b, 0, e < 0 ? b.Length : e);
            }
            return "";
        }

        bool WantCap { get { return MoreSpears || Minigun; } }
        bool WantSpeed { get { return FastThrow || Minigun; } }
        public void Tick()
        {
            long p = player();
            capState = speedState = "";
            int cap = Minigun ? Math.Max(3, Math.Min(MaxStuck, MiniSpears)) : MaxStuck;
            if (WantCap) capState = p == 0 ? "load a save" : ApplyCap(p, cap) ? cap + " spears" : "spear not unlocked";
            else RestoreCap();
            if (WantSpeed) speedState = ApplySpeed(p);
            else if (recsOn) RestoreSpeed();
            if (Minigun && recs.Count > 0) speedState = ApplyWins() ? "minigun" : speedState;
            else if (winsOn) RestoreWins();
            State = !WantCap && !WantSpeed ? "off" : capState + (capState != "" && speedState != "" ? " · " : "") + speedState;
        }

        long FindCap(long p)
        {
            long w = Q(p + 0x6660); if (w == 0) return 0;
            int n = I(w + 0x208); if (n <= 0 || n > 16) return 0;
            for (int i = 0; i < n; i++)
            {
                long o = Q(w + 0x10 + i * 0x20L); if (o == 0) continue;
                long d = Q(o + 8); if (d == 0 || I(d + 0x1C) != 7 || I(d + 0x68) != 4) continue;
                long l = Q(d + 0x60);
                return CapOk(l) ? l : 0;
            }
            return 0;
        }
        bool CapOk(long l)
        {
            byte[] b = R(l, 64); if (b == null) return false;
            bool orig = true, ours = true;
            for (int i = 0; i < 4; i++)
            {
                if ((BitConverter.ToInt64(b, i * 16) == 0) != (i == 3)) return false;
                if (b[i * 16 + 8] != CapOrig[i]) orig = false;
                if ((b[i * 16 + 8] < 3 || b[i * 16 + 8] > MaxStuck)) ours = false;
            }
            return orig || ours;
        }
        bool ApplyCap(long p, int cap)
        {
            long l = FindCap(p); if (l == 0) return false;
            for (int i = 0; i < 4; i++) { byte[] b = R(l + i * 16 + 8, 1); if (b != null && b[0] != cap) M.Write(l + i * 16 + 8, new[] { (byte)cap }); }
            capList = l; return true;
        }
        void RestoreCap()
        {
            if (capList == 0) return;
            if (CapOk(capList)) for (int i = 0; i < 4; i++) M.Write(capList + i * 16 + 8, new[] { CapOrig[i] });
            capList = 0;
        }

        string ApplySpeed(long p)
        {
            if (p == 0) return "load a save";
            bool bad = recs.Count == 0 || p != scanPlayer;
            foreach (Rec r in recs) if (Parse(r.Key) == null) bad = true;
            if (Minigun) foreach (Win w in wins) if (w.At != 0 ? !WinOk(w, w.At) : !winsMissing) bad = true;
            if (bad)
            {
                if ((DateTime.Now - lastScan).TotalSeconds < 20) { if (recs.Count == 0) return "getting ready…"; }
                else
                {
                    State = "getting ready…";
                    var found = ScanRecords(); lastScan = DateTime.Now;
                    if (found == null) return "stopped";
                    recs = found; scanPlayer = p;
                    winsMissing = false; foreach (Win w in wins) if (w.At == 0) winsMissing = true;
                }
            }
            if (recs.Count < 5) return "getting ready…";
            float want = Math.Max(1f, Math.Min(4f, Minigun ? 4f : Speed));
            foreach (Rec r in recs)
            {
                if (Parse(r.Key) == null) continue;
                if (!r.Counter)
                {
                    if (F(r.Key + 8) != want) M.Write(r.Key + 8, BitConverter.GetBytes(want));
                    if (r.Min <= 2 && r.Rate < 1.2f && Q(r.Key + 0x20) != 0) M.Write(r.Key + 0x20, BitConverter.GetBytes(0L));
                    if (r.Start != 0) M.Write(r.Key - 0xC, new byte[] { 0, 0 });
                }
                if (Q(r.Key + 0x48) != SkillThrow) M.Write(r.Key + 0x48, BitConverter.GetBytes(SkillThrow));
            }
            recsOn = true;
            return "throws ×" + want.ToString("0.##");
        }

        void RestoreSpeed()
        {
            foreach (Rec r in recs)
            {
                if (Parse(r.Key) == null) continue;
                M.Write(r.Key + 0x48, BitConverter.GetBytes(SkillSwift));
                if (r.Counter) continue;
                M.Write(r.Key + 8, BitConverter.GetBytes(r.Rate));
                M.Write(r.Key + 0x20, BitConverter.GetBytes(r.Min));
                M.Write(r.Key - 0xC, BitConverter.GetBytes(r.Start));
            }
            recsOn = false;
        }

        Rec Parse(long key)
        {
            byte[] b = R(key - PreKey, RecLen); if (b == null) return null;
            Func<int, long> q = o => BitConverter.ToInt64(b, PreKey + o);
            long skill = q(0x48);
            if (skill != SkillSwift && skill != SkillThrow) return null;
            if (q(0x10) != 0x0000000F00000007 || q(0x18) != 0x481 || q(0x30) != 0x481 || q(0x38) != 2 || q(0x40) != SkillCheck) return null;
            long min = q(0x20), max = q(0x28);
            if (q(0) == KeyCount) return q(8) == 0x0000000304810001 && min == 4 && max == 4 ? new Rec { Key = key, Counter = true } : null;
            if (q(0) != KeyRate || BitConverter.ToInt32(b, PreKey + 0xC) != 0x00010100) return null;
            float rate = BitConverter.ToSingle(b, PreKey + 8); if (!(rate >= 1f && rate <= 4f)) return null;
            ushort end = BitConverter.ToUInt16(b, PreKey - 0xA), start = BitConverter.ToUInt16(b, PreKey - 0xC);
            var r = new Rec { Key = key };
            if (end == 0x4E40) r.Start = 0x4840; else if (end == 0x4980) r.Start = 0; else return null;
            if (start != r.Start && start != 0) return null;
            bool normal = end == 0x4E40;
            if (max == (normal ? 2 : 1)) { r.Rate = 1.15f; r.Min = max; }
            else if (max == 4) { r.Rate = 1.35f; r.Min = normal ? 3 : 2; }
            else return null;
            return min == r.Min || min == 0 ? r : null;
        }

        bool WinOk(Win w, long at)
        {
            byte[] b = R(at, 0x48); if (b == null || BitConverter.ToInt64(b, 0x10) != 0) return false;
            uint v = BitConverter.ToUInt32(b, 0x18); if (v != w.Orig && v != w.New) return false;
            for (int i = 0; i < w.Tail.Length; i++) if (b[0x1C + i] != w.Tail[i]) return false;
            long m = BitConverter.ToInt64(b, 0);
            return m > 0x10000 && Q(m) == m + 0x80 && I(m + 8) == w.MoveId;
        }
        bool ApplyWins()
        {
            foreach (Win w in wins) if (w.At == 0 || !WinOk(w, w.At)) return false;
            if (Q(wins[0].At) != Q(wins[1].At) || Q(wins[2].At) != Q(wins[3].At)) return false;
            winsOn = true;
            foreach (Win w in wins) if ((uint)I(w.At + 0x18) != w.New) M.Write(w.At + 0x18, BitConverter.GetBytes(w.New));
            return true;
        }
        void RestoreWins()
        {
            foreach (Win w in wins) if (w.At != 0 && WinOk(w, w.At)) M.Write(w.At + 0x18, BitConverter.GetBytes(w.Orig));
            winsOn = false;
        }

        List<Rec> ScanRecords()
        {
            var hits = new List<long>[wins.Length]; for (int i = 0; i < hits.Length; i++) hits[i] = new List<long>();
            var found = new List<Rec>(); long a = 0x10000, total = 0; MBI m; const int chunk = 0x100000; byte[] buf = new byte[chunk];
            var clock = System.Diagnostics.Stopwatch.StartNew();
            while (a < 0x7FFFFFFFFFFF && VirtualQueryEx(M.Handle, new IntPtr(a), out m, Marshal.SizeOf(typeof(MBI))) != 0)
            {
                long b = m.Base.ToInt64(), s = m.Size.ToInt64(); if (s <= 0) break;
                if (m.State == 0x1000 && m.Protect == 0x04 && m.Type == 0x20000 && s < 0x80000000L)
                    for (long off = 0; off < s; off += chunk)
                    {
                        if (stop || !WantSpeed) return null;
                        int len = (int)Math.Min(chunk, s - off);
                        if (!M.ReadDirect(b + off, buf, len)) continue;
                        ReadOnlySpan<long> q = MemoryMarshal.Cast<byte, long>(new ReadOnlySpan<byte>(buf, 0, len & ~7));
                        for (int i = 0; i < q.Length; i++)
                        {
                            if (q[i] == KeyRate || q[i] == KeyCount) { Rec r = Parse(b + off + i * 8L); if (r != null) found.Add(r); }
                            else if ((ulong)q[i] - 1 < 0x4A000000UL)
                                for (int k = 0; k < wins.Length; k++)
                                    if ((uint)q[i] == wins[k].Orig || (uint)q[i] == wins[k].New) { long at = b + off + i * 8L - 0x18; if (WinOk(wins[k], at)) hits[k].Add(at); }
                        }
                        total += len;
                        double ahead = total / 1073741824.0 - clock.Elapsed.TotalSeconds;
                        if (ahead > 0.002) Thread.Sleep((int)Math.Min(250, Math.Ceiling(ahead * 1000)));
                    }
                a = b + s;
            }
            for (int k = 0; k < wins.Length; k++) wins[k].At = hits[k].Count == 1 ? hits[k][0] : 0;
            return found;
        }

        byte[] R(long a, int n) { byte[] b = new byte[n]; return a > 0x10000 && M.ReadDirect(a, b, n) ? b : null; }
        long Q(long a) { byte[] b = R(a, 8); return b == null ? 0 : BitConverter.ToInt64(b, 0); }
        int I(long a) { byte[] b = R(a, 4); return b == null ? 0 : BitConverter.ToInt32(b, 0); }
        float F(long a) { byte[] b = R(a, 4); return b == null ? 0 : BitConverter.ToSingle(b, 0); }

        public void Dispose()
        {
            stop = true;
            if (thread.IsAlive) thread.Join(3000);
            try { if (M.IsAlive) { Arm(false); if (winsOn) RestoreWins(); RestoreCap(); if (recsOn) RestoreSpeed(); } } catch { }
        }
    }
}
