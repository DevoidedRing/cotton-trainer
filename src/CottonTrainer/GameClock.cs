using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;

namespace CottonTrainer
{
    public class GameClock
    {
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetModuleHandleA(string n);
        [DllImport("kernel32.dll", CharSet = CharSet.Ansi)] static extern IntPtr GetProcAddress(IntPtr h, string n);
        [DllImport("kernel32.dll")] static extern bool QueryPerformanceCounter(out long v);

        GameMemory m;
        long site, cave, state;
        byte[] original;
        double speed = 1.0;
        public bool Installed { get; private set; }
        public string Error;

        public GameClock(GameMemory mem) { m = mem; }

        public string Install()
        {
            IntPtr fn = GetProcAddress(GetModuleHandleA("ntdll.dll"), "RtlQueryPerformanceCounter");
            if (fn == IntPtr.Zero) return Error = "RtlQueryPerformanceCounter not found";
            site = fn.ToInt64();

            byte[] mine = new byte[5];
            Marshal.Copy(fn, mine, 0, 5);
            if (mine[0] != 0x48 || mine[1] != 0x89 || mine[2] != 0x5C || mine[3] != 0x24 || mine[4] != 0x08)
                return Error = "unexpected RtlQueryPerformanceCounter prologue (Windows version not supported)";
            original = mine;

            byte[] now = m.Read(site, 5);
            if (now == null) return Error = "cannot read game's clock function";
            if (now[0] == 0xE9)
            {
                long target = site + 5 + BitConverter.ToInt32(now, 1);
                byte[] head = m.Read(target, 0x40);
                if (head != null && head[0] == 0x51 && head[1] == 0x48 && head[2] == 0x83 && head[3] == 0xEC && head[4] == 0x20 && head[5] == 0xE8)
                {
                    for (int i = 0; i + 10 <= head.Length; i++)
                        if (head[i] == 0x49 && head[i + 1] == 0xB8 && head[i + 10] == 0x4D)
                        {
                            cave = target;
                            state = BitConverter.ToInt64(head, i + 2) - 0x80;
                            long cur = m.ReadInt64(state + 0x80);
                            speed = BitConverter.ToDouble(m.Read(cur + 16, 8), 0);
                            Installed = true;
                            return null;
                        }
                }
            }
            if (now[0] == 0xE9 && !m.WriteCode(site, original)) return Error = "cannot clear another tool's clock hook";

            cave = m.AllocNear(0x1000, site, 0x1000);
            if (cave == 0) return Error = "cannot allocate memory near ntdll";
            state = cave + 0x800;

            long t; QueryPerformanceCounter(out t);
            WriteBlock(state, t, t, 1.0);
            m.Write(state + 0x80, BitConverter.GetBytes(state));

            long tramp = cave + 0x400;
            List<byte> tr = new List<byte>(original);
            tr.AddRange(new byte[] { 0xFF, 0x25, 0, 0, 0, 0 }); tr.AddRange(BitConverter.GetBytes(site + 5));
            m.Write(tramp, tr.ToArray());

            List<byte> c = new List<byte>();
            c.Add(0x51);
            c.AddRange(new byte[] { 0x48, 0x83, 0xEC, 0x20 });
            c.Add(0xE8); c.AddRange(BitConverter.GetBytes((int)(tramp - (cave + c.Count + 4))));
            c.AddRange(new byte[] { 0x48, 0x83, 0xC4, 0x20 });
            c.Add(0x59);
            c.AddRange(new byte[] { 0x85, 0xC0 });
            c.AddRange(new byte[] { 0x74, 0x00 }); int jzAt = c.Count - 1;
            c.AddRange(new byte[] { 0x48, 0x8B, 0x11 });
            c.AddRange(new byte[] { 0x49, 0xB8 }); c.AddRange(BitConverter.GetBytes(state + 0x80));
            c.AddRange(new byte[] { 0x4D, 0x8B, 0x00 });
            c.AddRange(new byte[] { 0x49, 0x2B, 0x10 });
            c.AddRange(new byte[] { 0xF2, 0x48, 0x0F, 0x2A, 0xC2 });
            c.AddRange(new byte[] { 0xF2, 0x41, 0x0F, 0x59, 0x40, 0x10 });
            c.AddRange(new byte[] { 0xF2, 0x48, 0x0F, 0x2C, 0xD0 });
            c.AddRange(new byte[] { 0x49, 0x03, 0x50, 0x08 });
            c.AddRange(new byte[] { 0x48, 0x89, 0x11 });
            c[jzAt] = (byte)(c.Count - (jzAt + 1));
            c.Add(0xC3);
            m.Write(cave, c.ToArray());

            long rel = cave - (site + 5);
            if (rel > int.MaxValue || rel < int.MinValue) return Error = "clock cave too far";
            byte[] patch = new byte[5]; patch[0] = 0xE9; Array.Copy(BitConverter.GetBytes((int)rel), 0, patch, 1, 4);
            if (!m.WriteCode(site, patch)) return Error = "cannot hook the game's clock";
            Installed = true;
            return null;
        }

        void WriteBlock(long at, long baseReal, long baseFake, double s)
        {
            byte[] b = new byte[24];
            Array.Copy(BitConverter.GetBytes(baseReal), 0, b, 0, 8);
            Array.Copy(BitConverter.GetBytes(baseFake), 0, b, 8, 8);
            Array.Copy(BitConverter.GetBytes(s), 0, b, 16, 8);
            m.Write(at, b);
        }

        public double Speed { get { return speed; } }

        public void SetSpeed(double s)
        {
            if (!Installed || s <= 0) return;
            m.Suspend();
            try
            {
                long real; QueryPerformanceCounter(out real);
                long cur = m.ReadInt64(state + 0x80);
                long baseReal = m.ReadInt64(cur), baseFake = m.ReadInt64(cur + 8);
                long fakeNow = baseFake + (long)((real - baseReal) * speed);
                long next = (cur == state) ? state + 0x40 : state;
                WriteBlock(next, real, fakeNow, s);
                m.Write(state + 0x80, BitConverter.GetBytes(next));
                speed = s;
            }
            finally { m.Resume(); }
        }

        public void Release() { SetSpeed(1.0); }
    }
}
