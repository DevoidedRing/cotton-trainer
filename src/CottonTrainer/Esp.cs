using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CottonTrainer
{
    public enum EspKind { Raven, Chest, Nornir, Breakable, Loot, Secret, Artifact }

    public class EspItem
    {
        public long Addr; public string Name; public EspKind Kind; public string Label;
        public float X, Y, Z; public volatile bool Valid; public long ReadAt = -100000;
        public long StateAddr;
        public bool PickupRule;
        public long SmokeAddr;
        public EspItem Parent;
        public volatile bool Opened;
    }

    public class EspScanner : IDisposable
    {
        [DllImport("kernel32.dll")] static extern bool ReadProcessMemory(IntPtr h, IntPtr a, byte[] b, IntPtr n, out IntPtr r);
        [DllImport("kernel32.dll")] static extern int VirtualQueryEx(IntPtr h, IntPtr a, out MBI m, int len);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(IntPtr h, out uint pid);
        [StructLayout(LayoutKind.Sequential)]
        struct MBI { public IntPtr Base, AllocBase; public uint AllocProtect; public IntPtr Size; public uint State, Protect, Type; }

        public const long VT_NODE = 0x1D8DD28, VT_SOUND = 0x1D98EB8, VT_CAMERA = 0x1D9EF70;
        const int Chunk = 0x100000, Workers = 2;
        const long ReadBudget = 512L << 20;
        const double FullEverySec = 90, FullMinSec = 20, FullMoveM = 80, EmptyRetrySec = 30;

        readonly GameMemory M; readonly long vtNode, vtSound, vtCam;
        Thread thread; volatile bool stop;
        public volatile bool Enabled, RescanNow;
        public volatile List<EspItem> Items = new List<EspItem>();
        public volatile long[] Cameras = new long[0];
        public volatile string State = "off";
        public Func<long> Player;
        readonly Dictionary<long, long[]> hot = new Dictionary<long, long[]>();
        readonly byte[][] bufs = new byte[Workers][];
        public double LastScanMs;
        DateTime lastFull = DateTime.MinValue;
        float fullX, fullY, fullZ; bool fullPosOk;

        public EspScanner(GameMemory m)
        {
            M = m; vtNode = m.Base + VT_NODE; vtSound = m.Base + VT_SOUND; vtCam = m.Base + VT_CAMERA;
            for (int i = 0; i < Workers; i++) bufs[i] = new byte[Chunk];
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "esp-scan" };
            thread.Start();
        }

        public void Dispose() { stop = true; }

        bool InFront()
        {
            try
            {
                uint pid; GetWindowThreadProcessId(GetForegroundWindow(), out pid);
                return pid != 0 && (pid == (uint)M.Proc.Id || pid == (uint)Environment.ProcessId);
            }
            catch { return true; }
        }

        bool PlayerPos(out float x, out float y, out float z)
        {
            x = y = z = 0;
            Func<long> f = Player; long p = f != null ? f() : 0; if (p == 0) return false;
            return WorldPos(M, p, out x, out y, out z);
        }

        public static bool WorldPos(GameMemory m, long p, out float x, out float y, out float z)
        {
            x = y = z = 0; if (p == 0) return false;
            byte[] l = m.Read(p + 0x50, 12); if (l == null) return false;
            x = F(l, 0); y = F(l, 4); z = F(l, 8);
            byte[] a = m.Read(p + 8, 8); long node = a == null ? 0 : BitConverter.ToInt64(a, 0);
            byte[] b = node < 0x10000 ? null : m.Read(node, 0x130);
            if (b != null && BitConverter.ToInt64(b, 0) == m.Base + VT_NODE && IsRotation(b)) ToWorld(b, x, y, z, out x, out y, out z);
            return !float.IsNaN(x) && !float.IsNaN(y) && !float.IsNaN(z) && Math.Abs(x) < 1e5f;
        }
        static bool IsRotation(byte[] b)
        {
            for (int o = 0xF0; o < 0x120; o += 0x10)
            {
                float r = F(b, o) * F(b, o) + F(b, o + 4) * F(b, o + 4) + F(b, o + 8) * F(b, o + 8);
                if (!(r > 0.9f && r < 1.1f)) return false;
            }
            return true;
        }
        static void ToWorld(byte[] b, float lx, float ly, float lz, out float x, out float y, out float z)
        {
            x = lx * F(b, 0xF0) + ly * F(b, 0x100) + lz * F(b, 0x110) + F(b, 0x120);
            y = lx * F(b, 0xF4) + ly * F(b, 0x104) + lz * F(b, 0x114) + F(b, 0x124);
            z = lx * F(b, 0xF8) + ly * F(b, 0x108) + lz * F(b, 0x118) + F(b, 0x128);
        }

        bool NeedFull()
        {
            double since = (DateTime.Now - lastFull).TotalSeconds;
            int hotCount; lock (hot) hotCount = hot.Count;
            if (hotCount == 0) return since > EmptyRetrySec;
            if (since > FullEverySec) return true;
            if (since < FullMinSec) return false;
            if (Items.Count == 0) return true;
            if (!fullPosOk) return false;
            float x, y, z; if (!PlayerPos(out x, out y, out z)) return false;
            float dx = x - fullX, dy = y - fullY, dz = z - fullZ;
            return dx * dx + dy * dy + dz * dz > FullMoveM * FullMoveM;
        }

        void Loop()
        {
            while (!stop)
            {
                if (Enabled && (RescanNow || InFront()))
                {
                    try
                    {
                        bool full = RescanNow || NeedFull();
                        RescanNow = false;
                        if (Items.Count == 0) State = "searching…";
                        var sw = System.Diagnostics.Stopwatch.StartNew();
                        Scan(full);
                        LastScanMs = sw.Elapsed.TotalMilliseconds;
                        if (full) { lastFull = DateTime.Now; fullPosOk = PlayerPos(out fullX, out fullY, out fullZ); }
                        int hc; lock (hot) hc = hot.Count;
                        if (Enabled) State = Items.Count + " found";
                    }
                    catch { State = "not working"; }
                }
                else if (Enabled && Items.Count > 0) State = "paused";
                for (int i = 0; i < 20 && !stop && !RescanNow; i++) { Thread.Sleep(250); if (!Enabled) { lastFull = DateTime.MinValue; lock (hot) hot.Clear(); } }
            }
        }

        List<long[]> Regions()
        {
            var r = new List<long[]>(); long a = 0x10000; MBI m;
            while (a < 0x7FFFFFFFFFFF && VirtualQueryEx(M.Handle, new IntPtr(a), out m, Marshal.SizeOf(typeof(MBI))) != 0)
            {
                long b = m.Base.ToInt64(), s = m.Size.ToInt64();
                if (m.State == 0x1000 && m.Protect == 0x04 && m.Type == 0x20000 && s < 0x80000000L) r.Add(new long[] { b, s });
                a = b + s;
                if (s <= 0) break;
            }
            return r;
        }

        void Scan(bool full)
        {
            var chunks = new List<long[]>();
            if (full)
            {
                foreach (long[] reg in Regions())
                    for (long off = 0; off < reg[1]; off += Chunk) chunks.Add(new long[] { reg[0] + off, Math.Min(Chunk, reg[1] - off), reg[0], reg[1] });
            }
            else lock (hot) chunks.AddRange(hot.Values);

            var found = new System.Collections.Concurrent.ConcurrentBag<long[]>();
            int next = -1; long bytes = 0; bool aborted = false;
            var clock = System.Diagnostics.Stopwatch.StartNew();
            var workers = new Thread[Workers];
            for (int w = 0; w < Workers; w++)
            {
                byte[] buf = bufs[w];
                workers[w] = new Thread(() =>
                {
                    try
                    {
                        for (;;)
                        {
                            int ci = Interlocked.Increment(ref next);
                            if (ci >= chunks.Count) break;
                            if (stop || !Enabled) { aborted = true; break; }
                            long[] c = chunks[ci];
                            int len = (int)c[1]; IntPtr got;
                            if (ReadProcessMemory(M.Handle, new IntPtr(c[0]), buf, new IntPtr(len), out got))
                            {
                                int n = (int)Math.Min(len, got.ToInt64()) & ~7;
                                ReadOnlySpan<long> q = MemoryMarshal.Cast<byte, long>(new ReadOnlySpan<byte>(buf, 0, n));
                                for (int i = 0; i < q.Length; i++)
                                {
                                    long v = q[i];
                                    if (v != vtNode && v != vtSound && v != vtCam) continue;
                                    found.Add(new long[] { c[0] + i * 8L, v, ci });
                                }
                            }
                            double ahead = Interlocked.Add(ref bytes, len) / (double)ReadBudget - clock.Elapsed.TotalSeconds;
                            if (ahead > 0.002) Thread.Sleep((int)Math.Min(250, Math.Ceiling(ahead * 1000)));
                        }
                    }
                    catch { aborted = true; }
                }) { IsBackground = true, Priority = ThreadPriority.Lowest, Name = "esp-scan-" + w };
                workers[w].Start();
            }
            foreach (Thread t in workers) t.Join();
            if (aborted || stop || !Enabled) return;

            var old = new Dictionary<long, EspItem>();
            foreach (EspItem o in Items) old[o.Addr] = o;
            var keep = new HashSet<int>();
            var items = new List<EspItem>(); var cams = new List<long>(); var pouches = new List<EspItem>(); var pickups = new List<EspItem>(); var seedMeshes = new List<EspItem>(); var smokes = new List<EspItem>();
            foreach (long[] f in found)
            {
                if (f[1] == vtCam) { cams.Add(f[0]); keep.Add((int)f[2]); continue; }
                string name = ReadName(M.ReadInt64(f[0] + 0x38));
                if (name == null) continue;
                if (f[1] == vtNode && name.StartsWith("gochestpouch")) { pouches.Add(new EspItem { Addr = f[0], Name = name }); keep.Add((int)f[2]); continue; }
                if (f[1] == vtNode && (name == "golootobject" || name.StartsWith("gopickup_glow"))) { pickups.Add(new EspItem { Addr = f[0], Name = name }); keep.Add((int)f[2]); continue; }
                if (f[1] == vtNode && name == "gomuspelheimseedloot_bottomhalf_meshgroup") { seedMeshes.Add(new EspItem { Addr = f[0], Name = name }); keep.Add((int)f[2]); continue; }
                if (f[1] == vtNode && name == "gofx_chests_legendary_ambientsmoke") { smokes.Add(new EspItem { Addr = f[0], Name = name }); keep.Add((int)f[2]); continue; }
                EspKind kind; string label;
                if (!Classify(name, f[1] == vtSound, out kind, out label)) continue;
                var it = new EspItem { Addr = f[0], Name = name, Kind = kind, Label = label };
                EspItem was;
                if (old.TryGetValue(f[0], out was) && was.Name == name)
                {
                    it.X = was.X; it.Y = was.Y; it.Z = was.Z; it.Valid = was.Valid; it.Opened = was.Opened; it.ReadAt = was.ReadAt;
                }
                items.Add(it); keep.Add((int)f[2]);
            }
            lock (hot)
            {
                if (full) hot.Clear();
                foreach (int ci in keep)
                {
                    long[] c = chunks[ci];
                    for (int d = -1; d <= 1; d++)
                    {
                        long s = c[0] + d * (long)Chunk;
                        if (s < c[2] || s >= c[2] + c[3]) continue;
                        if (!hot.ContainsKey(s)) hot[s] = new long[] { s, Math.Min(Chunk, c[2] + c[3] - s), c[2], c[3] };
                    }
                }
            }
            foreach (EspItem p in pouches) p.Valid = ReadPos(p);
            foreach (EspItem p in pickups) p.Valid = ReadPos(p);
            var nornirChests = new List<EspItem>();
            foreach (EspItem it in items)
            {
                bool nornir = it.Kind == EspKind.Nornir && it.Label == "Nornir chest";
                bool chest = nornir || it.Kind == EspKind.Chest || (it.Kind == EspKind.Secret && it.Label == "Secret chest");
                if (!chest && it.Kind != EspKind.Artifact) continue;
                if (!ReadPos(it)) continue;
                it.StateAddr = Nearest(chest ? pouches : pickups, it, 2.0f);
                it.PickupRule = !chest;
                if (nornir) nornirChests.Add(it);
                if (it.Label == "Legendary chest") { foreach (EspItem sm in smokes) sm.Valid = ReadPos(sm); it.SmokeAddr = Nearest(smokes, it, 6.0f); }
            }
            foreach (EspItem it in items)
            {
                if (it.Kind != EspKind.Nornir || it.Label == "Nornir chest" || !ReadPos(it)) continue;
                float best = 70f;
                foreach (EspItem c in nornirChests)
                {
                    float dx = c.X - it.X, dy = c.Y - it.Y, dz = c.Z - it.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (d < best) { best = d; it.Parent = c; }
                }
            }
            foreach (EspItem m in seedMeshes) m.Valid = ReadPos(m);
            foreach (EspItem it in items)
                if (it.Name == "gomuspelheimseedloot" && ReadPos(it))
                {
                    foreach (EspItem c in items)
                    {
                        if (c.Label != "Legendary chest" || !ReadPos(c)) continue;
                        float dx = c.X - it.X, dy = c.Y - it.Y, dz = c.Z - it.Z;
                        if (dx * dx + dy * dy + dz * dz < 4f) { it.Parent = c; break; }
                    }
                    if (it.Parent == null) { it.StateAddr = Nearest(seedMeshes, it, 1.0f); it.PickupRule = true; }
                }
            var ravenRoots = new List<EspItem>();
            foreach (EspItem it in items)
                if (it.Name == "goraven_root" && ReadPos(it)) { it.StateAddr = it.Addr; it.PickupRule = true; ravenRoots.Add(it); }
            foreach (EspItem it in items)
            {
                if (it.Name != "sndravenbody" || !ReadPos(it)) continue;
                float best = 30f;
                foreach (EspItem r in ravenRoots)
                {
                    float dx = r.X - it.X, dy = r.Y - it.Y, dz = r.Z - it.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                    if (d < best) { best = d; it.Parent = r; }
                }
            }
            Items = items; Cameras = cams.ToArray();
            State = items.Count + " found";
        }

        string ReadName(long p)
        {
            if (p < 0x10000) return null;
            byte[] b = M.Read(p, 48); if (b == null) return null;
            int n = 0; while (n < 48 && b[n] >= 32 && b[n] < 127) n++;
            if (n < 3 || n == 48) return null;
            return Encoding.ASCII.GetString(b, 0, n).ToLowerInvariant();
        }

        static bool Classify(string n, bool sound, out EspKind k, out string label)
        {
            k = EspKind.Loot; label = null;
            if (sound)
            {
                if (n == "sndravenbody") { k = EspKind.Raven; label = "Odin's Raven"; }
                else if (n == "sndbreakvase") { k = EspKind.Breakable; label = "Vase"; }
                else if (n.StartsWith("sndartifact") && n.Length > 11)
                {
                    string a = n.Substring(11).TrimEnd('0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '_');
                    k = EspKind.Artifact; label = a.Length > 0 ? "Artifact: " + char.ToUpperInvariant(a[0]) + a.Substring(1) : "Artifact";
                }
                return label != null;
            }
            if (!n.StartsWith("go")) return false;
            if (n == "goraven_root") { k = EspKind.Raven; label = "Raven (challenge)"; return true; }
            if (n == "gochest_legendary_root" || n == "gochestlegendary_root") { k = EspKind.Chest; label = "Legendary chest"; return true; }
            if (n == "gochestmid_root") { k = EspKind.Chest; label = "Rare chest"; return true; }
            if (n == "gochestcommon_root") { k = EspKind.Chest; label = "Chest"; return true; }
            if (n.StartsWith("gocoffinchest") || n == "gocoffin_root") { k = EspKind.Chest; label = "Coffin chest"; return true; }
            if (n.StartsWith("gosecretchest") && !n.Contains("detail")) { k = EspKind.Secret; label = "Secret chest"; return true; }
            if (n == "gomemory_triple_chest_base") { k = EspKind.Nornir; label = "Nornir rune pillar"; return true; }
            if (n == "gochestbell_root") { k = EspKind.Nornir; label = "Nornir bell"; return true; }
            if (n == "gorunictorch_root") { k = EspKind.Nornir; label = "Nornir brazier"; return true; }
            if (n == "gorunicchest_root" || n == "goidunnappleloot" || n == "gohornofbloodmeadloot") { k = EspKind.Nornir; label = "Nornir chest"; return true; }
            if (n == "goheltear_root") { k = EspKind.Secret; label = "Hel's Tear"; return true; }
            if (n == "goworld_interact_journal") { k = EspKind.Secret; label = "Lore"; return true; }
            if (n == "goenchantmentlegendary_root") { k = EspKind.Loot; label = "Legendary enchantment"; return true; }
            if (n.StartsWith("golootpot_") && n.EndsWith("_root")) { k = EspKind.Breakable; label = "Loot pot"; return true; }
            if (n == "golootbreakable" || n == "gobreakable" || n == "gotakedamagebreakable") { k = EspKind.Breakable; label = "Breakable"; return true; }
            if (n.StartsWith("gohangingloot") && n.EndsWith("_root")) { k = EspKind.Breakable; label = "Hanging loot"; return true; }
            if (n.StartsWith("goshookbreakable") && n.EndsWith("_root")) { k = EspKind.Breakable; label = "Breakable"; return true; }
            if (n.StartsWith("golootpouch") && n.EndsWith("_root")) { k = EspKind.Loot; label = "Loot pouch"; return true; }
            if (n.StartsWith("golootcorpse") && n.EndsWith("_root")) { k = EspKind.Loot; label = "Corpse loot"; return true; }
            if (n == "goloothealthstone") { k = EspKind.Loot; label = "Health stone"; return true; }
            if (n == "golootkeyorb" || n == "gokeyloot" || n == "golootobjectkey") { k = EspKind.Loot; label = "Key"; return true; }
            if (n == "gomuspelheimseedloot") { k = EspKind.Secret; label = "Muspelheim seed"; return true; }
            return false;
        }

        public bool ReadPos(EspItem it)
        {
            byte[] b = M.Read(it.Addr, 0x130);
            if (b == null) return false;
            long vt = BitConverter.ToInt64(b, 0);
            if (vt != vtNode && vt != vtSound) return false;
            ToWorld(b, F(b, 0x90), F(b, 0x94), F(b, 0x98), out it.X, out it.Y, out it.Z);
            return !float.IsNaN(it.X) && Math.Abs(it.X) + Math.Abs(it.Z) > 0.5f && Math.Abs(it.X) < 1e5f;
        }

        public static float F(byte[] b, int o) { return BitConverter.ToSingle(b, o); }

        public bool ReadOpened(EspItem it)
        {
            if (it.Parent != null) return ReadOpened(it.Parent);
            if (it.SmokeAddr != 0)
            {
                byte[] s = M.Read(it.SmokeAddr, 0x1F0);
                if (s != null && BitConverter.ToInt64(s, 0) == vtNode) return s[0x1EC] != 0 && (s[0x1E9] & 0x10) == 0;
            }
            if (it.StateAddr == 0) return false;
            byte[] b = M.Read(it.StateAddr, 0x1F0);
            if (b == null || BitConverter.ToInt64(b, 0) != vtNode) return false;
            if (it.Label == "Legendary chest" && (b[0x1E9] & 0x40) == 0) return false;
            return b[0x1EC] != 0 && (b[0x1E9] & 0x10) == 0;
        }

        static long Nearest(List<EspItem> list, EspItem it, float max)
        {
            float best = max; long bestA = 0;
            foreach (EspItem p in list)
            {
                if (!p.Valid) continue;
                float dx = p.X - it.X, dy = p.Y - it.Y, dz = p.Z - it.Z, d = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (d < best) { best = d; bestA = p.Addr; }
            }
            return bestA;
        }
    }

    public class EspTarget { public float X, Y, Z; public bool HasPos; public string Text; }

    public class EspOverlay : Form
    {
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("winmm.dll")] static extern uint timeBeginPeriod(uint ms);
        [DllImport("winmm.dll")] static extern uint timeEndPeriod(uint ms);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }

        static readonly Color Key = Color.FromArgb(1, 0, 1);
        readonly GameMemory M; readonly EspScanner S; readonly Func<long> player; readonly Func<float> fovNow; readonly IntPtr trainer;
        public readonly HashSet<EspKind> ShowKinds = new HashSet<EspKind>();
        public volatile float Range = 120f;
        public volatile bool HideOpened = true;
        volatile bool running, disposed, applyPending;
        Thread thread; readonly IntPtr myHandle;
        readonly Font font = new Font("Segoe UI Semibold", 10f), big = new Font("Segoe UI", 12.5f, FontStyle.Bold);

        public struct Mark { public float X, Y, Dist, Ang; public int Shape; public string Text; public Color Col; public Rectangle Box; }
        public volatile EspTarget Target;
        static readonly Color TargetCol = Theme.Accent;
        Mark[] shown = new Mark[0];
        const int Fps = 60, MaxLabels = 40;
        readonly Dictionary<string, Bitmap> labels = new Dictionary<string, Bitmap>();

        IntPtr game; long gameLook, camLook, topLook; long camAddr;
        Mark[] lastSent = new Mark[0]; Rectangle lastWin; bool lastVis; long lastSentMs;
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();

        public EspOverlay(GameMemory m, EspScanner s, Func<long> player, Func<float> fovNow, IntPtr trainer)
        {
            M = m; S = s; this.player = player; this.fovNow = fovNow; this.trainer = trainer;
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; TopMost = true;
            BackColor = Key; TransparencyKey = Key; DoubleBuffered = true;
            StartPosition = FormStartPosition.Manual; Bounds = new Rectangle(0, 0, 10, 10);
            myHandle = Handle;
        }

        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8; return cp; }
        }

        public void Start()
        {
            running = true;
            if (thread == null) { thread = new Thread(RenderLoop) { IsBackground = true, Name = "esp-render" }; thread.Start(); }
        }
        public void StopAll()
        {
            running = false;
            try { if (IsHandleCreated) BeginInvoke((Action)(() => { Hide(); shown = new Mark[0]; })); } catch { }
        }
        protected override void Dispose(bool disposing)
        {
            disposed = true; running = false;
            if (disposing) { font.Dispose(); big.Dispose(); foreach (Bitmap b in labels.Values) b.Dispose(); labels.Clear(); }
            base.Dispose(disposing);
        }

        public static EspOverlay Create(GameMemory m, EspScanner s, Func<long> player, Func<float> fovNow, IntPtr trainer)
        {
            EspOverlay o = null; Exception err = null;
            using (ManualResetEventSlim ready = new ManualResetEventSlim())
            {
                Thread t = new Thread(() =>
                {
                    try { o = new EspOverlay(m, s, player, fovNow, trainer); }
                    catch (Exception ex) { err = ex; }
                    ready.Set();
                    if (o != null) Application.Run(new ApplicationContext());
                }) { IsBackground = true, Name = "esp-ui" };
                t.SetApartmentState(ApartmentState.STA);
                t.Start();
                ready.Wait();
            }
            if (err != null) throw err;
            return o;
        }

        public void Shutdown()
        {
            disposed = true; running = false;
            try { if (IsHandleCreated) BeginInvoke((Action)(() => { Close(); Dispose(); Application.ExitThread(); })); } catch { }
        }

        public static Color ColorOf(EspKind k)
        {
            switch (k)
            {
                case EspKind.Raven: return Color.FromArgb(80, 255, 140);
                case EspKind.Chest: return Color.FromArgb(255, 200, 60);
                case EspKind.Nornir: return Color.FromArgb(120, 190, 255);
                case EspKind.Breakable: return Color.FromArgb(220, 150, 100);
                case EspKind.Secret: return Color.FromArgb(230, 110, 255);
                case EspKind.Artifact: return Color.FromArgb(70, 225, 235);
                default: return Color.FromArgb(230, 230, 230);
            }
        }

        void RenderLoop()
        {
            timeBeginPeriod(1);
            try
            {
                long next = clock.ElapsedTicks; long step = System.Diagnostics.Stopwatch.Frequency / Fps;
                while (!disposed)
                {
                    if (!running) { Thread.Sleep(50); continue; }
                    long now = clock.ElapsedTicks;
                    if (now < next) { Thread.Sleep(1); continue; }
                    next = Math.Max(next + step, now);
                    if (applyPending) continue;
                    Rectangle win; bool vis; Mark[] marks;
                    try { Frame(out win, out vis, out marks); } catch { continue; }
                    long ms = clock.ElapsedMilliseconds;
                    if (vis == lastVis && win == lastWin && ms - lastSentMs < 1000 && SameMarks(marks, lastSent)) continue;
                    lastVis = vis; lastWin = win; lastSent = marks; lastSentMs = ms;
                    applyPending = true;
                    try { BeginInvoke((Action)(() => Apply(win, vis, marks))); } catch { applyPending = false; }
                }
            }
            finally { timeEndPeriod(1); }
        }

        void Frame(out Rectangle win, out bool vis, out Mark[] marks)
        {
            win = Rectangle.Empty; vis = false; marks = new Mark[0];
            long ms = clock.ElapsedMilliseconds;
            if (ms - gameLook > 3000 || game == IntPtr.Zero)
            {
                gameLook = ms;
                try { M.Proc.Refresh(); game = M.Proc.MainWindowHandle; } catch { game = IntPtr.Zero; }
            }
            IntPtr fg = GetForegroundWindow();
            if (game == IntPtr.Zero || IsIconic(game) || (fg != game && fg != trainer && fg != myHandle)) return;
            RECT rc; POINT pt = new POINT();
            if (!GetClientRect(game, out rc) || !ClientToScreen(game, ref pt) || rc.R < 50 || rc.B < 50) return;
            win = new Rectangle(pt.X, pt.Y, rc.R, rc.B); vis = true;
            marks = Build(rc.R, rc.B, ms).ToArray();
        }

        static Mark TextMark(string text, int W, int H)
        {
            return new Mark { X = W / 2f, Y = H * 0.12f, Shape = 3, Text = text, Col = TargetCol, Box = new Rectangle(0, (int)(H * 0.12f) - 24, W, 60) };
        }
        public static bool OnScreen(float x, float y, float z, double tx, double ty, int W, int H, int inset, out float sx, out float sy, out float ang)
        {
            ang = 0;
            if (z > 0.3f)
            {
                sx = (float)(W / 2.0 * (1 + x / (z * tx))); sy = (float)(H / 2.0 * (1 - y / (z * ty)));
                if (sx >= inset && sx <= W - inset && sy >= inset && sy <= H - inset) return true;
            }
            double dx = x / tx * W, dy = -y / ty * H;
            if (Math.Abs(dx) + Math.Abs(dy) < 1e-3) dy = 1;
            double k = Math.Min((W / 2.0 - inset) / Math.Max(1e-6, Math.Abs(dx)), (H / 2.0 - inset) / Math.Max(1e-6, Math.Abs(dy)));
            sx = (float)(W / 2.0 + dx * k); sy = (float)(H / 2.0 + dy * k); ang = (float)Math.Atan2(dy, dx);
            return false;
        }

        List<Mark> Build(int W, int H, long ms)
        {
            var list = new List<Mark>();
            long p = player(); if (p == 0) return list;
            EspTarget tg = Target;
            if (tg != null && !tg.HasPos) { list.Add(TextMark(tg.Text, W, H)); tg = null; }
            float px, py, pz; if (!EspScanner.WorldPos(M, p, out px, out py, out pz)) return list;

            byte[] cam = camAddr != 0 ? M.Read(camAddr, 0x1B0) : null;
            bool camOk = cam != null && BitConverter.ToInt64(cam, 0) == M.Base + EspScanner.VT_CAMERA && CamNear(cam, px, py, pz) < 40;
            if (!camOk || ms - camLook > 500)
            {
                camLook = ms;
                float want = fovNow(); float best = float.MaxValue; long bestA = 0; byte[] bestB = null;
                foreach (long c in S.Cameras)
                {
                    byte[] b = M.Read(c, 0x1B0); if (b == null || BitConverter.ToInt64(b, 0) != M.Base + EspScanner.VT_CAMERA) continue;
                    float fov = EspScanner.F(b, 0x1A0); if (!(fov > 10 && fov < 170)) continue;
                    float d = CamNear(b, px, py, pz); if (d > 40) continue;
                    float score = d + (want > 1 && Math.Abs(fov - want) < 0.01f ? -1000 : 0);
                    if (score < best) { best = score; bestA = c; bestB = b; }
                }
                if (bestB != null) { camAddr = bestA; cam = bestB; camOk = true; }
            }
            if (!camOk) { if (tg != null) list.Add(TextMark(tg.Text + "  " + Dist(tg, px, py, pz), W, H)); return list; }

            float r0x = EspScanner.F(cam, 0xF0), r0y = EspScanner.F(cam, 0xF4), r0z = EspScanner.F(cam, 0xF8);
            float r1x = EspScanner.F(cam, 0x100), r1y = EspScanner.F(cam, 0x104), r1z = EspScanner.F(cam, 0x108);
            float r2x = EspScanner.F(cam, 0x110), r2y = EspScanner.F(cam, 0x114), r2z = EspScanner.F(cam, 0x118);
            float cx = EspScanner.F(cam, 0x120), cy = EspScanner.F(cam, 0x124), cz = EspScanner.F(cam, 0x128);
            double tx = Math.Tan(EspScanner.F(cam, 0x1A0) * Math.PI / 360.0), ty = tx * H / W;

            Mark? target = null;
            if (tg != null)
            {
                float vx = tg.X - cx, vy = tg.Y + 1f - cy, vz = tg.Z - cz, sx, sy, ang;
                float x = vx * r0x + vy * r0y + vz * r0z, y = vx * r1x + vy * r1y + vz * r1z, z = -(vx * r2x + vy * r2y + vz * r2z);
                bool seen = OnScreen(x, y, z, tx, ty, W, H, Math.Max(40, H / 14), out sx, out sy, out ang);
                target = new Mark { X = sx, Y = sy, Ang = (float)Math.Round(ang, 2), Shape = seen ? 1 : 2, Text = tg.Text + "  " + Dist(tg, px, py, pz), Col = TargetCol,
                                    Box = new Rectangle((int)sx - 680, (int)sy - 60, 1360, 120) };
            }

            HashSet<EspKind> kinds; lock (ShowKinds) kinds = new HashSet<EspKind>(ShowKinds);
            float range = Range;
            var near = new List<EspItem>();
            foreach (EspItem it in S.Items)
            {
                if (!kinds.Contains(it.Kind)) continue;
                float ldx = it.X - px, ldy = it.Y - py, ldz = it.Z - pz;
                bool closeBy = !it.Valid || ldx * ldx + ldy * ldy + ldz * ldz < (range + 30) * (range + 30);
                long every = !closeBy ? 2000 : it.Kind == EspKind.Raven ? 0 : 330;
                if (ms - it.ReadAt > every) { it.Valid = S.ReadPos(it); it.Opened = S.ReadOpened(it); it.ReadAt = ms; }
                if (!it.Valid) continue;
                if (it.Opened && HideOpened) continue;
                float dx = it.X - px, dy = it.Y - py, dz = it.Z - pz;
                float dist = (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
                if (dist > range) continue;
                bool dup = false;
                foreach (EspItem o in near) if (o.Kind == it.Kind && Math.Abs(o.X - it.X) + Math.Abs(o.Y - it.Y) + Math.Abs(o.Z - it.Z) < 1.5f) { dup = true; break; }
                if (dup) continue;
                near.Add(it);

                float vx = it.X - cx, vy = it.Y - cy, vz = it.Z - cz;
                float x = vx * r0x + vy * r0y + vz * r0z, y = vx * r1x + vy * r1y + vz * r1z, z = -(vx * r2x + vy * r2y + vz * r2z);
                if (z < 0.3f) continue;
                float sx = (float)(W / 2.0 * (1 + x / (z * tx))), sy = (float)(H / 2.0 * (1 - y / (z * ty)));
                if (sx < -50 || sx > W + 50 || sy < -50 || sy > H + 50) continue;
                string text = it.Label + "  " + dist.ToString("0") + " m";
                int r = dist < 20 ? 7 : dist < 60 ? 5 : 4;
                Rectangle box = new Rectangle((int)sx - r - 3, (int)sy - 16, r + 24 + text.Length * 11, 34);
                list.Add(new Mark { X = sx, Y = sy, Dist = dist, Text = text, Col = ColorOf(it.Kind), Box = box });
            }
            list.Sort((a, b) => b.Dist.CompareTo(a.Dist));
            if (list.Count > MaxLabels) list.RemoveRange(0, list.Count - MaxLabels);
            if (target != null) list.Add(target.Value);
            return list;
        }
        static string Dist(EspTarget t, float x, float y, float z)
        {
            float up = t.Y - y;
            return Math.Sqrt((t.X - x) * (t.X - x) + up * up + (t.Z - z) * (t.Z - z)).ToString("0") + " m" + (up > 6 ? ", " + up.ToString("0") + " m up" : up < -6 ? ", " + (-up).ToString("0") + " m down" : "");
        }

        static bool SameMarks(Mark[] a, Mark[] b)
        {
            if (a.Length != b.Length) return false;
            for (int i = 0; i < a.Length; i++)
                if ((int)a[i].X != (int)b[i].X || (int)a[i].Y != (int)b[i].Y || a[i].Col != b[i].Col || a[i].Shape != b[i].Shape || a[i].Ang != b[i].Ang || a[i].Text != b[i].Text) return false;
            return true;
        }

        static float CamNear(byte[] b, float px, float py, float pz)
        {
            float dx = EspScanner.F(b, 0x120) - px, dy = EspScanner.F(b, 0x124) - py, dz = EspScanner.F(b, 0x128) - pz;
            return (float)Math.Sqrt(dx * dx + dy * dy + dz * dz);
        }

        void Apply(Rectangle win, bool vis, Mark[] marks)
        {
            applyPending = false;
            if (disposed || !running) return;
            if (!vis) { if (Visible) Hide(); shown = new Mark[0]; return; }
            bool moved = Bounds != win;
            if (moved) Bounds = win;
            if (!Visible) Show();
            long ms = clock.ElapsedMilliseconds;
            if (ms - topLook > 1000) { topLook = ms; SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010 | 0x0040); }

            Mark[] old = shown; shown = marks;
            if (moved) { Invalidate(); return; }
            using (Region dirty = new Region(Rectangle.Empty))
            {
                foreach (Mark m in old) dirty.Union(m.Box);
                foreach (Mark m in marks) dirty.Union(m.Box);
                Invalidate(dirty);
            }
        }

        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Key); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics;
            g.SmoothingMode = SmoothingMode.None; g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            Rectangle clip = e.ClipRectangle;
            g.InterpolationMode = InterpolationMode.NearestNeighbor;
            using (SolidBrush black = new SolidBrush(Color.Black))
                foreach (Mark mk in shown)
                {
                    if (!mk.Box.IntersectsWith(clip)) continue;
                    if (mk.Shape != 0) { DrawTarget(g, mk, black); continue; }
                    int r = mk.Dist < 20 ? 7 : mk.Dist < 60 ? 5 : 4;
                    using (SolidBrush b = new SolidBrush(mk.Col))
                    {
                        PointF[] dia = { new PointF(mk.X, mk.Y - r - 1), new PointF(mk.X + r + 1, mk.Y), new PointF(mk.X, mk.Y + r + 1), new PointF(mk.X - r - 1, mk.Y) };
                        g.FillPolygon(black, dia);
                        PointF[] inner = { new PointF(mk.X, mk.Y - r), new PointF(mk.X + r, mk.Y), new PointF(mk.X, mk.Y + r), new PointF(mk.X - r, mk.Y) };
                        g.FillPolygon(b, inner);
                    }
                    Bitmap lb = LabelImage(mk.Text, mk.Col, font);
                    int lx = (int)Math.Round(mk.X) + r + 5 - 1, ly = (int)Math.Round(mk.Y) - 9 - 1;
                    g.PixelOffsetMode = PixelOffsetMode.Half;
                    g.DrawImage(lb, new Rectangle(lx, ly, lb.Width, lb.Height));
                    g.PixelOffsetMode = PixelOffsetMode.Default;
                }
        }

        void DrawTarget(Graphics g, Mark mk, SolidBrush black)
        {
            Bitmap lb = LabelImage(mk.Text, Theme.Text, big);
            float lx = mk.X - lb.Width / 2f, ly = mk.Y - lb.Height / 2f;
            using (SolidBrush b = new SolidBrush(mk.Col))
            using (SolidBrush w = new SolidBrush(Theme.Text))
            {
                if (mk.Shape == 1)
                {
                    foreach (var d in new[] { new KeyValuePair<int, Brush>(14, black), new KeyValuePair<int, Brush>(12, b), new KeyValuePair<int, Brush>(6, black), new KeyValuePair<int, Brush>(4, w) })
                        g.FillPolygon(d.Value, new[] { new PointF(mk.X, mk.Y - d.Key), new PointF(mk.X + d.Key, mk.Y), new PointF(mk.X, mk.Y + d.Key), new PointF(mk.X - d.Key, mk.Y) });
                    ly = mk.Y + 17;
                }
                else if (mk.Shape == 2)
                {
                    float c = (float)Math.Cos(mk.Ang), s = (float)Math.Sin(mk.Ang);
                    foreach (var d in new[] { new KeyValuePair<float, Brush>(1f, black), new KeyValuePair<float, Brush>(0.78f, b) })
                    {
                        Func<float, float, PointF> at = (x, y) => new PointF(mk.X + (x * c - y * s) * d.Key, mk.Y + (x * s + y * c) * d.Key);
                        g.FillPolygon(d.Value, new[] { at(20, 0), at(-12, -15), at(-5, 0), at(-12, 15) });
                    }
                    lx = mk.X - lb.Width / 2f - c * (lb.Width / 2f + 24); ly = mk.Y - lb.Height / 2f - s * (lb.Height / 2f + 22);
                }
            }
            lx = Math.Max(4, Math.Min(ClientSize.Width - lb.Width - 4, lx)); ly = Math.Max(4, Math.Min(ClientSize.Height - lb.Height - 4, ly));
            g.PixelOffsetMode = PixelOffsetMode.Half;
            g.DrawImage(lb, new Rectangle((int)lx, (int)ly, lb.Width, lb.Height));
            g.PixelOffsetMode = PixelOffsetMode.Default;
        }

        Bitmap LabelImage(string text, Color col, Font font)
        {
            string key = col.ToArgb().ToString() + "|" + text;
            Bitmap bmp;
            if (labels.TryGetValue(key, out bmp)) return bmp;
            if (labels.Count >= 300) { foreach (Bitmap old in labels.Values) old.Dispose(); labels.Clear(); }
            SizeF sz;
            using (Bitmap probe = new Bitmap(1, 1))
            using (Graphics pg = Graphics.FromImage(probe)) { pg.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit; sz = pg.MeasureString(text, font); }
            bmp = new Bitmap((int)Math.Ceiling(sz.Width) + 4, (int)Math.Ceiling(sz.Height) + 4, System.Drawing.Imaging.PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(bmp))
            using (SolidBrush black = new SolidBrush(Color.Black))
            using (SolidBrush b = new SolidBrush(col))
            {
                g.Clear(Color.Transparent);
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                g.DrawString(text, font, black, 2, 2);
                g.DrawString(text, font, black, 0, 0);
                g.DrawString(text, font, black, 2, 0);
                g.DrawString(text, font, black, 0, 2);
                g.DrawString(text, font, b, 1, 1);
            }
            labels[key] = bmp;
            return bmp;
        }
    }
}
