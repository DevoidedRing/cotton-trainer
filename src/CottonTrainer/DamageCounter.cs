using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows.Forms;

namespace CottonTrainer
{
    public class DamageMeter
    {
        public const int Slots = 32, RingBytes = 0x10 + Slots * 16;
        const int WatchMs = 300, MergeMs = 100;
        public const int ComboMs = 3000;

        class Victim { public float Health; public long Until; public float Hit; }
        readonly Dictionary<long, Victim> watch = new Dictionary<long, Victim>();
        readonly Func<long, float> healthOf;
        uint seen; bool synced;

        public double Total, Added;
        public long LastHit = long.MinValue / 2, AddedAt = long.MinValue / 2;
        public bool ShowAdded;

        public DamageMeter(Func<long, float> healthOf) { this.healthOf = healthOf; }
        public void Reset() { synced = false; watch.Clear(); Total = Added = 0; ShowAdded = false; LastHit = AddedAt = long.MinValue / 2; }

        public bool Step(byte[] ring, long now)
        {
            if (ring == null) return false;
            bool changed = false;
            if (Total > 0 && now - LastHit > ComboMs) { Total = Added = 0; ShowAdded = false; changed = true; }

            uint started = BitConverter.ToUInt32(ring, 0), done = BitConverter.ToUInt32(ring, 4);
            if (!synced) { synced = true; seen = started; }
            if (started == done && started != seen)
            {
                uint n = Math.Min(started - seen, (uint)Slots);
                for (uint i = started - n; i != started; i++)
                {
                    int o = 0x10 + (int)(i % Slots) * 16;
                    long who = BitConverter.ToInt64(ring, o);
                    float hp = BitConverter.ToSingle(ring, o + 8), dmg = BitConverter.ToSingle(ring, o + 12);
                    if (who == 0 || !Sane(hp) || hp <= 0 || !(dmg > 0)) continue;
                    Victim v;
                    if (!watch.TryGetValue(who, out v)) watch[who] = v = new Victim { Health = hp };
                    v.Until = now + WatchMs; v.Hit = dmg;
                }
                seen = started;
            }

            double lost = 0; List<long> drop = null;
            foreach (KeyValuePair<long, Victim> kv in watch)
            {
                Victim v = kv.Value; float h = healthOf(kv.Key); bool end = now > v.Until;
                if (!Sane(h)) { lost += Math.Min(v.Hit, v.Health); end = true; }
                else
                {
                    if (h < v.Health) lost += v.Health - Math.Max(0, h);
                    v.Health = Math.Max(0, h);
                    if (h <= 0) end = true;
                }
                if (end) (drop ?? (drop = new List<long>())).Add(kv.Key);
            }
            if (drop != null) foreach (long k in drop) watch.Remove(k);
            if (lost < 0.05) return changed;

            if (Total > 0 && now - AddedAt <= MergeMs) Added += lost;
            else { ShowAdded = Total > 0; Added = lost; AddedAt = now; }
            Total += lost; LastHit = now;
            return true;
        }
        static bool Sane(float v) { return v >= 0f && v < 1e7f; }
    }

    public class DamageCounter : Form
    {
        [DllImport("user32.dll")] static extern bool GetClientRect(IntPtr h, out RECT r);
        [DllImport("user32.dll")] static extern bool ClientToScreen(IntPtr h, ref POINT p);
        [DllImport("user32.dll")] static extern IntPtr GetForegroundWindow();
        [DllImport("user32.dll")] static extern bool IsIconic(IntPtr h);
        [DllImport("user32.dll")] static extern bool SetWindowPos(IntPtr h, IntPtr after, int x, int y, int cx, int cy, uint flags);
        [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr h);
        [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr h, IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr CreateCompatibleDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern bool DeleteDC(IntPtr dc);
        [DllImport("gdi32.dll")] static extern IntPtr SelectObject(IntPtr dc, IntPtr o);
        [DllImport("gdi32.dll")] static extern bool DeleteObject(IntPtr o);
        [DllImport("user32.dll", SetLastError = true)]
        static extern bool UpdateLayeredWindow(IntPtr h, IntPtr dcDst, ref POINT dst, ref SIZE size, IntPtr dcSrc, ref POINT src, int key, ref BLEND blend, int flags);
        [StructLayout(LayoutKind.Sequential)] struct RECT { public int L, T, R, B; }
        [StructLayout(LayoutKind.Sequential)] struct POINT { public int X, Y; }
        [StructLayout(LayoutKind.Sequential)] struct SIZE { public int W, H; }
        [StructLayout(LayoutKind.Sequential, Pack = 1)] struct BLEND { public byte Op, Flags, Alpha, Format; }

        readonly GameMemory M; readonly long ring; readonly Func<long> player; readonly IntPtr trainer;
        readonly DamageMeter meter;
        readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer { Interval = 15 };
        readonly System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();
        readonly byte[] buf = new byte[DamageMeter.RingBytes], eight = new byte[8], four = new byte[4];
        public volatile bool Counting;
        bool wasOn; long vtable, playerAt, gameLook = -9999, topLook; IntPtr game; string drawn = "";

        DamageCounter(GameMemory m, long ringAddr, Func<long> player, IntPtr trainer)
        {
            M = m; ring = ringAddr; this.player = player; this.trainer = trainer;
            meter = new DamageMeter(HealthOf);
            FormBorderStyle = FormBorderStyle.None; ShowInTaskbar = false; StartPosition = FormStartPosition.Manual;
            Bounds = new Rectangle(0, 0, 10, 10);
            IntPtr h = Handle;
            timer.Tick += (s, e) => { try { Tick(); } catch { } };
            timer.Start();
        }
        protected override bool ShowWithoutActivation { get { return true; } }
        protected override CreateParams CreateParams
        {
            get { CreateParams cp = base.CreateParams; cp.ExStyle |= 0x80000 | 0x20 | 0x80 | 0x8000000 | 0x8; return cp; }
        }

        public static DamageCounter Create(GameMemory m, long ringAddr, Func<long> player, IntPtr trainer)
        {
            DamageCounter o = null; Exception err = null;
            using (var ready = new ManualResetEventSlim())
            {
                var t = new Thread(() =>
                {
                    try { o = new DamageCounter(m, ringAddr, player, trainer); } catch (Exception ex) { err = ex; }
                    ready.Set();
                    if (o != null) Application.Run(new ApplicationContext());
                }) { IsBackground = true, Name = "damage-ui" };
                t.SetApartmentState(ApartmentState.STA);
                t.Start(); ready.Wait();
            }
            if (err != null) throw err;
            return o;
        }
        public void Shutdown()
        {
            Counting = false;
            try { if (IsHandleCreated) BeginInvoke((Action)(() => { timer.Stop(); timer.Dispose(); Close(); Dispose(); Application.ExitThread(); })); } catch { }
        }

        float HealthOf(long who)
        {
            if (!M.ReadDirect(who, eight, 8) || BitConverter.ToInt64(eight, 0) != vtable) return -1f;
            return M.ReadDirect(who + Cheats.OFF_HEALTH_METER + 0x28, four, 4) ? BitConverter.ToSingle(four, 0) : -1f;
        }

        void Tick()
        {
            if (!Counting) { if (wasOn) { wasOn = false; meter.Reset(); HideNow(); } return; }
            wasOn = true;
            long p = player(); if (p == 0) { HideNow(); return; }
            if (p != playerAt) { if (!M.ReadDirect(p, eight, 8)) return; vtable = BitConverter.ToInt64(eight, 0); playerAt = p; meter.Reset(); }
            long now = clock.ElapsedMilliseconds;
            meter.Step(M.ReadDirect(ring, buf, buf.Length) ? buf : null, now);
            if (meter.Total < 0.5) { HideNow(); return; }

            Rectangle win; if (!GameWindow(now, out win)) { HideNow(); return; }
            float sinceHit = now - meter.LastHit, sinceAdd = now - meter.AddedAt;
            Look k = LookAt(sinceHit, sinceAdd, meter.ShowAdded);
            string total = Num(meter.Total), added = k.AddedAlpha > 0 ? "+" + Num(Math.Max(1, meter.Added)) : "";
            string key = total + "|" + added + "|" + k.Alpha + "|" + k.AddedAlpha + "|" + k.Rise.ToString("0.00") + "|" + k.Pop.ToString("0.000") + "|" + win;
            if (key != drawn || !Visible)
            {
                int h = (int)(win.Height * 0.16), w = (int)(win.Height * 0.60);
                using (Bitmap b = Render(total, added, k, w, h, win.Height)) Put(b, win.X + (int)(win.Width * 0.57), win.Y + (int)(win.Height * 0.385));
                drawn = key;
            }
            if (!Visible) Show();
            if (now - topLook > 1000) { topLook = now; SetWindowPos(Handle, new IntPtr(-1), 0, 0, 0, 0, 0x0001 | 0x0002 | 0x0010); }
        }
        void HideNow() { if (Visible) Hide(); drawn = ""; }

        public static string Num(double v) { return Math.Round(v).ToString("#,0", System.Globalization.CultureInfo.InvariantCulture); }

        public struct Look { public int Alpha, AddedAlpha; public float Rise, Pop; }
        public static Look LookAt(float sinceHit, float sinceAdd, bool showAdded)
        {
            var k = new Look();
            k.Alpha = (int)(255 * Clamp((DamageMeter.ComboMs - sinceHit) / 300f)) / 15 * 15;
            float a = showAdded ? Clamp((1200f - sinceAdd) / 300f) * k.Alpha / 255f : 0;
            k.AddedAlpha = (int)(255 * a) / 15 * 15;
            float r = Clamp(sinceAdd / 160f); k.Rise = 1 - (1 - r) * (1 - r) * (1 - r);
            float q = Clamp(sinceHit / 150f); k.Pop = 1 + 0.12f * (1 - q) * (1 - q);
            return k;
        }
        static float Clamp(float v) { return v < 0 ? 0 : v > 1 ? 1 : v; }

        static readonly FontFamily Face = new FontFamily("Segoe UI");
        public static Bitmap Render(string total, string added, Look k, int w, int h, int screenH)
        {
            var b = new Bitmap(Math.Max(1, w), Math.Max(1, h), PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(b))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias; g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                float big = screenH * 0.052f, small = screenH * 0.031f, left = screenH * 0.012f, bottom = h - screenH * 0.026f;
                Word(g, total, big * k.Pop, left, bottom, Color.White, k.Alpha);
                if (added != "") Word(g, added, small, left, bottom - big * 1.28f - small * 0.35f * (k.Rise - 1), Color.FromArgb(120, 190, 255), k.AddedAlpha);
            }
            return b;
        }
        static void Word(Graphics g, string s, float size, float x, float y, Color c, int alpha)
        {
            if (alpha <= 0) return;
            using (var p = new GraphicsPath())
            {
                p.AddString(s, Face, (int)FontStyle.Bold, size * 1.35f, new PointF(0, 0), StringFormat.GenericTypographic);
                RectangleF r; using (var d = new GraphicsPath()) { d.AddString("0", Face, (int)FontStyle.Bold, size * 1.35f, new PointF(0, 0), StringFormat.GenericTypographic); r = d.GetBounds(); }
                using (var m = new Matrix()) { m.Translate(x - r.Left, y - r.Bottom); p.Transform(m); }
                using (var pen = new Pen(Color.FromArgb(alpha * 200 / 255, 0, 0, 0), Math.Max(2f, size * 0.16f)) { LineJoin = LineJoin.Round }) g.DrawPath(pen, p);
                using (var br = new SolidBrush(Color.FromArgb(alpha, c))) g.FillPath(br, p);
            }
        }

        void Put(Bitmap b, int x, int y)
        {
            IntPtr screen = GetDC(IntPtr.Zero), mem = CreateCompatibleDC(screen), bmp = IntPtr.Zero, old = IntPtr.Zero;
            try
            {
                bmp = b.GetHbitmap(Color.FromArgb(0)); old = SelectObject(mem, bmp);
                var dst = new POINT { X = x, Y = y }; var src = new POINT(); var size = new SIZE { W = b.Width, H = b.Height };
                var blend = new BLEND { Op = 0, Flags = 0, Alpha = 255, Format = 1 };
                UpdateLayeredWindow(Handle, screen, ref dst, ref size, mem, ref src, 0, ref blend, 2);
            }
            finally
            {
                if (old != IntPtr.Zero) SelectObject(mem, old);
                if (bmp != IntPtr.Zero) DeleteObject(bmp);
                DeleteDC(mem); ReleaseDC(IntPtr.Zero, screen);
            }
        }

        bool GameWindow(long now, out Rectangle win)
        {
            win = Rectangle.Empty;
            if (now - gameLook > 3000 || game == IntPtr.Zero) { gameLook = now; try { M.Proc.Refresh(); game = M.Proc.MainWindowHandle; } catch { game = IntPtr.Zero; } }
            IntPtr fg = GetForegroundWindow();
            if (game == IntPtr.Zero || IsIconic(game) || (fg != game && fg != trainer && fg != Handle)) return false;
            RECT rc; POINT pt = new POINT();
            if (!GetClientRect(game, out rc) || !ClientToScreen(game, ref pt) || rc.R < 50 || rc.B < 50) return false;
            win = new Rectangle(pt.X, pt.Y, rc.R, rc.B); return true;
        }
    }
}
