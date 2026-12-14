using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows.Forms;

namespace CottonTrainer
{
    public class GoalInfo
    {
        public string Name; public int TextId, Have, Need; public AreaInfo Area;
        public bool Known;
        public readonly List<string> Quests = new List<string>();
        public bool Same(GoalInfo o) { return o != null && o.TextId == TextId && o.Area.Hash == Area.Hash; }
    }
    public class AreaInfo
    {
        public string Name; public long Hash, Realm; public string RealmName; public bool Visited; public readonly List<GoalInfo> Goals = new List<GoalInfo>();
        public int Have { get { int n = 0; foreach (GoalInfo g in Goals) n += g.Have; return n; } }
        public int Need { get { int n = 0; foreach (GoalInfo g in Goals) n += g.Need; return n; } }
    }
    public class RealmInfo
    {
        public string Name; public readonly List<AreaInfo> Areas = new List<AreaInfo>();
        public int Have { get { int n = 0; foreach (AreaInfo a in Areas) n += a.Have; return n; } }
        public int Need { get { int n = 0; foreach (AreaInfo a in Areas) n += a.Need; return n; } }
    }
    public class CollectionData
    {
        public readonly List<RealmInfo> Realms = new List<RealmInfo>();
        public int Have { get { int n = 0; foreach (RealmInfo r in Realms) n += r.Have; return n; } }
        public int Need { get { int n = 0; foreach (RealmInfo r in Realms) n += r.Need; return n; } }
    }

    public class CollectionReader : IDisposable
    {
        public const long MAP = 0x5DB2C80; const long QUESTS = 0x5DB43B0;
        readonly GameMemory M; readonly Func<long> player; readonly Thread thread;
        volatile bool stop; readonly ManualResetEventSlim wake = new ManualResetEventSlim();
        volatile bool active;
        public bool Active { get { return active; } set { if (value == active) return; active = value; if (value) wake.Set(); } }
        public volatile CollectionData Data;
        volatile GoalInfo goal; readonly Waypoint way; Dictionary<long, long> lastQuests;
        public GoalInfo Goal { get { return goal; } set { goal = value; if (value == null) PointTo(null); wake.Set(); } }
        public Action<EspTarget> PointTo = t => { };
        public volatile string Finished;
        public Func<EspScanner> Scanner { set { way.Scanner = value; } }
        public volatile string State = "Loading…";
        static Dictionary<int, string> texts;

        public CollectionReader(GameMemory m, Func<long> player)
        {
            M = m; this.player = player; way = new Waypoint(m, player);
            thread = new Thread(Loop) { IsBackground = true, Priority = ThreadPriority.BelowNormal, Name = "collection" };
        }
        public void Start() { thread.Start(); }
        public void Dispose() { stop = true; wake.Set(); if (thread.IsAlive) thread.Join(2000); }

        void Loop()
        {
            while (!stop)
            {
                wake.Wait(goal != null ? 1000 : 2000); wake.Reset();
                if (stop || (!active && goal == null)) continue;
                if (player() == 0) { State = "Load a save first"; PointTo(null); continue; }
                try
                {
                    CollectionData d = Read();
                    if (d != null && d.Need > 0) { Data = d; State = ""; }
                    else if (Data == null) State = "Loading…";
                    GoalInfo g = goal, now = null;
                    if (g == null || d == null || d.Need <= 0) continue;
                    foreach (RealmInfo r in d.Realms) foreach (AreaInfo a in r.Areas) foreach (GoalInfo q in a.Goals) if (q.Same(g)) now = q;
                    if (now == null) continue;
                    if (now.Have >= now.Need) { if (goal == g) { goal = null; Finished = now.Name + " · " + now.Area.Name; PointTo(null); } continue; }
                    EspTarget t = way.Update(now, QuestState);
                    if (goal == g) PointTo(t);
                    if (goal != g && goal == null) PointTo(null);
                }
                catch { }
            }
        }

        int QuestState(string name) { long e; Dictionary<long, long> q = lastQuests; if (q == null || !q.TryGetValue(NameHash(name), out e)) return -1; byte[] b = R(e + 0x3C, 1); return b == null ? -1 : b[0]; }

        public CollectionData Read()
        {
            long m = M.Base + MAP;
            int infos = I(m + 0x3DC), realms = I(m + 0x3E0), regions = I(m + 0x3E4);
            if (infos <= 0 || infos > 8192 || realms <= 0 || realms > 64 || regions <= 0 || regions > 2048) return null;
            long[] info = Qs(Q(m), infos), hash = Qs(Q(m + 8), infos), order = Qs(Q(m + 0x30), realms), owner = Qs(Q(m + 0x48), regions);
            int[] type = Is(Q(m + 0x10), infos), state = Is(Q(m + 0x28), infos), index = Is(Q(m + 0x50), regions), seen = Is(Q(m + 0x58), regions);
            Dictionary<long, long> quests = Quests(); lastQuests = quests;
            if (info == null || hash == null || order == null || owner == null || type == null || state == null || index == null || quests == null) return null;

            var data = new CollectionData();
            foreach (long realm in order)
            {
                int ri = Array.IndexOf(hash, realm); if (ri < 0 || info[ri] == 0) continue;
                var r = new RealmInfo { Name = TextOf(I(info[ri] + 0xC)) };
                for (int i = 0; i < regions; i++)
                {
                    if (stop) return null;
                    int j = index[i];
                    if (owner[i] != realm || j < 0 || j >= infos || type[j] != 1 || info[j] == 0) continue;
                    long o = info[j]; int n = I(o + 0x48); if (n <= 0 || n > 64) continue;
                    long[] goals = Qs(Q(o + 0x40), n); if (goals == null) continue;
                    var a = new AreaInfo { Name = TextOf(I(o + 0xC)), Hash = hash[j], Realm = realm, RealmName = r.Name, Visited = state[j] == 2 };
                    for (int gn = 0; gn < goals.Length; gn++)
                    {
                        long g = goals[gn];
                        if (g == 0) continue;
                        int c = I(g + 0x18); if (c <= 0 || c > 512) continue;
                        long[] names = Qs(Q(g + 0x10), c); if (names == null) continue;
                        var gi = new GoalInfo { TextId = I(g + 8), Area = a }; gi.Name = TextOf(gi.TextId); gi.Known = seen == null || gn > 31 || (seen[i] >> gn & 1) != 0;
                        foreach (long s in names) { long e; string qn = Str(s); gi.Quests.Add(qn); if (quests.TryGetValue(NameHash(qn), out e)) AddQuest(gi, e); }
                        if (gi.Need > 0) a.Goals.Add(gi);
                    }
                    if (a.Goals.Count > 0) r.Areas.Add(a);
                }
                if (r.Areas.Count > 0) data.Realms.Add(r);
            }
            return data;
        }

        Dictionary<long, long> Quests()
        {
            long t = Q(M.Base + QUESTS); if (t == 0) return null;
            int n = I(t + 8); if (n <= 0 || n > 200000) return null;
            long[] q = Qs(Q(t + 0x18), (n + 1) * 2); if (q == null) return null;
            var d = new Dictionary<long, long>(n);
            for (int i = 0; i + 1 < q.Length; i += 2) if (q[i] != 0 && q[i + 1] > 0x10000 && q[i + 1] < 0x7FFFFFFFFFFF) d[q[i]] = q[i + 1];
            return d;
        }

        void AddQuest(GoalInfo gi, long e)
        {
            byte[] b = R(e, 0x40); if (b == null) return;
            long def = BitConverter.ToInt64(b, 0x28); int have = BitConverter.ToInt32(b, 0x38); bool done = b[0x3C] == 4;
            int need = -1;
            byte[] d = def == 0 ? null : R(def, 0x80);
            if (d != null && d[0x2E] == 3)
            {
                need = 0; int cur = BitConverter.ToInt32(d, 0x78);
                if (cur >= 0 && BitConverter.ToInt32(d, 0x48) > cur)
                {
                    long r = Q(Q_(d, 0x40) + 8L * cur); byte[] q = r == 0 ? null : R(r, 0x20);
                    if (q != null && q[0] == 2) need = BitConverter.ToInt32(q, 0x18);
                    else if (q != null && q[0] == 0) need = (int)BitConverter.ToSingle(q, 0x10);
                }
            }
            if (need == 0) { need = 1; have = done ? 1 : 0; }
            else if (done && have != need) { have = Math.Min(have, need); need = have; }
            gi.Have += Math.Max(0, have); gi.Need += Math.Max(0, need);
        }
        static long Q_(byte[] b, int o) { return BitConverter.ToInt64(b, o); }

        public static long NameHash(string s)
        {
            ulong h = 0;
            foreach (char ch in s) { uint c = ch >= 'a' && ch <= 'z' ? (uint)(ch - 32) : ch; h = unchecked((h + c) * 0x401); h ^= h >> 6; }
            return unchecked((long)h);
        }

        static string TextOf(int id)
        {
            if (texts == null)
            {
                var t = new Dictionary<int, string>();
                using (Stream s = typeof(CollectionReader).Assembly.GetManifestResourceStream("CollectionTexts.txt"))
                    if (s != null)
                        using (var r = new StreamReader(s, Encoding.UTF8))
                            for (string l; (l = r.ReadLine()) != null;) { int tab = l.IndexOf('\t'), id2; if (tab > 0 && int.TryParse(l.Substring(0, tab), out id2)) t[id2] = l.Substring(tab + 1); }
                texts = t;
            }
            string v; return texts.TryGetValue(id, out v) ? v : "#" + id;
        }

        byte[] R(long a, int n) { byte[] b = new byte[n]; return a > 0x10000 && M.ReadDirect(a, b, n) ? b : null; }
        long Q(long a) { byte[] b = R(a, 8); return b == null ? 0 : BitConverter.ToInt64(b, 0); }
        int I(long a) { byte[] b = R(a, 4); return b == null ? 0 : BitConverter.ToInt32(b, 0); }
        long[] Qs(long a, int n) { byte[] b = R(a, n * 8); if (b == null) return null; var r = new long[n]; Buffer.BlockCopy(b, 0, r, 0, b.Length); return r; }
        int[] Is(long a, int n) { byte[] b = R(a, n * 4); if (b == null) return null; var r = new int[n]; Buffer.BlockCopy(b, 0, r, 0, b.Length); return r; }
        string Str(long a)
        {
            byte[] b = R(a, 120) ?? R(a, 48); if (b == null) return "";
            int e = Array.IndexOf(b, (byte)0); return Encoding.Latin1.GetString(b, 0, e < 0 ? b.Length : e);
        }
    }

    class CollectionView : CControl
    {
        const int HeadH = 62, LeftW = 200, Gap = 14, RealmH = 42, ListTop = HeadH + Gap + 40, Pad = 12;
        const TextFormatFlags TF = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.PreserveGraphicsClipping;
        static readonly Color Done = Color.FromArgb(96, 214, 150);
        CollectionData data; string message = "Start the game first", realm; bool hideDone; int scroll, contentH, grabY = -1, grabScroll, hover = -1;
        readonly List<KeyValuePair<Rectangle, GoalInfo>> rows = new List<KeyValuePair<Rectangle, GoalInfo>>(); GoalInfo hoverGoal, picked;
        public event Action<GoalInfo> Picked;
        public void SetPicked(GoalInfo g) { picked = g; Invalidate(); }
        GoalInfo GoalAt(Point p) { if (ListRect.Contains(p)) foreach (var r in rows) if (r.Key.Contains(p)) return r.Value; return null; }

        public CollectionView() { BackColor = Theme.Bg; }

        public void Show(CollectionData d, string state)
        {
            string msg = d == null ? (string.IsNullOrEmpty(state) ? "Loading…" : state) : "";
            if (ReferenceEquals(d, data) && msg == message) return;
            data = d; message = msg;
            if (d != null && Current() == null && d.Realms.Count > 0) realm = d.Realms[0].Name;
            Invalidate();
        }
        RealmInfo Current() { if (data != null) foreach (RealmInfo r in data.Realms) if (r.Name == realm) return r; return null; }

        Rectangle ListRect { get { return new Rectangle(LeftW + Gap + 1, ListTop, Width - LeftW - Gap - 2, Height - ListTop - 8); } }
        Rectangle HideRect { get { return new Rectangle(Width - 12 - 112, HeadH + Gap + 8, 112, 24); } }
        Rectangle RealmRect(int i) { return new Rectangle(6, HeadH + Gap + 6 + i * RealmH, LeftW - 12, RealmH - 4); }
        int MaxScroll { get { return Math.Max(0, contentH - ListRect.Height); } }
        Rectangle Thumb
        {
            get
            {
                Rectangle l = ListRect; if (MaxScroll == 0) return Rectangle.Empty;
                int h = Math.Max(28, l.Height * l.Height / contentH);
                return new Rectangle(l.Right - 9, l.Y + (int)((long)(l.Height - h) * scroll / MaxScroll), 5, h);
            }
        }
        void ScrollTo(int v) { v = Math.Max(0, Math.Min(MaxScroll, v)); if (v != scroll) { scroll = v; Invalidate(); } }

        protected override void OnMouseWheel(MouseEventArgs e) { ScrollTo(scroll - e.Delta / 2); HandledMouseEventArgs h = e as HandledMouseEventArgs; if (h != null) h.Handled = true; }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            Focus();
            if (data == null) return;
            Rectangle t = Thumb; t.Inflate(6, 0);
            if (t.Contains(e.Location)) { grabY = e.Y; grabScroll = scroll; return; }
            if (HideRect.Contains(e.Location)) { hideDone = !hideDone; scroll = 0; Invalidate(); return; }
            for (int i = 0; i < data.Realms.Count; i++) if (RealmRect(i).Contains(e.Location)) { realm = data.Realms[i].Name; scroll = 0; Invalidate(); return; }
            GoalInfo q = GoalAt(e.Location);
            if (q != null) { picked = q.Same(picked) ? null : q; Invalidate(); if (Picked != null) Picked(picked); }
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            if (grabY >= 0) { int free = ListRect.Height - Thumb.Height; if (free > 0) ScrollTo(grabScroll + (int)((long)(e.Y - grabY) * MaxScroll / free)); return; }
            int h = -1;
            if (data != null) { if (HideRect.Contains(e.Location)) h = 1000; for (int i = 0; i < data.Realms.Count; i++) if (RealmRect(i).Contains(e.Location)) h = i; }
            GoalInfo q = data == null ? null : GoalAt(e.Location);
            if (h != hover || q != hoverGoal) { hover = h; hoverGoal = q; Cursor = h >= 0 || q != null ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }
        protected override void OnMouseUp(MouseEventArgs e) { grabY = -1; }
        protected override void OnMouseLeave(EventArgs e) { if (hover != -1 || hoverGoal != null) { hover = -1; hoverGoal = null; Invalidate(); } }

        static void Card(Graphics g, Rectangle r)
        {
            using (GraphicsPath p = Theme.Round(new RectangleF(r.X + .5f, r.Y + .5f, r.Width - 1, r.Height - 1), 7))
            using (SolidBrush b = new SolidBrush(Theme.Inline)) using (Pen pen = new Pen(Theme.Border)) { g.FillPath(b, p); g.DrawPath(pen, p); }
        }
        static void Bar(Graphics g, int x, int y, int w, int h, int have, int need)
        {
            using (GraphicsPath p = Theme.Round(new RectangleF(x, y, w, h), h / 2f)) using (SolidBrush b = new SolidBrush(Theme.Element)) g.FillPath(b, p);
            if (have <= 0 || need <= 0) return;
            float f = Math.Max(h, w * Math.Min(1f, have / (float)need));
            using (GraphicsPath p = Theme.Round(new RectangleF(x, y, f, h), h / 2f)) using (SolidBrush b = new SolidBrush(have >= need ? Done : Theme.Accent)) g.FillPath(b, p);
        }
        static void RightText(Graphics g, string s, Font f, int right, int y, Color c) { TextRenderer.DrawText(g, s, f, new Point(right - TextRenderer.MeasureText(g, s, f, Size.Empty, TF).Width, y), c, TF); }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Bg);
            Card(g, new Rectangle(0, 0, Width, HeadH));
            TextRenderer.DrawText(g, "Everything on the map", Theme.Bold, new Point(Pad, 11), Theme.Text, TF);
            if (data == null) { TextRenderer.DrawText(g, message, Theme.Small, new Point(Pad, 34), Theme.Dim, TF); return; }
            TextRenderer.DrawText(g, "Click an item to mark it in the game", Theme.Small, new Point(Pad + 168, 13), Theme.IconSel, TF);
            int have = data.Have, need = data.Need;
            RightText(g, have + " of " + need + " found  ·  " + (need - have) + " left", Theme.Bold, Width - Pad, 11, Theme.Text);
            Bar(g, Pad, 40, Width - 2 * Pad, 8, have, need);

            Card(g, new Rectangle(0, HeadH + Gap, LeftW, Height - HeadH - Gap));
            for (int i = 0; i < data.Realms.Count; i++)
            {
                RealmInfo r = data.Realms[i]; Rectangle rc = RealmRect(i); bool sel = r.Name == realm;
                if (sel || hover == i) using (GraphicsPath p = Theme.Round(rc, 6)) using (SolidBrush b = new SolidBrush(sel ? Theme.Element : Theme.Mix(Theme.Inline, Theme.Element, 0.5f))) g.FillPath(b, p);
                int h = r.Have, n = r.Need;
                TextRenderer.DrawText(g, r.Name, Theme.Body, new Point(rc.X + 8, rc.Y + 6), sel ? Theme.Text : Theme.Dim, TF);
                RightText(g, h + "/" + n, Theme.Small, rc.Right - 8, rc.Y + 7, h >= n ? Done : Theme.Dim);
                using (SolidBrush b = new SolidBrush(sel ? Theme.Border2 : Theme.Element)) g.FillRectangle(b, rc.X + 8, rc.Bottom - 8, rc.Width - 16, 3);
                if (h > 0) using (SolidBrush b = new SolidBrush(h >= n ? Done : Theme.Accent)) g.FillRectangle(b, rc.X + 8, rc.Bottom - 8, Math.Max(3, (rc.Width - 16) * Math.Min(h, n) / n), 3);
            }

            Card(g, new Rectangle(LeftW + Gap, HeadH + Gap, Width - LeftW - Gap, Height - HeadH - Gap));
            RealmInfo cur = Current(); if (cur == null) return;
            TextRenderer.DrawText(g, cur.Name, Theme.Bold, new Point(LeftW + Gap + Pad, HeadH + Gap + 11), Theme.Text, TF);
            Rectangle hb = HideRect;
            using (GraphicsPath p = Theme.Round(new RectangleF(hb.X + .5f, hb.Y + .5f, hb.Width - 1, hb.Height - 1), 5))
            using (SolidBrush b = new SolidBrush(hideDone ? Theme.Accent : hover == 1000 ? Theme.Border2 : Theme.Element)) using (Pen pen = new Pen(hideDone ? Theme.Accent : Theme.Border2)) { g.FillPath(b, p); g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, "Only what's left", Theme.Small, hb, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            using (Pen pen = new Pen(Theme.Border)) g.DrawLine(pen, LeftW + Gap + 10, ListTop - 4, Width - 10, ListTop - 4);

            Rectangle l = ListRect; contentH = Draw(g, cur, l, false);
            if (scroll > MaxScroll) scroll = MaxScroll;
            rows.Clear(); g.SetClip(l); Draw(g, cur, l, true); g.ResetClip();
            Rectangle t = Thumb;
            if (t != Rectangle.Empty) using (GraphicsPath p = Theme.Round(t, 2.5f)) using (SolidBrush b = new SolidBrush(Theme.Border2)) g.FillPath(b, p);
        }

        int Draw(Graphics g, RealmInfo r, Rectangle l, bool paint)
        {
            int y = 6, x = l.X + Pad - 1, right = l.Right - 18;
            foreach (AreaInfo a in r.Areas)
            {
                int h = a.Have, n = a.Need; if (hideDone && h >= n) continue;
                int top = l.Y + y - scroll;
                if (paint && top > l.Bottom) break;
                if (paint && top > l.Y - 24)
                {
                    TextRenderer.DrawText(g, a.Name + (a.Visited ? "" : "  (not visited yet)"), Theme.Bold, new Point(x, top), a.Visited ? Theme.Text : Theme.Dim, TF);
                    RightText(g, h + "/" + n, Theme.Bold, right, top, h >= n ? Done : Theme.Text);
                }
                y += 23;
                foreach (GoalInfo q in a.Goals)
                {
                    bool done = q.Have >= q.Need; if (hideDone && done) continue;
                    top = l.Y + y - scroll;
                    if (paint && top > l.Y - 20 && top < l.Bottom)
                    {
                        bool sel = !done && q.Same(picked), hot = !done && q.Same(hoverGoal);
                        if (!done) rows.Add(new KeyValuePair<Rectangle, GoalInfo>(new Rectangle(x, top - 2, right - x + 6, 19), q));
                        if (sel || hot) using (GraphicsPath p = Theme.Round(new RectangleF(x + 2, top - 2, right - x + 4, 19), 5)) using (SolidBrush b = new SolidBrush(sel ? Theme.Border2 : Theme.Element)) g.FillPath(b, p);
                        if (sel || hot) TextRenderer.DrawText(g, Theme.MapPin, Theme.Icon(12), new Point(x - 8 + 12, top + 2), sel ? Theme.Accent : Theme.IconSel, TF);
                        TextRenderer.DrawText(g, q.Name + (done || q.Known || !a.Visited ? "" : "  (still hidden on your map)"), Theme.Small, new Point(x + 22, top), done ? Theme.IconDim : sel || hot ? Theme.Text : Theme.Dim, TF);
                        RightText(g, done ? "all " + q.Need : q.Have + "/" + q.Need + "  ·  " + (q.Need - q.Have) + " left", Theme.Small, right, top, done ? Theme.IconDim : Theme.Text);
                    }
                    y += 19;
                }
                y += 11;
            }
            if (y == 6)
            {
                if (paint) TextRenderer.DrawText(g, "Everything here is found.", Theme.Body, new Point(x, l.Y + y), Done, TF);
                y += 24;
            }
            return y;
        }
    }
}
