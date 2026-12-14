using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace CottonTrainer
{
    public class GameMemory : IDisposable
    {
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr OpenProcess(int access, bool inherit, int pid);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool CloseHandle(IntPtr h);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool ReadProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr size, out IntPtr read);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool WriteProcessMemory(IntPtr h, IntPtr addr, byte[] buf, IntPtr size, out IntPtr written);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool VirtualProtectEx(IntPtr h, IntPtr addr, IntPtr size, uint prot, out uint old);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr VirtualAllocEx(IntPtr h, IntPtr addr, IntPtr size, uint type, uint prot);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool VirtualFreeEx(IntPtr h, IntPtr addr, IntPtr size, uint type);
        [DllImport("kernel32.dll", SetLastError = true)] static extern IntPtr VirtualQueryEx(IntPtr h, IntPtr addr, out MBI info, IntPtr len);
        [DllImport("kernel32.dll", SetLastError = true)] static extern bool FlushInstructionCache(IntPtr h, IntPtr addr, IntPtr size);
        [DllImport("ntdll.dll")] static extern int NtSuspendProcess(IntPtr h);
        [DllImport("ntdll.dll")] static extern int NtResumeProcess(IntPtr h);

        [StructLayout(LayoutKind.Sequential)]
        struct MBI
        {
            public IntPtr BaseAddress, AllocationBase;
            public uint AllocationProtect; public uint pad1;
            public IntPtr RegionSize;
            public uint State, Protect, Type, pad2;
        }

        const int PROCESS_ALL = 0x1F0FFF;
        const uint MEM_COMMIT = 0x1000, MEM_RESERVE = 0x2000, MEM_RELEASE = 0x8000, MEM_FREE = 0x10000;
        const uint PAGE_EXECUTE_READWRITE = 0x40;

        public Process Proc { get; private set; }
        public IntPtr Handle { get; private set; }
        public long Base { get; private set; }
        public int ModuleSize { get; private set; }

        const uint KnownTime = 0x6859AD47, KnownSize = 0x069D6000;
        public bool KnownBuild
        {
            get
            {
                byte[] b = Read(Base + 0x3C, 4); if (b == null) return false;
                int pe = BitConverter.ToInt32(b, 0); if (pe <= 0 || pe > 0x1000) return false;
                b = Read(Base + pe, 0x54);
                return b != null && BitConverter.ToUInt32(b, 0) == 0x4550 && BitConverter.ToUInt32(b, 8) == KnownTime && BitConverter.ToUInt32(b, 0x50) == KnownSize;
            }
        }
        public string GameDir { get { try { return System.IO.Path.GetDirectoryName(Proc.MainModule.FileName); } catch { return null; } } }

        public static GameMemory Attach(string processName) { bool denied; return Attach(processName, out denied); }
        public static GameMemory Attach(string processName, out bool denied)
        {
            denied = false;
            Process[] ps = Process.GetProcessesByName(processName);
            if (ps.Length == 0) return null;
            GameMemory m = new GameMemory();
            m.Proc = ps[0];
            m.Handle = OpenProcess(PROCESS_ALL, false, m.Proc.Id);
            if (m.Handle == IntPtr.Zero) { denied = Marshal.GetLastWin32Error() == 5; return null; }
            try
            {
                m.Base = m.Proc.MainModule.BaseAddress.ToInt64();
                m.ModuleSize = m.Proc.MainModule.ModuleMemorySize;
            }
            catch (Exception) { m.Dispose(); return null; }
            if (m.Base == 0 || m.ModuleSize < 0x1000000) { m.Dispose(); return null; }
            return m;
        }

        public bool IsAlive { get { try { return !Proc.HasExited; } catch { return false; } } }

        public Func<long, byte[], bool> LinkRead, LinkWrite;
        readonly List<long[]> own = new List<long[]>();
        public bool IsOwn(long a)
        {
            lock (own) foreach (long[] r in own) if (a >= r[0] && a < r[0] + r[1]) return true;
            return false;
        }
        public bool InModule(long a) { return a >= Base && a < Base + ModuleSize; }
        bool ViaLink(long a) { return !InModule(a) && !IsOwn(a); }

        public byte[] Read(long addr, int len)
        {
            byte[] buf = new byte[len]; IntPtr got;
            Func<long, byte[], bool> lr = LinkRead;
            if (lr != null && ViaLink(addr) && lr(addr, buf)) return buf;
            if (!ReadProcessMemory(Handle, new IntPtr(addr), buf, new IntPtr(len), out got)) return null;
            return buf;
        }

        public bool ReadDirect(long addr, byte[] buf, int len)
        {
            IntPtr got;
            return ReadProcessMemory(Handle, new IntPtr(addr), buf, new IntPtr(len), out got) && got.ToInt64() == len;
        }

        public long ReadInt64(long a) { byte[] b = Read(a, 8); return b == null ? 0 : BitConverter.ToInt64(b, 0); }
        public int ReadInt32(long a) { byte[] b = Read(a, 4); return b == null ? 0 : BitConverter.ToInt32(b, 0); }
        public float ReadFloat(long a) { byte[] b = Read(a, 4); return b == null ? 0f : BitConverter.ToSingle(b, 0); }

        public bool Write(long addr, byte[] data)
        {
            IntPtr w;
            return WriteProcessMemory(Handle, new IntPtr(addr), data, new IntPtr(data.Length), out w) && w.ToInt64() == data.Length;
        }
        public bool WriteData(long a, byte[] b)
        {
            Func<long, byte[], bool> lw = LinkWrite;
            if (lw != null && ViaLink(a)) return lw(a, b);
            return Write(a, b);
        }
        public bool WriteFloat(long a, float v) { return WriteData(a, BitConverter.GetBytes(v)); }
        public bool WriteInt32(long a, int v) { return WriteData(a, BitConverter.GetBytes(v)); }

        public bool WriteCode(long addr, byte[] data)
        {
            uint old;
            if (!VirtualProtectEx(Handle, new IntPtr(addr), new IntPtr(data.Length), PAGE_EXECUTE_READWRITE, out old)) return false;
            NtSuspendProcess(Handle);
            bool ok;
            try { ok = Write(addr, data); }
            finally { NtResumeProcess(Handle); }
            uint tmp;
            VirtualProtectEx(Handle, new IntPtr(addr), new IntPtr(data.Length), old, out tmp);
            FlushInstructionCache(Handle, new IntPtr(addr), new IntPtr(data.Length));
            return ok;
        }

        public long AllocNear(int size) { return AllocNear(size, Base, ModuleSize); }

        public long AllocNear(int size, long near, long nearSize)
        {
            long step = 0x10000;
            long lo = near - 0x60000000L, hi = near + 0x60000000L;
            for (long a = near - step; a > lo; a -= step)
            {
                long r = TryAllocAt(a, size); if (r != 0) return r;
            }
            for (long a = near + nearSize + step; a < hi; a += step)
            {
                long r = TryAllocAt(a, size); if (r != 0) return r;
            }
            return 0;
        }

        public void Suspend() { NtSuspendProcess(Handle); }
        public void Resume() { NtResumeProcess(Handle); }

        long TryAllocAt(long a, int size)
        {
            a &= ~0xFFFFL;
            MBI info;
            if (VirtualQueryEx(Handle, new IntPtr(a), out info, new IntPtr(Marshal.SizeOf(typeof(MBI)))) == IntPtr.Zero) return 0;
            if (info.State != MEM_FREE) return 0;
            IntPtr p = VirtualAllocEx(Handle, new IntPtr(a), new IntPtr(size), MEM_COMMIT | MEM_RESERVE, PAGE_EXECUTE_READWRITE);
            if (p != IntPtr.Zero) lock (own) own.Add(new long[] { p.ToInt64(), size });
            return p.ToInt64();
        }

        public void Free(long addr) { if (addr != 0) VirtualFreeEx(Handle, new IntPtr(addr), IntPtr.Zero, MEM_RELEASE); }

        public List<long> Scan(string pattern)
        {
            string[] parts = pattern.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            int[] pat = new int[parts.Length];
            for (int i = 0; i < parts.Length; i++) pat[i] = parts[i].StartsWith("?") ? -1 : Convert.ToInt32(parts[i], 16);

            List<long> hits = new List<long>();
            const int chunk = 0x100000;
            for (long off = 0; off < ModuleSize; off += chunk - pat.Length)
            {
                int len = (int)Math.Min(chunk, ModuleSize - off);
                byte[] buf = Read(Base + off, len);
                if (buf == null) continue;
                for (int i = 0; i + pat.Length <= buf.Length; i++)
                {
                    bool match = true;
                    for (int j = 0; j < pat.Length; j++)
                        if (pat[j] >= 0 && buf[i + j] != pat[j]) { match = false; break; }
                    if (match && !hits.Contains(Base + off + i)) hits.Add(Base + off + i);
                }
            }
            return hits;
        }

        public List<string> FindQwords(long[] values)
        {
            List<string> res = new List<string>();
            const int chunk = 0x100000;
            for (long off = 0; off < ModuleSize; off += chunk)
            {
                int len = (int)Math.Min(chunk, ModuleSize - off);
                byte[] buf = Read(Base + off, len);
                if (buf == null) continue;
                for (int i = 0; i + 8 <= len; i += 8)
                {
                    long v = BitConverter.ToInt64(buf, i);
                    for (int k = 0; k < values.Length; k++)
                        if (v == values[k]) res.Add(k + ":" + (off + i).ToString("X"));
                }
            }
            return res;
        }

        public void Dispose() { if (Handle != IntPtr.Zero) { CloseHandle(Handle); Handle = IntPtr.Zero; } }
    }
}
