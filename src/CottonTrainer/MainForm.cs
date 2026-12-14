using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows.Forms;

namespace CottonTrainer
{
    public class MainForm : Form
    {
        [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vk);
        [DllImport("user32.dll")] static extern bool ReleaseCapture();
        [DllImport("user32.dll")] static extern IntPtr SendMessage(IntPtr h, int msg, int wp, int lp);
        [DllImport("dwmapi.dll")] static extern int DwmSetWindowAttribute(IntPtr h, int attr, ref int val, int size);

        const string RageId = "010DBF22D67C1449";
        const int W = 886, H = 600, TitleH = 50, SideW = 184;

        GameMemory mem; Cheats cheats;
        EspScanner esp; EspOverlay overlay;
        readonly Timer attachTimer = new Timer { Interval = 1500 };
        readonly Timer keyTimer = new Timer { Interval = 25 };
        readonly Timer statTimer = new Timer { Interval = 400 };
        readonly Panel host = new Panel();
        readonly List<TabButton> tabs = new List<TabButton>();
        readonly List<Panel> pages = new List<Panel>();
        int current = -1;
        string statusText = "Start the game first";

        readonly Dictionary<string, ToggleRow> toggles = new Dictionary<string, ToggleRow>();
        readonly Dictionary<string, SliderRow> sliders = new Dictionary<string, SliderRow>();
        readonly Dictionary<string, ButtonRow> buttons = new Dictionary<string, ButtonRow>();
        readonly Dictionary<string, SetRow> wallets = new Dictionary<string, SetRow>();
        readonly Dictionary<string, InfoRow> infos = new Dictionary<string, InfoRow>();
        SetRow maxHealth;
        readonly bool[] keyDown = new bool[256];
        double appliedSpeed = 1.0;
        string settingsPath;

        readonly bool shotMode; readonly Bitmap logo;
        public MainForm() : this(false) { }
        public MainForm(bool shots)
        {
            shotMode = shots;
            Text = "Cotton Trainer — God of War Ragnarök";
            FormBorderStyle = FormBorderStyle.None;
            try
            {
                using (Stream ico = typeof(MainForm).Assembly.GetManifestResourceStream("CottonTrainer.ico"))
                {
                    Icon = new Icon(ico); ico.Position = 0;
                    using (Icon small = new Icon(ico, 48, 48)) logo = small.ToBitmap();
                }
            }
            catch { }
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(W, H);
            BackColor = Theme.Bg; ForeColor = Theme.Text; Font = Theme.Body;
            DoubleBuffered = true;
            KeyPreview = true;
            settingsPath = Path.Combine(Data.Dir, "settings.json");

            Panel side = new Panel { Location = new Point(0, TitleH), Size = new Size(SideW, H - TitleH), BackColor = Theme.Inline };
            Controls.Add(side);
            host.Location = new Point(SideW, TitleH); host.Size = new Size(W - SideW, H - TitleH); host.BackColor = Theme.Bg;
            Controls.Add(host);

            BuildPages();
            for (int i = 0; i < pages.Count; i++)
            {
                TabButton t = tabs[i];
                t.Location = new Point(0, 12 + i * 44); t.Width = SideW;
                int idx = i; t.Clicked += () => ShowPage(idx);
                side.Controls.Add(t);
            }

            LoadSettings();
            ShowPage(0);

            if (shotMode) return;
            attachTimer.Tick += (s, e) => AttachTick(); attachTimer.Start();
            keyTimer.Tick += (s, e) => KeyTick(); keyTimer.Start();
            statTimer.Tick += (s, e) => StatTick(); statTimer.Start();
        }

        public void SaveShots(string dir)
        {
            Directory.CreateDirectory(dir);
            for (int i = 0; i < pages.Count; i++)
            {
                for (int j = 0; j < pages.Count; j++) { tabs[j].Select(j == i); pages[j].Visible = j == i; pages[j].Top = 0; }
                current = i;
                Application.DoEvents(); System.Threading.Thread.Sleep(400); Application.DoEvents();
                using (Bitmap bmp = new Bitmap(Width, Height)) { DrawToBitmap(bmp, new Rectangle(0, 0, Width, Height)); bmp.Save(Path.Combine(dir, "page" + i + ".png")); }
            }
        }

        Panel NewPage(string name, string glyph)
        {
            Panel p = new Panel { Size = host.Size, BackColor = Theme.Bg, Visible = false };
            host.Controls.Add(p); pages.Add(p);
            tabs.Add(new TabButton(name, glyph));
            return p;
        }

        const int ColW = 330, Gap = 14;
        int[] colY = new int[2];
        Section Sec(Panel page, int col, string title, string glyph)
        {
            if (page.Tag == null) { page.Tag = true; colY[0] = colY[1] = Gap; }
            Section s = new Section(title, glyph, ColW);
            s.Location = new Point(Gap + col * (ColW + Gap), colY[col]);
            page.Controls.Add(s);
            return s;
        }
        void EndSec(Section s, int col) { colY[col] = s.Bottom + Gap; }

        ToggleRow Tog(Section s, string id, string label, Keys key, Action<bool> apply, bool hasKey = true)
        {
            ToggleRow t = s.Add(new ToggleRow(label, key, hasKey));
            t.Changed += on => { if (cheats != null) apply(on); SaveSettings(); };
            t.Tag = apply;
            toggles[id] = t;
            return t;
        }
        SliderRow Sld(Section s, string id, string label, double min, double max, double step, double value, string fmt, Action<double> apply)
        {
            SliderRow r = s.Add(new SliderRow(label, min, max, step, value, fmt));
            r.Changed += v => { if (cheats != null) apply(v); SaveSettings(); };
            r.Tag = apply;
            sliders[id] = r;
            return r;
        }
        ButtonRow Btn(Section s, string id, string label, Keys key, bool hasKey, Action click)
        {
            ButtonRow b = s.Add(new ButtonRow(label, key, hasKey));
            b.Clicked += click;
            buttons[id] = b;
            return b;
        }
        SetRow Wal(Section s, string label, string walletName)
        {
            SetRow r = s.Add(new SetRow(label));
            r.SetPressed += v =>
            {
                if (!Ready()) return;
                v = Math.Min(v, int.MaxValue);
                Flash(cheats.SetWallet(walletName, (int)v) ? label + " set to " + v.ToString("N0") : label + " isn't available right now");
            };
            wallets[walletName] = r;
            return r;
        }
        InfoRow Inf(Section s, string id, string label) { InfoRow r = s.Add(new InfoRow(label)); infos[id] = r; return r; }

        void BuildPages()
        {
            Panel p = NewPage("Combat", Theme.Shield);
            Section s = Sec(p, 0, "Survival", Theme.Heart);
            Tog(s, "god", "God mode", Keys.None, on => ApplyTaken());
            Tog(s, "hits", "Ignore hits (no stagger)", Keys.None, on => cheats.SetFlag(Cheats.OFF_IGNORE_HITS, on));
            Tog(s, "health", "Infinite health", Keys.None, on => cheats.SetStat("health", on));
            Sld(s, "def", "Defense multiplier", 1, 100, 1, 1, "0'×'", v => ApplyTaken());
            maxHealth = s.Add(new SetRow("Max health (no gear)"));
            maxHealth.SetPressed += v => { if (Ready()) Flash(cheats.SetMaxHealthBase(v) ? "Max health without gear set to " + v : "Load a save first"); };
            Btn(s, "refill", "Refill health, rage & energy", Keys.None, true, Refill);
            EndSec(s, 0);
            s = Sec(p, 1, "Offense", Theme.Swords);
            Tog(s, "ohk", "One-hit kills", Keys.None, on => ApplyDamage());
            Sld(s, "dmg", "Damage multiplier", 1, 100, 1, 1, "0'×'", v => ApplyDamage());
            Tog(s, "ohs", "One-hit stun", Keys.None, on => cheats.SetFlag(Cheats.OFF_ONE_HIT_STUN, on));
            Sld(s, "stun", "Stun multiplier", 1, 100, 1, 1, "0'×'", v => cheats.SetStunMult((float)v));
            Tog(s, "dmgnum", "Show damage on screen", Keys.None, on => ApplyDamageCounter());
            EndSec(s, 1);
            s = Sec(p, 1, "Defense", Theme.Shield);
            Tog(s, "autoblock", "Auto parry", Keys.None, on => ApplyParry());
            Tog(s, "autododge", "Auto dodge", Keys.None, on => ApplyParry());
            Tog(s, "fevade", "Dodge works on every attack", Keys.None, on => cheats.SetForceEvade(on));
            Inf(s, "ap", "Status");
            s.Add(new NoteRow("", "Auto parry blocks each attack at the right moment and turns the block into a parry. Auto dodge rolls out of the way.", ColW - 16));
            EndSec(s, 1);

            p = NewPage("Player", Theme.Person);
            s = Sec(p, 0, "Rage & energy", Theme.Flash);
            Tog(s, "rage", "Infinite Spartan Rage", Keys.None, on => cheats.SetStat("rage", on));
            Tog(s, "energy", "Infinite weapon energy", Keys.None, on => cheats.SetStat("energy", on));
            Tog(s, "cd", "Instant skill cooldowns", Keys.None, on => cheats.SetFlag(Cheats.OFF_CD_PLAYER, on));
            EndSec(s, 0);
            s = Sec(p, 0, "Playing as Atreus", Theme.Person);
            Tog(s, "bow", "Infinite bow energy", Keys.None, on => cheats.SetStat("bow", on));
            Tog(s, "bowcharge", "Instant bow charge", Keys.None, on => cheats.SetStat("bowcharge", on));
            EndSec(s, 0);
            s = Sec(p, 0, "Companion", Theme.People);
            Tog(s, "carrows", "Infinite arrows & energy", Keys.None, on => cheats.SetStat("companion", on));
            Tog(s, "ccd", "Instant cooldowns", Keys.None, on => cheats.SetFlag(Cheats.OFF_CD_COMPANION, on));
            EndSec(s, 0);
            s = Sec(p, 0, "Blades of Chaos", Theme.Refresh);
            Tog(s, "bladespin", "Instant max blade spin", Keys.None, on => ApplySpin());
            s.Add(new NoteRow("", "Hold R with blades equipped.", ColW - 16));
            EndSec(s, 0);
            s = Sec(p, 1, "Draupnir Spear", Theme.Send);
            Tog(s, "spearfast", "Faster spear throws", Keys.None, on => ApplySpear());
            Sld(s, "spearspeed", "Throw speed", 1.25, 4, 0.25, 2, "0.00'×'", v => ApplySpear());
            Tog(s, "spearmore", "10 spears out at once", Keys.None, on => ApplySpear());
            Tog(s, "minigun", "Minigun (hold aim + throw)", Keys.None, on => ApplySpear());
            Sld(s, "minispears", "Minigun: spears out at once", 4, 10, 1, 7, "0", v => ApplySpear()).Whole = true;
            Inf(s, "spear", "Status");
            EndSec(s, 1);
            s = Sec(p, 1, "Live stats", Theme.Pulse);
            Inf(s, "hp", "Health");
            Inf(s, "rage", "Spartan Rage");
            Inf(s, "target", "Last enemy's health");
            EndSec(s, 1);

            p = NewPage("World", Theme.Globe);
            s = Sec(p, 0, "Time", Theme.Stopwatch);
            Sld(s, "speed", "Game speed", 0.1, 5, 0.1, 1, "0.0'×'", v => ApplySpeed());
            Tog(s, "slowhold", "Slow-mo while held", Keys.None, on => ApplySpeed());
            Sld(s, "slowf", "Slow-mo speed", 0.1, 0.9, 0.05, 0.3, "0.00'×'", v => ApplySpeed());
            Tog(s, "fasthold", "Fast-forward while held", Keys.None, on => ApplySpeed());
            Sld(s, "fastf", "Fast-forward speed", 1.5, 5, 0.5, 3, "0.0'×'", v => ApplySpeed());
            EndSec(s, 0);
            s = Sec(p, 1, "Camera", Theme.Camera);
            Sld(s, "fov", "Wider view (FOV)", 0, 60, 1, 0, "+0'°'", v => cheats.SetFovAdd((float)v));
            Inf(s, "fovnow", "Current view");
            EndSec(s, 1);
            s = shiftCard = Sec(p, 1, "Realm Shift", Theme.Swap);
            Tog(s, "realmshift", "Slow down enemies", Keys.None, on => ApplyShift());
            Inf(s, "shift", "Status");
            s.Add(new NoteRow("", "Enemies slow down while you move at full speed. Stays on until you turn it off.", ColW - 16));
            EndSec(s, 1);
            shiftCard.Visible = false;

            p = NewPage("Resources", Theme.Bank);
            resourcesPage = pages.Count - 1;
            s = Sec(p, 0, "Currency & XP", Theme.Coins);
            Wal(s, "Hacksilver", "Hacksilver");
            Wal(s, "Kratos XP", "EconomyXP");
            Wal(s, "Atreus XP", "AtreusXP");
            Wal(s, "Freya XP", "FreyaXP");
            EndSec(s, 0);
            s = Sec(p, 0, "Crafting", Theme.Tools);
            Tog(s, "craft", "Craft & upgrade without the materials", Keys.None, on => cheats.SetCrafting(on), false);
            EndSec(s, 0);
            s = Sec(p, 1, "Gain multipliers", Theme.Up);
            Sld(s, "hackx", "Hacksilver gain", 1, 100, 1, 1, "0'×'", v => cheats.SetHackMult((int)v)).Whole = true;
            Sld(s, "xpx", "XP gain", 1, 100, 1, 1, "0'×'", v => cheats.SetXpMult((int)v)).Whole = true;
            EndSec(s, 1);
            s = Sec(p, 1, "Valhalla", Theme.Star);
            Wal(s, "Fleeting Echoes", "DLC_PerRunCurrency");
            Wal(s, "Mastery Seals", "DLC_PremiumPersistentCurrency");
            EndSec(s, 1);

            p = NewPage("Collection", Theme.CheckList);
            collectionView = new CollectionView { Location = new Point(Gap, Gap), Size = new Size(host.Width - 2 * Gap, host.Height - 2 * Gap) };
            p.Controls.Add(collectionView);
            collectionView.Picked += g => { if (collection == null) return; collection.Goal = g; ApplyEsp(); Flash(g == null ? "Marker removed" : "Marked: " + g.Name + " · " + g.Area.Name); };
            collectionPage = pages.Count - 1;

            p = NewPage("Guide", Theme.MapPin);
            int nw = ColW - 16;
            s = Sec(p, 0, "Odin's Ravens — 48 total", Theme.MapPin);
            s.Add(new NoteRow("Svartalfheim — 13", "Aurvangar Wetlands, Nidavellir, The Watchtower, Althjof's Rig, Radsvinn's Rig, The Forge (2), Jarnsmida Pitmines, The Applecore, Lyngbakr Island, Alberich Island (2), Alberich Hollow.", nw));
            s.Add(new NoteRow("Alfheim — 10", "The Strond, Temple of Light (2), The Canyons, The Barrens (2), The Forbidden Sands (4). One Forbidden Sands raven needs the Elven Sanctum favor.", nw));
            s.Add(new NoteRow("Midgard — 6", "The Oarsmen, Lake of Nine (2), The Derelict Outpost (2), Well of Urd (story progress needed).", nw));
            s.Add(new NoteRow("Vanaheim — 15", "Southern Wilds, Freyr's Camp, Eastern Barri Woods, The Abandoned Village, The Plains (5), plus the Jungle and the far south. Most need the Freya's Missing Peace favor.", nw));
            s.Add(new NoteRow("Helheim — 2  ·  Muspelheim — 2", "Nothing in Niflheim, Asgard, Jotunheim or Ironwood.", nw));
            EndSec(s, 0);
            s = Sec(p, 1, "Raven tips", Theme.Bulb);
            s.Add(new NoteRow("", "Ravens glow green and caw, so listen for them when you enter an area. One axe throw destroys them.", nw));
            s.Add(new NoteRow("Rewards", "Each milestone (6, 12, 18, 28, 38, 48 destroyed) opens a Legendary chest in Niflheim. After all 48 you fight the Raven Keeper.", nw));
            s.Add(new NoteRow("Missable?", "No — every raven can still be found after the story.", nw));
            EndSec(s, 1);
            s = Sec(p, 1, "Full maps & rare items", Theme.Link);
            Btn(s, "g.ravens", "Raven guide with pictures", Keys.None, false, () => OpenUrl("https://www.shacknews.com/article/133065/odin-ravens-god-of-war-ragnarok"));
            Btn(s, "g.map", "Interactive map (all collectibles)", Keys.None, false, () => OpenUrl("https://mapgenie.io/god-of-war-ragnarok"));
            Btn(s, "g.artifacts", "Artifact locations", Keys.None, false, () => OpenSearch("God of War Ragnarok all artifacts locations"));
            Btn(s, "g.legendary", "Legendary chest locations", Keys.None, false, () => OpenSearch("God of War Ragnarok all legendary chests locations"));
            Btn(s, "g.nornir", "Nornir chests (health & rage)", Keys.None, false, () => OpenSearch("God of War Ragnarok all Nornir chests locations"));
            Btn(s, "g.lore", "Lore markers & Yggdrasil rifts", Keys.None, false, () => OpenSearch("God of War Ragnarok all lore and Yggdrasil rift locations"));
            EndSec(s, 1);

            p = NewPage("ESP", Theme.Eye);
            s = Sec(p, 0, "Show on screen", Theme.Filter);
            Tog(s, "esp", "Show items through walls", Keys.None, on => ApplyEsp());
            foreach (string[] c in new[] { new[] { "esp.raven", "Odin's Ravens" }, new[] { "esp.chest", "Chests" }, new[] { "esp.nornir", "Nornir chests & rune pillars" }, new[] { "esp.artifact", "Artifacts" },
                                           new[] { "esp.secret", "Secrets (Hel's Tears, lore)" }, new[] { "esp.break", "Vases & breakables" }, new[] { "esp.loot", "Loot (pouches, corpses, keys)" } })
                Tog(s, c[0], c[1], Keys.None, on => ApplyEsp(), false).Set(c[0] != "esp.break" && c[0] != "esp.loot", false);
            EndSec(s, 0);
            s = Sec(p, 1, "Options", Theme.Sliders);
            Sld(s, "esp.range", "Max distance", 20, 400, 10, 150, "0' m'", v => ApplyEsp());
            Tog(s, "esp.hideopened", "Hide opened chests & collected items", Keys.None, on => ApplyEsp(), false).Set(true, false);
            Btn(s, "esp.rescan", "Search again", Keys.None, false, () => { if (!Ready()) return; if (!On("esp")) { Flash("Turn it on first"); return; } esp.RescanNow = true; Flash("Searching…"); });
            Inf(s, "esp.state", "Status");
            s.Add(new NoteRow("", "Only shows things, never changes the game. Use windowed or borderless mode.", ColW - 16));
            EndSec(s, 1);

            p = NewPage("Settings", Theme.Settings);
            s = Sec(p, 0, "Menu", Theme.Menu);
            Btn(s, "menu", "Show / hide this menu", Keys.Insert, true, () => ToggleMenu());
            Tog(s, "topmost", "Keep menu on top of the game", Keys.None, on => { }, false).Changed += on => { TopMost = on; SaveSettings(); };
            Tog(s, "remember", "Remember what was on", Keys.None, on => { }, false).Set(true, false);
            s.Add(new NoteRow("", "To use a key for something, click its Set key box, then press the key. Esc clears it.", ColW - 16));
            EndSec(s, 0);
            s = Sec(p, 1, "Presets", Theme.Save);
            Btn(s, "preset", "Godlike", Keys.None, true, Godlike);
            for (int i = 1; i <= 3; i++)
            {
                int slot = i;
                PresetRow pr = s.Add(new PresetRow("Preset " + slot));
                pr.SavePressed += () => SavePreset(slot);
                pr.LoadPressed += () => LoadPreset(slot);
                presetRows[slot] = pr;
            }
            Btn(s, "panic", "Turn everything off", Keys.None, true, AllOff);
            s.Add(new NoteRow("", "Save keeps all switches and sliders, not keys.", ColW - 16));
            EndSec(s, 1);
        }
        Section shiftCard; int resourcesPage = -1;
        bool Ready() { if (cheats != null && cheats.Player != 0) return true; Flash(cheats == null ? "Start the game first" : "Load a save first"); return false; }

        void OpenUrl(string url)
        {
            try { System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo(url) { UseShellExecute = true }); }
            catch { Flash("Could not open the browser"); }
        }
        void OpenSearch(string q) { OpenUrl("https://www.google.com/search?q=" + Uri.EscapeDataString(q)); }

        void ShowPage(int idx)
        {
            if (idx == current) return;
            int dir = idx > current ? 1 : -1;
            for (int i = 0; i < pages.Count; i++) { tabs[i].Select(i == idx); if (i != idx) pages[i].Visible = false; }
            Panel pg = pages[idx];
            pg.Top = 36 * dir; pg.Visible = true;
            Anim.To(pg, pg.Top, 0, 0.3f, v => pg.Top = (int)Math.Round(v));
            current = idx;
        }

        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            int round = 2; DwmSetWindowAttribute(Handle, 33, ref round, 4);
        }

        Rectangle StatusRect { get { return new Rectangle(340, 10, MinRect.X - 14 - 340, 30); } }
        Rectangle CloseRect { get { return new Rectangle(W - 46, 10, 32, 30); } }
        Rectangle MinRect { get { return new Rectangle(W - 82, 10, 32, 30); } }

        protected override void OnPaint(PaintEventArgs e)
        {
            Graphics g = e.Graphics; Theme.Prep(g);
            using (SolidBrush b = new SolidBrush(Theme.Inline)) g.FillRectangle(b, 0, 0, W, TitleH);
            using (Pen pen = new Pen(Theme.Border)) { g.DrawLine(pen, 0, TitleH - 1, W, TitleH - 1); g.DrawLine(pen, SideW - 1, TitleH, SideW - 1, H); }
            TextFormatFlags plain = TextFormatFlags.NoPadding | TextFormatFlags.NoPrefix;
            if (logo != null) { g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic; g.DrawImage(logo, new Rectangle(16, 13, 24, 24)); }
            TextRenderer.DrawText(g, "Cotton Trainer", Theme.Title, new Point(48, 14), Theme.Text, plain);
            int sub = 48 + TextRenderer.MeasureText(g, "Cotton Trainer", Theme.Title, Size.Empty, plain).Width + 12;
            TextRenderer.DrawText(g, "God of War Ragnarök", Theme.Body, new Point(sub, 17), Theme.Dim, plain);
            TextRenderer.DrawText(g, statusShown ?? statusText, Theme.Small, StatusRect, Theme.Dim, plain | TextFormatFlags.Right | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            TextRenderer.DrawText(g, "", Theme.Icon(12), MinRect, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
            TextRenderer.DrawText(g, "", Theme.Icon(12), CloseRect, Theme.Dim, TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPrefix);
        }

        protected override void OnMouseDown(MouseEventArgs e)
        {
            if (e.Y < TitleH && !CloseRect.Contains(e.Location) && !MinRect.Contains(e.Location))
            { ReleaseCapture(); SendMessage(Handle, 0xA1, 2, 0); }
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (CloseRect.Contains(e.Location)) Close();
            else if (MinRect.Contains(e.Location)) WindowState = FormWindowState.Minimized;
        }

        string flash, statusShown; DateTime flashUntil;
        void Flash(string msg) { flash = msg; flashUntil = DateTime.Now.AddSeconds(4); SetStatus(statusText); }
        void SetStatus(string s)
        {
            statusText = s;
            string shown = DateTime.Now < flashUntil ? flash : s;
            if (shown != statusShown) { statusShown = shown; Invalidate(StatusRect); }
        }
        protected override void OnPaintBackground(PaintEventArgs e) { e.Graphics.Clear(Theme.Bg); }

        bool On(string id) { return toggles[id].On; }
        double Val(string id) { return sliders[id].Value; }
        void ApplyTaken() { if (cheats != null) cheats.SetTakenMult(On("god") ? 0f : (float)(1.0 / Val("def"))); }
        void ApplyDamage() { if (cheats != null) cheats.SetDamageMult(On("ohk") ? 9999f : (float)Val("dmg")); }

        void ApplySpeed()
        {
            if (cheats == null || cheats.Clock == null) return;
            double s = Val("speed");
            if (On("slowhold") && Held(toggles["slowhold"].Chip.Key)) s = Val("slowf");
            else if (On("fasthold") && Held(toggles["fasthold"].Chip.Key)) s = Val("fastf");
            if (Math.Abs(s - appliedSpeed) > 1e-6) { cheats.SetSpeed(s); appliedSpeed = s; }
        }

        void Refill()
        {
            if (!Ready()) return;
            int n = cheats.Refill();
            if (n < 0)
            {
                cheats.SetStat("health", true); cheats.SetStat("rage", true); cheats.SetStat("energy", true);
            }
            refillOld = n < 0;
            if (refillTimer == null)
            {
                refillTimer = new Timer { Interval = 6000 };
                refillTimer.Tick += (s, e) =>
                {
                    refillTimer.Stop();
                    if (cheats == null) return;
                    if (refillOld) { cheats.SetStat("health", On("health")); cheats.SetStat("rage", On("rage")); cheats.SetStat("energy", On("energy")); }
                    else cheats.EndRefill();
                };
            }
            refillTimer.Stop(); refillTimer.Start();
            Flash("Refilling for 6 seconds");
        }
        Timer refillTimer; bool refillOld;

        void Godlike()
        {
            foreach (string id in new[] { "god", "hits", "health", "ohk", "rage", "energy", "bow", "bowcharge", "cd", "carrows", "ccd" }) toggles[id].Set(true);
            Flash("Godlike is on");
        }

        void AllOff()
        {
            foreach (KeyValuePair<string, ToggleRow> kv in toggles) if (SetupToggle(kv.Key) && !kv.Key.StartsWith("esp.")) kv.Value.Set(false);
            sliders["dmg"].SetValue(1, true); sliders["def"].SetValue(1, true); sliders["stun"].SetValue(1, true);
            sliders["speed"].SetValue(1, true); sliders["fov"].SetValue(0, true); sliders["hackx"].SetValue(1, true); sliders["xpx"].SetValue(1, true);
            if (collection != null && collection.Goal != null) { collection.Goal = null; collectionView.SetPicked(null); ApplyEsp(); }
            Flash("Everything is off");
        }

        void ApplyEsp()
        {
            if (esp == null || overlay == null) return;
            lock (overlay.ShowKinds)
            {
                overlay.ShowKinds.Clear();
                if (!On("esp")) { }
                else {
                if (On("esp.raven")) overlay.ShowKinds.Add(EspKind.Raven);
                if (On("esp.chest")) overlay.ShowKinds.Add(EspKind.Chest);
                if (On("esp.nornir")) overlay.ShowKinds.Add(EspKind.Nornir);
                if (On("esp.secret")) overlay.ShowKinds.Add(EspKind.Secret);
                if (On("esp.artifact")) overlay.ShowKinds.Add(EspKind.Artifact);
                if (On("esp.break")) overlay.ShowKinds.Add(EspKind.Breakable);
                if (On("esp.loot")) overlay.ShowKinds.Add(EspKind.Loot);
                }
            }
            overlay.Range = (float)Val("esp.range");
            overlay.HideOpened = On("esp.hideopened");
            bool marker = collection != null && collection.Goal != null, run = On("esp") || marker;
            esp.Enabled = run;
            if (run) overlay.Start(); else overlay.StopAll();
        }

        CollectionView collectionView; int collectionPage = -1; CollectionReader collection;
        DamageCounter damage;
        void ApplyDamageCounter() { if (damage != null) damage.Counting = On("dmgnum"); }
        RealmShift shift;
        void ApplyShift() { if (shift != null) shift.Wanted = On("realmshift"); }
        void StopExtras()
        {
            RealmShift r = shift; shift = null; if (r != null) { try { r.Dispose(); } catch { } }
            DamageCounter d = damage; damage = null; if (d != null) { try { d.Shutdown(); } catch { } }
            collectionView.SetPicked(null);
            CollectionReader c = collection; collection = null; if (c != null) { try { c.Dispose(); } catch { } }
        }

        AutoDefense defense;
        void ApplyParry() { if (defense != null) { defense.Enabled = On("autoblock"); defense.DodgeEnabled = On("autododge"); } }
        void StopDefense(bool wait)
        {
            AutoDefense n = defense; defense = null;
            if (n == null) return;
            if (wait) { try { n.Dispose(); } catch { } }
            else System.Threading.Tasks.Task.Run(() => { try { n.Dispose(); } catch { } });
        }
        SpearTweaks spear;
        void ApplySpear()
        {
            if (spear == null) return;
            spear.Speed = (float)Val("spearspeed"); spear.FastThrow = On("spearfast"); spear.MoreSpears = On("spearmore"); spear.MiniSpears = (int)Val("minispears"); spear.Minigun = On("minigun");
        }
        BladeSpin spin; string spinShown = "off";
        void ApplySpin() { if (spin != null) spin.Wanted = On("bladespin"); }
        void ShowSpin()
        {
            string st = spin == null ? "off" : spin.State; if (st == spinShown) return;
            spinShown = st;
            if (On("bladespin") && st != "off") Flash("Blade spin: " + (st == "on" ? "ready" : st));
        }
        void StopSpear() { BladeSpin b = spin; spin = null; if (b != null) { try { b.Dispose(); } catch { } } SpearTweaks s = spear; spear = null; if (s != null) { try { s.Dispose(); } catch { } } }
        void StopEsp()
        {
            if (overlay != null) { try { overlay.Shutdown(); } catch { } overlay = null; }
            if (esp != null) { esp.Dispose(); esp = null; }
        }

        void ApplyAll()
        {
            foreach (KeyValuePair<string, ToggleRow> kv in toggles)
            {
                ToggleRow t = kv.Value;
                t.Unavailable = !Available(kv.Key);
                if (t.Unavailable && t.On) t.Set(false, false);
                ((Action<bool>)t.Tag)(t.On);
                t.Invalidate();
            }
            foreach (KeyValuePair<string, SliderRow> kv in sliders)
            {
                kv.Value.Unavailable = !Available(kv.Key);
                ((Action<double>)kv.Value.Tag)(kv.Value.Value);
                kv.Value.Invalidate();
            }
            appliedSpeed = cheats.Clock != null ? cheats.Clock.Speed : 1.0; ApplySpeed(); ApplyTaken(); ApplyDamage();
        }

        bool Available(string id)
        {
            if (cheats == null) return true;
            switch (id)
            {
                case "hits": return cheats.Has("hits1") || cheats.Has("hits2");
                case "ohs": case "stun": return cheats.Has("stun");
                case "cd": case "ccd": return cheats.Has("cooldown");
                case "fov": return cheats.Has("fov");
                case "hackx": case "xpx": return cheats.Has("gain");
                case "speed": case "slowhold": case "slowf": case "fasthold": case "fastf": return cheats.Clock != null;
                case "craft": return cheats.CraftSite != 0;
                case "realmshift": return shiftReady;
                case "minigun": case "minispears": return cheats.MinigunHook != null;
                case "fevade": return cheats.ForceEvadeHook != null;
            }
            return true;
        }

        void AttachTick()
        {
            try { AttachTickCore(); }
            catch (Exception ex) { SetStatus("Something went wrong: " + ex.Message); }
        }

        int blockedPid; string blockedWhy;

        void AttachTickCore()
        {
            if (mem != null && !mem.IsAlive) { StopSpear(); StopExtras(); StopEsp(); StopDefense(false); DropLink(); mem.Dispose(); mem = null; cheats = null; appliedSpeed = 1.0; }
            if (mem == null)
            {
                System.Diagnostics.Process[] games = System.Diagnostics.Process.GetProcessesByName("GoWR");
                if (games.Length == 0) { blockedPid = 0; SetStatus("Start the game first"); return; }
                if (games[0].Id == blockedPid) { SetStatus(blockedWhy); return; }
                double age = 999;
                try { age = (DateTime.Now - games[0].StartTime).TotalSeconds; } catch { }
                if (age < 45) { SetStatus("Game is starting…"); return; }

                bool denied;
                mem = GameMemory.Attach("GoWR", out denied);
                if (mem == null) { SetStatus(denied ? "Run Cotton Trainer as administrator" : "Game is starting…"); return; }
                if (!mem.KnownBuild) { Block("This game version isn't supported"); return; }

                link = useNative ? NativeLink.Open(mem.Proc.Id) : null;
                Cheats c = new Cheats(mem);
                if (link != null) c.NativeFrameTick = link.FrameTick;
                string err;
                try { err = c.Install(); } catch (Exception ex) { err = ex.Message; }
                if (err != null) { try { c.Uninstall(); } catch { } DropLink(); Block("Couldn't start: " + err); return; }
                cheats = c;
                if (link != null)
                {
                    link.SetEnabled(true);
                    mem.LinkRead = link.Read;
                    if (c.PlayerHook != null) mem.LinkWrite = link.Write;
                }
                defense = new AutoDefense(() => { Cheats cc = cheats; return cc != null ? cc.CodeRanges() : new List<KeyValuePair<long, byte[]>>(); }, null);
                spear = new SpearTweaks(mem, () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; });
                spear.ArmMinigun = on => { Cheats cc = cheats; if (cc != null) cc.SetMinigun(on); };
                spear.Start();
                spin = new BladeSpin(mem, () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; });
                spin.Start();
                damage = DamageCounter.Create(mem, c.Block + Cheats.OFF_DMG_RING, () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; }, Handle);
                shiftReady = RealmShift.ScriptInstalled(mem.GameDir); ShowShift();
                if (shiftReady)
                {
                    shift = new RealmShift(mem, () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; }, () => { NativeLink nl = link; return nl == null || nl.Live; });
                    shift.Start();
                }
                collection = new CollectionReader(mem, () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; });
                collection.Start();
                esp = new EspScanner(mem);
                esp.Player = () => { Cheats cc = cheats; return cc != null ? cc.Player : 0; };
                overlay = EspOverlay.Create(mem, esp, () => cheats != null ? cheats.Player : 0,
                                         () => cheats != null && cheats.Has("fov") ? cheats.FovNow : 0f, Handle);
                EspOverlay eo = overlay; EspScanner es = esp;
                collection.Scanner = () => es; collection.PointTo = t => eo.Target = t;
                ApplyAll();
                LoadGameValues();
            }
            SetStatus(cheats.Player != 0 ? "Connected" : "Connected · load a save");
        }
        void Block(string why) { blockedPid = mem.Proc.Id; blockedWhy = why; mem.Dispose(); mem = null; SetStatus(why); }

        bool shiftReady;
        void ShowShift() { shiftCard.Visible = shiftReady; }

        NativeLink link; bool useNative = true;
        void DropLink()
        {
            if (mem != null) { mem.LinkRead = null; mem.LinkWrite = null; }
            if (link != null) { try { link.Dispose(); } catch { } link = null; }
        }

        public void ShowError(Exception e) { Flash("Something went wrong: " + e.Message); }

        public void EmergencyStop()
        {
            try { StopSpear(); } catch { }
            try { StopDefense(mem != null && mem.IsAlive); } catch { }
            try { if (link != null) link.SetEnabled(false); } catch { }
            try { if (cheats != null && mem != null && mem.IsAlive) cheats.Uninstall(); } catch { }
            cheats = null;
        }

        void LoadGameValues()
        {
            foreach (KeyValuePair<string, SetRow> kv in wallets) { int v = cheats.GetWallet(kv.Key); if (v >= 0) kv.Value.SetValue(v); else kv.Value.Box.Text = ""; }
            float mh = cheats.GetMaxHealthBase(); if (mh >= 1) maxHealth.SetValue((long)Math.Round(mh));
        }

        static bool Held(Keys k) { return k != Keys.None && (GetAsyncKeyState((int)k) & 0x8000) != 0; }

        void KeyTick()
        {
            if (KeyChip.Active != null)
            {
                for (int vk = 3; vk < 256; vk++)
                {
                    bool down = (GetAsyncKeyState(vk) & 0x8000) != 0;
                    if (down && !keyDown[vk])
                    {
                        Keys k = (Keys)vk;
                        if (k == Keys.ShiftKey || k == Keys.ControlKey || k == Keys.Menu) { keyDown[vk] = true; continue; }
                        KeyChip.Active.Key = (k == Keys.Escape || k == Keys.Back) ? Keys.None : k;
                        KeyChip.Active.Listening = false; KeyChip.Active = null;
                        host.Invalidate(true); SaveSettings();
                        keyDown[vk] = true;
                        edgeState[k] = true;
                        return;
                    }
                    keyDown[vk] = down;
                }
                return;
            }
            for (int vk = 0; vk < 256; vk++) keyDown[vk] = false;
            bool typing = ContainsFocus && ActiveControl is TextBox;
            Dictionary<Keys, bool> pressed = new Dictionary<Keys, bool>();
            Func<Keys, bool> edge = k => { bool v; if (!pressed.TryGetValue(k, out v)) { v = Edge(k); pressed[k] = v; } return v; };
            foreach (KeyValuePair<string, ToggleRow> kv in toggles)
            {
                ToggleRow t = kv.Value;
                if (t.Chip == null || t.Chip.Key == Keys.None) continue;
                if (kv.Key == "slowhold" || kv.Key == "fasthold") continue;
                if (edge(t.Chip.Key) && !typing && !t.Unavailable) t.Set(!t.On);
            }
            foreach (ButtonRow b in buttons.Values)
                if (b.Chip != null && b.Chip.Key != Keys.None && edge(b.Chip.Key) && !typing) b.Fire();
            ApplySpeed();
        }

        readonly Dictionary<Keys, bool> edgeState = new Dictionary<Keys, bool>();
        bool Edge(Keys k)
        {
            bool down = Held(k), was;
            edgeState.TryGetValue(k, out was);
            edgeState[k] = down;
            return down && !was;
        }

        void ToggleMenu()
        {
            if (Visible && WindowState != FormWindowState.Minimized) Hide();
            else ShowMenu();
        }
        public void ShowMenu() { Show(); WindowState = FormWindowState.Normal; Activate(); }

        void StatTick()
        {
            SetStatus(statusText);
            if (cheats == null) return;
            long pl = cheats.Player;
            ShowSpin();
            infos["spear"].Show(spear == null ? "off" : spear.State);
            infos["shift"].Show(shift == null ? "off" : shift.State);
            if (collection != null) collection.Active = Visible && current == collectionPage;
            collectionView.Show(collection == null ? null : collection.Data, collection == null ? "Start the game first" : collection.State);
            string fin = collection == null ? null : collection.Finished;
            if (fin != null) { collection.Finished = null; collectionView.SetPicked(null); ApplyEsp(); Flash("Found everything: " + fin); }
            infos["esp.state"].Show(esp == null ? "—" : On("esp") ? esp.State : "off");
            ApplyParry();
            infos["ap"].Show(defense == null ? "—" : defense.Status);
            if (!Visible) return;
            float hp = cheats.HealthOf(pl); infos["hp"].Show(hp >= 0 ? hp.ToString("0") : "—");
            float rg = cheats.PlayerMeter(RageId); infos["rage"].Show(rg >= 0 ? rg.ToString("0") : "—");
            float th = cheats.HealthOf(cheats.LastTarget); infos["target"].Show(th >= 0 ? th.ToString("0") : "—");
            float fv = cheats.Has("fov") ? cheats.FovNow : 0; infos["fovnow"].Show(fv > 1 ? fv.ToString("0") + "°" : "—");
            if (current == resourcesPage) foreach (KeyValuePair<string, SetRow> kv in wallets) { int v = cheats.GetWallet(kv.Key); if (v >= 0) kv.Value.SetValue(v); }
        }

        static bool SetupToggle(string id) { return id != "topmost" && id != "remember"; }
        readonly Dictionary<int, PresetRow> presetRows = new Dictionary<int, PresetRow>();
        readonly Dictionary<string, string> presetData = new Dictionary<string, string>();

        void SavePreset(int slot)
        {
            string pre = "preset" + slot + ".";
            foreach (string k in new List<string>(presetData.Keys)) if (k.StartsWith(pre)) presetData.Remove(k);
            foreach (KeyValuePair<string, ToggleRow> kv in toggles) if (SetupToggle(kv.Key)) presetData[pre + "on." + kv.Key] = kv.Value.On ? "1" : "0";
            foreach (KeyValuePair<string, SliderRow> kv in sliders) presetData[pre + "val." + kv.Key] = kv.Value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
            presetRows[slot].HasData = true; presetRows[slot].Invalidate();
            SaveSettings();
            Flash("Saved preset " + slot);
        }

        void LoadPreset(int slot)
        {
            string pre = "preset" + slot + ".", v; double x;
            foreach (KeyValuePair<string, SliderRow> kv in sliders)
                if (presetData.TryGetValue(pre + "val." + kv.Key, out v) && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) kv.Value.SetExact(x, true);
            foreach (KeyValuePair<string, ToggleRow> kv in toggles)
                if (SetupToggle(kv.Key) && presetData.TryGetValue(pre + "on." + kv.Key, out v)) kv.Value.Set(v == "1");
            SaveSettings();
            Flash("Loaded preset " + slot);
        }

        void SaveSettings()
        {
            if (loading) return;
            try
            {
                Dictionary<string, string> d = new Dictionary<string, string>();
                foreach (KeyValuePair<string, ToggleRow> kv in toggles) if (kv.Value.Chip != null) d["key." + kv.Key] = ((int)kv.Value.Chip.Key).ToString();
                foreach (KeyValuePair<string, ButtonRow> kv in buttons) if (kv.Value.Chip != null) d["key." + kv.Key] = ((int)kv.Value.Chip.Key).ToString();
                foreach (KeyValuePair<string, SliderRow> kv in sliders) d["val." + kv.Key] = kv.Value.Value.ToString(System.Globalization.CultureInfo.InvariantCulture);
                d["keysver"] = "2";
                d["topmost"] = toggles["topmost"].On ? "1" : "0";
                d["remember"] = toggles["remember"].On ? "1" : "0";
                d["native"] = useNative ? "1" : "0";
                d["realmshift.seen"] = shiftReady ? "1" : "0";
                foreach (KeyValuePair<string, ToggleRow> kv in toggles) if (SetupToggle(kv.Key)) d["on." + kv.Key] = kv.Value.On ? "1" : "0";
                foreach (KeyValuePair<string, string> kv in presetData) d[kv.Key] = kv.Value;
                string tmp = settingsPath + ".tmp";
                File.WriteAllText(tmp, JsonSerializer.Serialize(d, new JsonSerializerOptions { WriteIndented = true }));
                File.Move(tmp, settingsPath, true);
                saveFailed = false;
            }
            catch { if (!saveFailed) { saveFailed = true; Flash("Couldn't save your settings"); } }
        }

        bool loading, saveFailed;
        void LoadSettings()
        {
            if (!File.Exists(settingsPath)) return;
            loading = true;
            try
            {
                Dictionary<string, string> d = JsonSerializer.Deserialize<Dictionary<string, string>>(File.ReadAllText(settingsPath));
                string v; int k; double x;
                if (!d.ContainsKey("keysver"))
                    foreach (string key in new List<string>(d.Keys)) if (key.StartsWith("key.") && key != "key.menu") d.Remove(key);
                foreach (KeyValuePair<string, ToggleRow> kv in toggles)
                    if (kv.Value.Chip != null && d.TryGetValue("key." + kv.Key, out v) && int.TryParse(v, out k)) kv.Value.Chip.Key = (Keys)k;
                foreach (KeyValuePair<string, ButtonRow> kv in buttons)
                    if (kv.Value.Chip != null && d.TryGetValue("key." + kv.Key, out v) && int.TryParse(v, out k)) kv.Value.Chip.Key = (Keys)k;
                foreach (KeyValuePair<string, SliderRow> kv in sliders)
                    if (d.TryGetValue("val." + kv.Key, out v) && double.TryParse(v, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out x)) kv.Value.SetExact(x, false);
                if (d.TryGetValue("topmost", out v) && v == "1") { toggles["topmost"].Set(true, false); TopMost = true; }
                bool remember = !d.TryGetValue("remember", out v) || v == "1";
                toggles["remember"].Set(remember, false);
                if (d.TryGetValue("native", out v)) useNative = v == "1";
                if (d.TryGetValue("realmshift.seen", out v) && v == "1") { shiftReady = true; ShowShift(); }
                if (remember)
                    foreach (KeyValuePair<string, ToggleRow> kv in toggles)
                        if (SetupToggle(kv.Key) && d.TryGetValue("on." + kv.Key, out v)) kv.Value.Set(v == "1", false);
                foreach (KeyValuePair<string, string> kv in d) if (kv.Key.StartsWith("preset")) presetData[kv.Key] = kv.Value;
                foreach (KeyValuePair<int, PresetRow> kv in presetRows)
                    foreach (string key in presetData.Keys) if (key.StartsWith("preset" + kv.Key + ".")) { kv.Value.HasData = true; break; }
            }
            catch { }
            loading = false;
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            SaveSettings();
            StopSpear();
            StopExtras();
            StopEsp();
            StopDefense(mem != null && mem.IsAlive);
            if (link != null) { try { link.SetEnabled(false); } catch { } }
            if (cheats != null && mem != null && mem.IsAlive) { try { cheats.Uninstall(); } catch { } }
            DropLink();
            base.OnFormClosing(e);
        }
    }
}
