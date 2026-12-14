using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Windows.Forms;

namespace CottonTrainer
{
    static class Theme
    {
        public static readonly Color Bg = Color.FromArgb(13, 17, 28);
        public static readonly Color Inline = Color.FromArgb(19, 26, 43);
        public static readonly Color Element = Color.FromArgb(27, 37, 61);
        public static readonly Color Border = Color.FromArgb(30, 41, 68);
        public static readonly Color Border2 = Color.FromArgb(54, 74, 118);
        public static readonly Color Accent = Color.FromArgb(64, 140, 255);
        public static readonly Color Text = Color.FromArgb(233, 240, 252);
        public static readonly Color Dim = Color.FromArgb(138, 154, 184);
        public static readonly Color IconDim = Color.FromArgb(102, 114, 143);
        public static readonly Color IconSel = Color.FromArgb(136, 152, 191);
        public static readonly Font Body = new Font("Segoe UI", 9.5f);
        public static readonly Font Small = new Font("Segoe UI", 8.5f);
        public static readonly Font Bold = new Font("Segoe UI Semibold", 9.5f);
        public static readonly Font Title = new Font("Segoe UI Semibold", 12f);
        public static readonly string IconFamily = Installed("Segoe Fluent Icons") ? "Segoe Fluent Icons" : "Segoe MDL2 Assets";
        static bool Installed(string family) { try { using (new FontFamily(family)) return true; } catch { return false; } }

        public const string Shield = "\uEA18", Person = "\uE77B", Globe = "\uE774", Bank = "\uE825", CheckList = "\uE9D5", MapPin = "\uE707", Eye = "\uE7B3", Settings = "\uE713";
        public const string Heart = "\uEB51", Swords = "\uF272", Flash = "\uE945", People = "\uE716", Send = "\uE724", Pulse = "\uE9D9", Stopwatch = "\uE916", Swap = "\uE8AB", Camera = "\uE722",
                            Coins = "\uE8C7", Tools = "\uE90F", Up = "\uE74A", Star = "\uE734", Bulb = "\uEA80", Link = "\uE71B", Filter = "\uE71C", Sliders = "\uE9E9", Menu = "\uE765", Save = "\uE74E", Refresh = "\uE72C";

        public static Color Mix(Color a, Color b, float t)
        {
            t = Math.Max(0, Math.Min(1, t));
            return Color.FromArgb((int)(a.R + (b.R - a.R) * t), (int)(a.G + (b.G - a.G) * t), (int)(a.B + (b.B - a.B) * t));
        }

        public static GraphicsPath Round(RectangleF r, float rad)
        {
            GraphicsPath p = new GraphicsPath();
            float d = rad * 2;
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        public static void Prep(Graphics g)
        {
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
        }

        static readonly Dictionary<float, Font> iconFonts = new Dictionary<float, Font>();
        public static Font Icon(float px)
        {
            Font f;
            if (!iconFonts.TryGetValue(px, out f)) { f = new Font(IconFamily, px, GraphicsUnit.Pixel); iconFonts[px] = f; }
            return f;
        }
    }

    static class Anim
    {
        class Tw { public object Key; public Action<float> Set; public float From, To, Dur, T; public Action Done; }
        static readonly List<Tw> list = new List<Tw>();
        static readonly Timer timer = new Timer { Interval = 15 };
        static DateTime last = DateTime.Now;
        static Anim() { timer.Tick += (s, e) => Step(); }

        public static float QuintOut(float t) { t = 1 - t; return 1 - t * t * t * t * t; }

        public static void To(object key, float from, float to, float seconds, Action<float> set, Action done = null)
        {
            list.RemoveAll(x => ReferenceEquals(x.Key, key));
            list.Add(new Tw { Key = key, Set = set, From = from, To = to, Dur = seconds, T = 0, Done = done });
            if (!timer.Enabled) { last = DateTime.Now; timer.Start(); }
        }

        static void Step()
        {
            DateTime now = DateTime.Now;
            float dt = (float)(now - last).TotalSeconds; last = now;
            for (int i = list.Count - 1; i >= 0; i--)
            {
                if (i >= list.Count) continue;
                Tw tw = list[i];
                tw.T += dt;
                float k = tw.Dur <= 0 ? 1 : Math.Min(1, tw.T / tw.Dur);
                tw.Set(tw.From + (tw.To - tw.From) * QuintOut(k));
                if (k >= 1) { list.Remove(tw); if (tw.Done != null) tw.Done(); }
            }
            if (list.Count == 0) timer.Stop();
        }
    }

    class CControl : Control
    {
        public CControl()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw | ControlStyles.SupportsTransparentBackColor, true);
            BackColor = Theme.Inline; ForeColor = Theme.Text; Font = Theme.Body;
        }
    }

    class Section : Panel
    {
        public string Caption; public string Glyph;
        int next = 36;
        public Section(string caption, string glyph, int width)
        {
            Caption = caption; Glyph = glyph;
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.UserPaint | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.Bg; Width = width; Height = next + 8;
        }
        public T Add<T>(T c) where T : Control
        {
            c.Location = new Point(8, next); c.Width = Width - 16;
            Controls.Add(c); next += c.Height + 4; Height = next + 6;
            return c;
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g);
            using (GraphicsPath p = Theme.Round(new RectangleF(0.5f, 0.5f, Width - 1, Height - 1), 7))
            using (SolidBrush b = new SolidBrush(Theme.Inline)) using (Pen pen = new Pen(Theme.Border))
            { g.FillPath(b, p); g.DrawPath(pen, p); }
            float x = 12;
            if (Glyph != null) { TextRenderer.DrawText(g, Glyph, Theme.Icon(14), new Point(10, 10), Theme.IconSel, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix); x = 32; }
            TextRenderer.DrawText(g, Caption, Theme.Bold, new Point((int)x, 9), Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            using (Pen pen = new Pen(Theme.Border)) g.DrawLine(pen, 10, 30, Width - 10, 30);
        }
    }

    class KeyChip
    {
        public Keys Key; public bool Listening;
        public Rectangle Rect;
        public static KeyChip Active;
        public string Text { get { return Listening ? "Press…" : Key == Keys.None ? "Set key" : KeyName(Key); } }
        public static string KeyName(Keys k)
        {
            switch (k)
            {
                case Keys.Insert: return "INS"; case Keys.Delete: return "DEL"; case Keys.Home: return "HOME"; case Keys.End: return "END";
                case Keys.PageUp: return "PGUP"; case Keys.Next: return "PGDN"; case Keys.LShiftKey: return "LSHIFT"; case Keys.RShiftKey: return "RSHIFT";
                case Keys.LControlKey: return "LCTRL"; case Keys.RControlKey: return "RCTRL"; case Keys.LMenu: return "LALT"; case Keys.RMenu: return "RALT";
                case Keys.Capital: return "CAPS"; case Keys.Return: return "ENTER"; case Keys.Space: return "SPACE"; case Keys.Back: return "BKSP"; case Keys.Escape: return "ESC";
                case Keys.Oemtilde: return "~"; case Keys.OemMinus: return "-"; case Keys.Oemplus: return "="; case Keys.Oemcomma: return ","; case Keys.OemPeriod: return "."; case Keys.OemQuestion: return "/";
                case Keys.OemOpenBrackets: return "["; case Keys.OemCloseBrackets: return "]"; case Keys.OemSemicolon: return ";"; case Keys.OemQuotes: return "'"; case Keys.OemPipe: return "\\"; case Keys.OemBackslash: return "<";
                case Keys.Multiply: return "NUM*"; case Keys.Add: return "NUM+"; case Keys.Subtract: return "NUM-"; case Keys.Divide: return "NUM/"; case Keys.Decimal: return "NUM."; case Keys.NumLock: return "NUMLK";
                case Keys.Scroll: return "SCRLK"; case Keys.PrintScreen: return "PRTSC"; case Keys.Pause: return "PAUSE"; case Keys.LWin: return "LWIN"; case Keys.RWin: return "RWIN"; case Keys.Apps: return "MENU";
                case Keys.XButton1: return "MB4"; case Keys.XButton2: return "MB5"; case Keys.MButton: return "MB3";
            }
            string s = k.ToString();
            if (s.StartsWith("NumPad")) return "NUM" + s.Substring(6);
            if (s.StartsWith("D") && s.Length == 2) return s.Substring(1);
            return s.ToUpperInvariant();
        }
        public void Draw(Graphics g, Font f)
        {
            using (GraphicsPath p = Theme.Round(new RectangleF(Rect.X + 0.5f, Rect.Y + 0.5f, Rect.Width - 1, Rect.Height - 1), 4))
            using (SolidBrush b = new SolidBrush(Listening ? Theme.Border2 : Theme.Element)) using (Pen pen = new Pen(Theme.Border2))
            { g.FillPath(b, p); g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, Text, f, Rect, Listening ? Theme.Text : Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    class ToggleRow : CControl
    {
        public string Label; public bool On; public KeyChip Chip; public bool Unavailable;
        public event Action<bool> Changed;
        float knob;
        public ToggleRow(string label, Keys key, bool hasKey = true)
        {
            Label = label; Height = 32; Cursor = Cursors.Hand;
            if (hasKey) Chip = new KeyChip { Key = key };
        }
        public void Set(bool on, bool fire = true)
        {
            if (Unavailable) on = false;
            if (on == On) return;
            On = on;
            Anim.To(this, knob, on ? 1 : 0, 0.3f, v => { knob = v; Invalidate(); });
            if (fire && Changed != null) Changed(on);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (Chip != null && Chip.Rect.Contains(e.Location)) { if (KeyChip.Active != null) KeyChip.Active.Listening = false; Chip.Listening = true; KeyChip.Active = Chip; Parent.Parent.Invalidate(true); return; }
            if (!Unavailable) Set(!On);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g);
            g.Clear(Theme.Inline);
            RectangleF sw = new RectangleF(Width - 44, 8, 36, 16);
            using (GraphicsPath p = Theme.Round(sw, 8))
            using (SolidBrush b = new SolidBrush(Theme.Mix(Theme.Element, Theme.Accent, knob))) using (Pen pen = new Pen(Theme.Mix(Theme.Border2, Theme.Accent, knob)))
            { g.FillPath(b, p); g.DrawPath(pen, p); }
            float kx = sw.X + 2 + knob * 20;
            using (SolidBrush kb = new SolidBrush(Theme.Mix(Theme.Dim, Color.White, knob))) g.FillEllipse(kb, kx, sw.Y + 2, 12, 12);
            if (Chip != null)
            {
                int w = Math.Max(56, TextRenderer.MeasureText(Chip.Text, Theme.Small).Width + 10);
                Chip.Rect = new Rectangle(Width - 52 - w, 7, w, 18);
                Chip.Draw(g, Theme.Small);
            }
            int room = (Chip != null ? Chip.Rect.X : Width - 52) - 6 - 6;
            TextRenderer.DrawText(g, Label + (Unavailable ? "  (unavailable)" : ""), Font, new Rectangle(6, 7, room, 20), Unavailable ? Theme.IconDim : Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix | TextFormatFlags.EndEllipsis);
        }
    }

    class SliderRow : CControl
    {
        public string Label; public double Min, Max, Step, Value; public string Format;
        public bool Unavailable;
        public bool Whole;
        public event Action<double> Changed;
        public readonly TextBox Box = new TextBox();
        bool drag; float shown;
        string prefix = "", suffix = ""; int decimals;
        const int BoxW = 44;
        static readonly System.Globalization.CultureInfo Inv = System.Globalization.CultureInfo.InvariantCulture;

        public SliderRow(string label, double min, double max, double step, double value, string format)
        {
            Label = label; Min = min; Max = max; Step = step; Value = value; Format = format; Height = 44; Cursor = Cursors.Hand;
            SetStyle(ControlStyles.Selectable, true);
            shown = Frac(value);
            ParseFormat(format);
            Box.BorderStyle = BorderStyle.None; Box.BackColor = Theme.Element; Box.ForeColor = Theme.Text; Box.Font = Theme.Small;
            Box.TextAlign = HorizontalAlignment.Right; Box.Width = BoxW; Box.Cursor = Cursors.IBeam;
            Box.KeyPress += (s, e) =>
            {
                if (e.KeyChar == '\r') { Commit(); Box.SelectAll(); e.Handled = true; return; }
                if (e.KeyChar == (char)27) { ShowValue(true); Box.SelectAll(); e.Handled = true; return; }
                if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar) && e.KeyChar != '.' && e.KeyChar != ',' && e.KeyChar != '-') e.Handled = true;
            };
            Box.Leave += (s, e) => Commit();
            Box.GotFocus += (s, e) => { Invalidate(); Box.BeginInvoke(new Action(Box.SelectAll)); };
            Box.LostFocus += (s, e) => Invalidate();
            Controls.Add(Box);
            ShowValue(true);
        }

        void ParseFormat(string f)
        {
            bool quoted = false, seenNum = false, afterDot = false;
            foreach (char c in f)
            {
                if (c == '\'') { quoted = !quoted; continue; }
                if (!quoted && (c == '0' || c == '#' || c == '.'))
                {
                    seenNum = true;
                    if (c == '.') afterDot = true; else if (afterDot) decimals++;
                    continue;
                }
                if (seenNum) suffix += c; else prefix += c;
            }
        }
        string NumText(double v) { return v.ToString("0." + new string('0', decimals) + new string('#', Math.Max(0, 3 - decimals)), Inv); }
        void ShowValue(bool force) { if (force || !Box.Focused) Box.Text = NumText(Value); }

        void Commit()
        {
            double v;
            string t = Box.Text.Trim().Replace(',', '.');
            if (Unavailable || !double.TryParse(t, System.Globalization.NumberStyles.Float, Inv, out v) || double.IsNaN(v) || double.IsInfinity(v))
            { ShowValue(true); return; }
            SetExact(v, true);
            ShowValue(true);
        }

        float Frac(double v) { return (float)((v - Min) / (Max - Min)); }
        Rectangle Track { get { return new Rectangle(6, 30, Width - 12, 6); } }
        public void SetValue(double v, bool fire) { Apply(Math.Round(v / Step) * Step, fire); }
        public void SetExact(double v, bool fire) { if (Whole) v = Math.Round(v); Apply(Math.Round(v, 3), fire); }
        void Apply(double v, bool fire)
        {
            v = Math.Max(Min, Math.Min(Max, v));
            bool changed = Math.Abs(v - Value) > 1e-9;
            Value = v;
            ShowValue(false);
            Anim.To(this, shown, Frac(v), drag ? 0.08f : 0.3f, f => { shown = f; Invalidate(); });
            if (changed && fire && Changed != null) Changed(v);
        }
        void FromMouse(int x) { Rectangle t = Track; SetValue(Min + (Max - Min) * Math.Max(0, Math.Min(1, (x - t.X) / (double)t.Width)), true); }
        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (Unavailable) return;
            if (Box.Focused) Focus();
            if (e.Y < Track.Y - 10) return;
            drag = true; FromMouse(e.X);
        }
        protected override void OnMouseMove(MouseEventArgs e) { if (drag) FromMouse(e.X); }
        protected override void OnMouseUp(MouseEventArgs e) { drag = false; }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            int sw = suffix.Length > 0 ? TextRenderer.MeasureText(suffix, Theme.Small, Size.Empty, TextFormatFlags.NoPadding).Width + 2 : 0;
            Box.Location = new Point(Width - 14 - sw - BoxW, 7);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            TextRenderer.DrawText(g, Label + (Unavailable ? "  (unavailable)" : ""), Font, new Point(6, 5), Unavailable ? Theme.IconDim : Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            RectangleF boxR = new RectangleF(Box.Left - 4.5f, 3.5f, Width - 8 - (Box.Left - 4.5f), Box.Height + 5);
            using (GraphicsPath p = Theme.Round(boxR, 4)) using (SolidBrush b = new SolidBrush(Theme.Element)) using (Pen pen = new Pen(Box.Focused ? Theme.Accent : Theme.Border2))
            { g.FillPath(b, p); g.DrawPath(pen, p); }
            if (prefix.Length > 0)
            {
                Size ps = TextRenderer.MeasureText(prefix, Theme.Small, Size.Empty, TextFormatFlags.NoPadding);
                TextRenderer.DrawText(g, prefix, Theme.Small, new Point((int)boxR.X - 2 - ps.Width, Box.Top), Theme.Dim, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            }
            if (suffix.Length > 0)
                TextRenderer.DrawText(g, suffix, Theme.Small, new Point(Box.Right + 2, Box.Top), Theme.Dim, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Rectangle t = Track;
            using (GraphicsPath p = Theme.Round(t, 3)) using (SolidBrush b = new SolidBrush(Theme.Border2)) g.FillPath(b, p);
            float w = Math.Max(6, t.Width * shown);
            using (GraphicsPath p = Theme.Round(new RectangleF(t.X, t.Y, w, t.Height), 3)) using (SolidBrush b = new SolidBrush(Unavailable ? Theme.IconDim : Theme.Accent)) g.FillPath(b, p);
            using (SolidBrush kb = new SolidBrush(Color.White)) g.FillEllipse(kb, t.X + w - 6, t.Y - 3, 12, 12);
        }
    }

    class ButtonRow : CControl
    {
        public string Label; public KeyChip Chip; bool hover;
        public event Action Clicked;
        public ButtonRow(string label, Keys key = Keys.None, bool hasKey = false) { Label = label; Height = 32; Cursor = Cursors.Hand; if (hasKey) Chip = new KeyChip { Key = key }; }
        public void Fire() { if (Clicked != null) Clicked(); }
        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (Chip != null && Chip.Rect.Contains(e.Location)) { if (KeyChip.Active != null) KeyChip.Active.Listening = false; Chip.Listening = true; KeyChip.Active = Chip; Parent.Parent.Invalidate(true); return; }
            Fire();
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            int right = Chip != null ? 66 : 0;
            RectangleF r = new RectangleF(2.5f, 2.5f, Width - 5 - right, Height - 5);
            using (GraphicsPath p = Theme.Round(r, 5)) using (SolidBrush b = new SolidBrush(hover ? Theme.Border2 : Theme.Element)) using (Pen pen = new Pen(Theme.Border2))
            { g.FillPath(b, p); g.DrawPath(pen, p); }
            TextRenderer.DrawText(g, Label, Font, Rectangle.Round(r), Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            if (Chip != null) { Chip.Rect = new Rectangle(Width - 60, 7, 56, 18); Chip.Draw(g, Theme.Small); }
        }
    }

    class SetRow : CControl
    {
        public string Label; public readonly TextBox Box = new TextBox(); bool hover;
        public event Action<long> SetPressed;
        Rectangle btn;
        public SetRow(string label)
        {
            Label = label; Height = 32;
            Box.BorderStyle = BorderStyle.None; Box.BackColor = Theme.Element; Box.ForeColor = Theme.Text; Box.Font = Theme.Body;
            Box.KeyPress += (s, e) => { if (!char.IsDigit(e.KeyChar) && !char.IsControl(e.KeyChar)) e.Handled = true; if (e.KeyChar == '\r') { Press(); e.Handled = true; } };
            Controls.Add(Box);
        }
        public void SetValue(long v) { if (!Box.Focused) Box.Text = v.ToString(); }
        void Press() { long v; if (long.TryParse(Box.Text, out v) && SetPressed != null) SetPressed(v); }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            btn = new Rectangle(Width - 56, 4, 52, 24);
            Box.Location = new Point(Width - 56 - 112, 8); Box.Width = 100;
        }
        protected override void OnMouseMove(MouseEventArgs e) { bool h = btn.Contains(e.Location); if (h != hover) { hover = h; Cursor = h ? Cursors.Hand : Cursors.Default; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e) { if (btn.Contains(e.Location)) Press(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            TextRenderer.DrawText(g, Label, Font, new Point(6, 7), Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            RectangleF boxR = new RectangleF(Box.Left - 6.5f, 4.5f, Box.Width + 12, 23);
            using (GraphicsPath p = Theme.Round(boxR, 4)) using (SolidBrush b = new SolidBrush(Theme.Element)) using (Pen pen = new Pen(Theme.Border2)) { g.FillPath(b, p); g.DrawPath(pen, p); }
            using (GraphicsPath p = Theme.Round(new RectangleF(btn.X + .5f, btn.Y + .5f, btn.Width - 1, btn.Height - 1), 4))
            using (SolidBrush b = new SolidBrush(hover ? Theme.Accent : Theme.Border2)) g.FillPath(b, p);
            TextRenderer.DrawText(g, "Set", Theme.Bold, btn, Theme.Text, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
    }

    class PresetRow : CControl
    {
        public string Label; public bool HasData;
        public event Action SavePressed, LoadPressed;
        Rectangle save, load; int hover = 0;
        public PresetRow(string label) { Label = label; Height = 32; }
        protected override void OnLayout(LayoutEventArgs e)
        {
            base.OnLayout(e);
            load = new Rectangle(Width - 58, 4, 54, 24);
            save = new Rectangle(Width - 118, 4, 54, 24);
        }
        protected override void OnMouseMove(MouseEventArgs e)
        {
            int h = save.Contains(e.Location) ? 1 : load.Contains(e.Location) ? 2 : 0;
            if (h != hover) { hover = h; Cursor = h != 0 ? Cursors.Hand : Cursors.Default; Invalidate(); }
        }
        protected override void OnMouseLeave(EventArgs e) { if (hover != 0) { hover = 0; Invalidate(); } }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (save.Contains(e.Location) && SavePressed != null) SavePressed();
            else if (load.Contains(e.Location) && HasData && LoadPressed != null) LoadPressed();
        }
        void Button(Graphics g, Rectangle r, string text, bool hot, bool enabled)
        {
            using (GraphicsPath p = Theme.Round(new RectangleF(r.X + .5f, r.Y + .5f, r.Width - 1, r.Height - 1), 4))
            using (SolidBrush b = new SolidBrush(!enabled ? Theme.Element : hot ? Theme.Accent : Theme.Border2)) g.FillPath(b, p);
            TextRenderer.DrawText(g, text, Theme.Bold, r, enabled ? Theme.Text : Theme.IconDim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            TextRenderer.DrawText(g, Label + (HasData ? "" : "  (empty)"), Font, new Point(6, 7), HasData ? Theme.Text : Theme.Dim, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            Button(g, save, "Save", hover == 1, true);
            Button(g, load, "Load", hover == 2, HasData);
        }
    }

    class InfoRow : CControl
    {
        public string Label; public string Value = "—";
        public InfoRow(string label) { Label = label; Height = 26; }
        public void Show(string v) { if (v != Value) { Value = v; Invalidate(); } }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            TextRenderer.DrawText(g, Label, Font, new Point(6, 4), Theme.Dim, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            int x = 6 + TextRenderer.MeasureText(g, Label, Font, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix).Width + 10;
            TextRenderer.DrawText(g, Value, Theme.Bold, new Rectangle(x, 4, Width - 8 - x, 20), Theme.Text, TextFormatFlags.Right | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }

    class NoteRow : CControl
    {
        public string Head, Body;
        public NoteRow(string head, string body, int width) { Head = head; Body = body; Width = width; Fit(); }
        const TextFormatFlags F = TextFormatFlags.WordBreak | TextFormatFlags.NoPrefix | TextFormatFlags.NoPadding;
        int HeadH { get { return string.IsNullOrEmpty(Head) ? 0 : 20; } }
        void Fit() { Height = HeadH + TextRenderer.MeasureText(Body, Theme.Small, new Size(Width - 12, 2000), F).Height + 8; }
        protected override void OnSizeChanged(EventArgs e) { base.OnSizeChanged(e); int h = Height; Fit(); if (h != Height) Invalidate(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            if (HeadH > 0) TextRenderer.DrawText(g, Head, Theme.Bold, new Point(6, 3), Theme.Text, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Body, Theme.Small, new Rectangle(6, HeadH + 3, Width - 12, Height), Theme.Dim, F);
        }
    }

    class TabButton : CControl
    {
        public string Label, Glyph; public bool Selected; float sel;
        public event Action Clicked;
        public TabButton(string label, string glyph) { Label = label; Glyph = glyph; Height = 40; Cursor = Cursors.Hand; BackColor = Theme.Inline; }
        public void Select(bool s)
        {
            if (s == Selected) return;
            Selected = s;
            Anim.To(this, sel, s ? 1 : 0, 0.3f, v => { sel = v; Invalidate(); });
        }
        protected override void OnMouseUp(MouseEventArgs e) { if (Clicked != null) Clicked(); }
        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g); g.Clear(Theme.Inline);
            if (sel > 0.01f)
            {
                using (GraphicsPath p = Theme.Round(new RectangleF(6, 3, Width - 12, Height - 6), 6))
                using (SolidBrush b = new SolidBrush(Theme.Mix(Theme.Inline, Theme.Element, sel))) g.FillPath(b, p);
                using (SolidBrush b = new SolidBrush(Color.FromArgb((int)(255 * sel), Theme.Accent))) g.FillRectangle(b, 6, 11, 3, Height - 22);
            }
            float px = 16 + 4 * sel;
            Color ic = Theme.Mix(Theme.IconDim, Theme.IconSel, sel);
            Font f = Theme.Icon((float)Math.Round(px));
            Size isz = TextRenderer.MeasureText(Glyph, f, Size.Empty, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Glyph, f, new Point(26 - isz.Width / 2, Height / 2 - isz.Height / 2), ic, TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, Label, Theme.Body, new Point(46, 11), Theme.Mix(Theme.Dim, Theme.Text, sel), TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix);
        }
    }
}
