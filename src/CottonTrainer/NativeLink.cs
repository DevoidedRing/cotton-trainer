using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.MemoryMappedFiles;
using System.Runtime.InteropServices;
using System.Threading;

namespace CottonTrainer
{
    public unsafe class NativeLink : IDisposable
    {
        public const uint MAGIC = 0x564E4843, VERSION = 1;
        const int CMD_COUNT = 256, CMD_DATA = 48, SLOT_COUNT = 1024, SLOT_DATA = 0x200;
        const int OFF_CMDS = 0x1000, OFF_SLOTS = 0x5000, SLOT_SIZE = 0x230;
        const int MAP_SIZE = OFF_SLOTS + SLOT_COUNT * SLOT_SIZE;

        const int H_MAGIC = 0x00, H_VERSION = 0x04, H_FRAME = 0x08, H_PLAYER = 0x10, H_FRAMETICK = 0x18, H_TICKMS = 0x20,
                  H_CMDFAULTS = 0x28, H_READFAULTS = 0x2C, H_BUSY = 0x30, H_LOADEDAS = 0x34, H_ENABLED = 0x38,
                  H_HEAD = 0x48, H_TAIL = 0x4C;
        const int S_ACTIVE = 0x00, S_LEN = 0x04, S_ADDR = 0x08, S_SEQ = 0x10, S_OK = 0x14, S_GEN = 0x18, S_DATAGEN = 0x1C,
                  S_FRAME = 0x20, S_DATA = 0x30;

        readonly MemoryMappedFile map; readonly MemoryMappedViewAccessor view; readonly byte* p;
        readonly object gate = new object();
        readonly Dictionary<long, int> slotOf = new Dictionary<long, int>();
        readonly long[] slotKey = new long[SLOT_COUNT];
        readonly long[] slotUsed = new long[SLOT_COUNT];
        readonly Stopwatch sweep = Stopwatch.StartNew();
        bool disposed;

        public long FrameTick { get { return Volatile.Read(ref *(long*)(p + H_FRAMETICK)); } }
        public long Frame { get { return Volatile.Read(ref *(long*)(p + H_FRAME)); } }
        public int LoadedAs { get { return *(int*)(p + H_LOADEDAS); } }
        public int CmdFaults { get { return *(int*)(p + H_CMDFAULTS); } }
        public int ReadFaults { get { return *(int*)(p + H_READFAULTS); } }
        public long ServedReads, FallbackReads, QueuedWrites;

        public bool Live
        {
            get
            {
                long t = Volatile.Read(ref *(long*)(p + H_TICKMS));
                return t != 0 && Environment.TickCount64 - t < 250;
            }
        }

        NativeLink(MemoryMappedFile m, MemoryMappedViewAccessor v)
        {
            map = m; view = v; byte* b = null;
            view.SafeMemoryMappedViewHandle.AcquirePointer(ref b);
            p = b + view.PointerOffset;
        }

        static string MapName(int pid) { return @"Local\CottonHubNative." + pid; }

        public static NativeLink Open(int pid)
        {
            MemoryMappedFile m = null; MemoryMappedViewAccessor v = null;
            try
            {
                m = MemoryMappedFile.OpenExisting(MapName(pid), MemoryMappedFileRights.ReadWrite);
                v = m.CreateViewAccessor(0, MAP_SIZE, MemoryMappedFileAccess.ReadWrite);
                NativeLink l = new NativeLink(m, v);
                if (*(uint*)(l.p + H_MAGIC) != MAGIC || *(uint*)(l.p + H_VERSION) != VERSION || l.FrameTick == 0) { l.Unmap(); return null; }
                return l;
            }
            catch { if (v != null) v.Dispose(); if (m != null) m.Dispose(); return null; }
        }

        public void SetEnabled(bool on) { Volatile.Write(ref *(int*)(p + H_ENABLED), on ? 1 : 0); }

        public bool Write(long addr, byte[] data)
        {
            if (data == null || data.Length == 0 || data.Length > CMD_DATA || disposed) return false;
            lock (gate)
            {
                uint head = Volatile.Read(ref *(uint*)(p + H_HEAD)), tail = Volatile.Read(ref *(uint*)(p + H_TAIL));
                if (head - tail >= CMD_COUNT - 1) return false;
                byte* c = p + OFF_CMDS + (head % CMD_COUNT) * 0x40;
                *(uint*)(c + 0) = (uint)data.Length;
                *(long*)(c + 8) = addr;
                Marshal.Copy(data, 0, (IntPtr)(c + 0x10), data.Length);
                Thread.MemoryBarrier();
                Volatile.Write(ref *(uint*)(p + H_HEAD), head + 1);
                QueuedWrites++;
                return true;
            }
        }

        public bool Read(long addr, byte[] buf)
        {
            int len = buf.Length;
            if (len == 0 || len > SLOT_DATA || disposed) return false;
            long key = addr * 1024 + len, now = Environment.TickCount64;
            int i;
            lock (gate)
            {
                if (sweep.ElapsedMilliseconds > 1000) { Sweep(now); sweep.Restart(); }
                if (!slotOf.TryGetValue(key, out i))
                {
                    i = FreeSlot(now);
                    if (i >= 0) Assign(i, key, addr, len);
                    FallbackReads++;
                    return false;
                }
                slotUsed[i] = now;
            }
            if (!Live) { FallbackReads++; return false; }
            byte* s = p + OFF_SLOTS + i * SLOT_SIZE;
            uint seq1 = Volatile.Read(ref *(uint*)(s + S_SEQ));
            if ((seq1 & 1) != 0) { FallbackReads++; return false; }
            Thread.MemoryBarrier();
            bool good = *(uint*)(s + S_OK) == 1 && *(uint*)(s + S_DATAGEN) == *(uint*)(s + S_GEN)
                        && *(long*)(s + S_ADDR) == addr && *(uint*)(s + S_LEN) == (uint)len
                        && Frame - *(long*)(s + S_FRAME) <= 2;
            if (good) Marshal.Copy((IntPtr)(s + S_DATA), buf, 0, len);
            Thread.MemoryBarrier();
            if (!good || Volatile.Read(ref *(uint*)(s + S_SEQ)) != seq1) { FallbackReads++; return false; }
            ServedReads++;
            return true;
        }

        void Assign(int i, long key, long addr, int len)
        {
            byte* s = p + OFF_SLOTS + i * SLOT_SIZE;
            Volatile.Write(ref *(uint*)(s + S_ACTIVE), 0);
            *(long*)(s + S_ADDR) = addr;
            *(uint*)(s + S_LEN) = (uint)len;
            Thread.MemoryBarrier();
            Volatile.Write(ref *(uint*)(s + S_GEN), *(uint*)(s + S_GEN) + 1);
            Thread.MemoryBarrier();
            Volatile.Write(ref *(uint*)(s + S_ACTIVE), 1);
            slotOf[key] = i; slotKey[i] = key; slotUsed[i] = Environment.TickCount64;
        }

        int FreeSlot(long now)
        {
            for (int i = 0; i < SLOT_COUNT; i++) if (slotKey[i] == 0) return i;
            int old = -1; long oldest = long.MaxValue;
            for (int i = 0; i < SLOT_COUNT; i++) if (slotUsed[i] < oldest) { oldest = slotUsed[i]; old = i; }
            if (old < 0 || now - oldest < 2000) return -1;
            Release(old);
            return old;
        }

        void Release(int i)
        {
            Volatile.Write(ref *(uint*)(p + OFF_SLOTS + i * SLOT_SIZE + S_ACTIVE), 0);
            slotOf.Remove(slotKey[i]); slotKey[i] = 0; slotUsed[i] = 0;
        }

        void Sweep(long now)
        {
            for (int i = 0; i < SLOT_COUNT; i++) if (slotKey[i] != 0 && now - slotUsed[i] > 3000) Release(i);
        }

        public int ActiveSlots { get { lock (gate) return slotOf.Count; } }

        void Unmap() { disposed = true; view.SafeMemoryMappedViewHandle.ReleasePointer(); view.Dispose(); map.Dispose(); }

        public void Dispose()
        {
            if (disposed) return; disposed = true;
            try { SetEnabled(false); } catch { }
        }
    }
}
