using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace CottonTrainer
{
    public class Place
    {
        public float X, Y, Z; public bool Rough; public string DoneQuest;
        public bool Found, Reached, Passed;
        public double To(float x, float y, float z) { return Math.Sqrt((X - x) * (X - x) + (Y - y) * (Y - y) + (Z - z) * (Z - z)); }
    }

    public class Waypoint
    {
        const long LEVEL = 0x5B92430, MAP = CollectionReader.MAP;
        readonly GameMemory M; readonly Func<long> player;
        public Func<EspScanner> Scanner = () => null;
        Dictionary<string, List<Place>> places;
        GoalInfo goal; int lastHave; Place aim; long realmNow;

        public Waypoint(GameMemory m, Func<long> player) { M = m; this.player = player; }

        public static Dictionary<string, List<Place>> Load()
        {
            var d = new Dictionary<string, List<Place>>(StringComparer.OrdinalIgnoreCase);
            using (Stream s = typeof(Waypoint).Assembly.GetManifestResourceStream("CollectionPlaces.txt"))
                if (s != null)
                    using (var r = new StreamReader(s, Encoding.Latin1))
                        for (string l; (l = r.ReadLine()) != null;)
                        {
                            string[] f = l.Split('\t'); if (f.Length < 6) continue;
                            List<Place> list; if (!d.TryGetValue(f[0], out list)) d[f[0]] = list = new List<Place>();
                            list.Add(new Place { X = N(f[1]), Y = N(f[2]), Z = N(f[3]), Rough = f[4] == "~", DoneQuest = f[5] });
                        }
            return d;
        }
        static float N(string s) { return float.Parse(s, CultureInfo.InvariantCulture); }

        List<Place> Of(GoalInfo g)
        {
            if (places == null) places = Load();
            var r = new List<Place>();
            foreach (string q in g.Quests) { List<Place> l; if (places.TryGetValue(q, out l)) r.AddRange(l); }
            return r;
        }

        public EspTarget Update(GoalInfo g, Func<string, int> questState)
        {
            float x, y, z; if (!EspScanner.WorldPos(M, player(), out x, out y, out z)) return null;
            return Update(g, questState, x, y, z, RealmOf());
        }

        public EspTarget Update(GoalInfo g, Func<string, int> questState, float x, float y, float z, long realm)
        {
            string what = g.Name + " · " + g.Area.Name;
            bool here = realm == 0 || realm == g.Area.Realm;
            List<Place> all = Of(g);
            if (!g.Same(goal)) { aim = null; lastHave = g.Have; foreach (Place q in all) q.Reached = q.Passed = false; }
            goal = g;
            if (!here) { lastHave = g.Have; return Say(what + " is in " + g.Area.RealmName + " — travel there first"); }

            if (g.Have > lastHave && aim != null && aim.To(x, y, z) < 60) aim.Found = true;
            lastHave = g.Have;
            foreach (Place q in all)
            {
                if (q.DoneQuest.Length > 0) q.Found = questState(q.DoneQuest) >= 2;
                else if (!q.Found && q.To(x, y, z) < 120 && Collected(q)) q.Found = true;
                double d = q.To(x, y, z);
                if (d < 5) q.Reached = true; else if (q.Reached && d > 25) q.Passed = true;
            }
            int left = g.Need - g.Have;
            List<Place> open = all.FindAll(q => !q.Found);
            if (open.Count < left && all.Count >= g.Need) open = all;
            if (open.Count == 0) return Area(g, what, x, y, z);
            List<Place> todo = open.FindAll(q => !q.Passed);
            if (todo.Count == 0) { foreach (Place q in open) q.Reached = q.Passed = false; todo = open; }

            Place best = null; foreach (Place q in todo) if (best == null || q.To(x, y, z) < best.To(x, y, z)) best = q;
            if (aim == null || !todo.Contains(aim) || best.To(x, y, z) < aim.To(x, y, z) * 0.75) aim = best;
            string note = aim.Rough ? " (around here)" : open.Count > left ? " (1 of " + open.Count + " possible spots)" : "";
            return new EspTarget { X = aim.X, Y = aim.Y, Z = aim.Z, HasPos = true, Text = what + note };
        }

        EspTarget Area(GoalInfo g, string what, float x, float y, float z)
        {
            aim = null; Place best = null;
            foreach (GoalInfo o in g.Area.Goals) foreach (Place q in Of(o)) if (best == null || q.To(x, y, z) < best.To(x, y, z)) best = q;
            if (best == null || best.To(x, y, z) < 60) return Say(what + ": exact spot not known, look around this area");
            return new EspTarget { X = best.X, Y = best.Y, Z = best.Z, HasPos = true, Text = what + " (only the area is known)" };
        }
        static EspTarget Say(string s) { return new EspTarget { Text = s }; }

        bool Collected(Place q)
        {
            EspScanner s = Scanner(); if (s == null) return false;
            foreach (EspItem it in s.Items)
            {
                if (it.Kind == EspKind.Breakable || it.Kind == EspKind.Loot || it.Label == "Chest" || it.Label == "Rare chest" || it.Label == "Coffin chest") continue;
                if (it.Kind == EspKind.Nornir && it.Label != "Nornir chest") continue;
                if (it.Valid && Math.Abs(it.X - q.X) > 10) continue;
                if (s.ReadPos(it) && q.To(it.X, it.Y, it.Z) < 2 && s.ReadOpened(it)) return true;
            }
            return false;
        }

        public long RealmOf()
        {
            long m = M.Base + MAP, g = Q(M.Base + LEVEL); g = g == 0 ? 0 : Q(g + 8); long l = g == 0 ? 0 : Q(g + 0x79F8);
            byte[] b = l == 0 ? null : M.Read(l + 0xCB8, 64); if (b == null) return realmNow;
            int e = Array.IndexOf(b, (byte)0); if (e < 4) return realmNow;
            long want = CollectionReader.NameHash(Encoding.Latin1.GetString(b, 0, e)), region = 0;
            long t = Q(m + 0x3F0); byte[] n = t == 0 ? null : M.Read(t + 8, 4); int size = n == null ? 0 : BitConverter.ToInt32(n, 0) + 1;
            if (size <= 1 || size > 65536) return realmNow;
            byte[] map = R(Q(t + 0x18), size * 16); if (map == null) return realmNow;
            for (int i = 0; i < map.Length; i += 16) if (BitConverter.ToInt64(map, i) == want) { region = BitConverter.ToInt64(map, i + 8); break; }
            if (region == 0) return realmNow;
            n = M.Read(m + 0x3E4, 4); int regions = n == null ? 0 : BitConverter.ToInt32(n, 0); if (regions <= 0 || regions > 2048) return realmNow;
            byte[] h = R(Q(m + 0x40), regions * 8), o = R(Q(m + 0x48), regions * 8); if (h == null || o == null) return realmNow;
            for (int i = 0; i < regions; i++) if (BitConverter.ToInt64(h, i * 8) == region) { realmNow = BitConverter.ToInt64(o, i * 8); break; }
            return realmNow;
        }
        byte[] R(long a, int n) { byte[] b = new byte[n]; return a > 0x10000 && M.ReadDirect(a, b, n) ? b : null; }
        long Q(long a) { byte[] b = a > 0x10000 ? M.Read(a, 8) : null; return b == null ? 0 : BitConverter.ToInt64(b, 0); }
    }
}
