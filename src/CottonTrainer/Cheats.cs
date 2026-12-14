using System;
using System.Collections.Generic;
using System.Text;

namespace CottonTrainer
{
    public class StatInfo
    {
        public string Name; public long Hash; public int FlagOffset;
        public bool Companion;
        public bool MinusEps;
        public bool Double;
        public StatInfo(string name, string hexHash, int flagOffset, bool companion, bool minusEps)
        {
            Name = name; Hash = Convert.ToInt64(hexHash, 16); FlagOffset = flagOffset; Companion = companion; MinusEps = minusEps;
        }
    }

    public class Cheats
    {
        public const int OFF_PLAYER = 0x00;
        public const int OFF_DMG_MULT = 0x10, OFF_TAKEN_MULT = 0x14;
        public const int OFF_HITS_DEALT = 0x20, OFF_HITS_TAKEN = 0x24;
        public const int OFF_FOV_ADD = 0x30, OFF_FOV_NOW = 0x34;
        public const int OFF_CD_PLAYER = 0x40, OFF_CD_COMPANION = 0x44;
        public const int OFF_STUN_MULT = 0x48, OFF_ONE_HIT_STUN = 0x4C;
        public const int OFF_IGNORE_HITS = 0x50;
        public const int OFF_HACK_MULT = 0x54, OFF_XP_MULT = 0x58;
        public const int OFF_ZERO = 0x60, OFF_BIG = 0x64, OFF_EPS = 0x68;
        public const int OFF_LAST_TARGET = 0x70;
        public const int OFF_STAT_FLAGS = 0x100;
        public const int OFF_MINIGUN = 0x830;
        public const int OFF_DMG_RING = 0x840;
        public const int OFF_METER_LOG = 0x200;
        public const int OFF_HEALTH_METER = 0x2B68;

        public static readonly List<StatInfo> Stats = new List<StatInfo>
        {
            new StatInfo("health",   "9B19DBE095711F08", 0x00, false, false),
            new StatInfo("rage",     "010DBF22D67C1449", 0x04, false, false),
            new StatInfo("energy",   "6604853EF6351CB9", 0x08, false, false) { Double = true },
            new StatInfo("bow",      "96AD778733A149F8", 0x10, false, false),
            new StatInfo("bowcharge","00004DFF1171D26E", 0x14, false, true),
            new StatInfo("companion","E9E724EC96F7D8B4", 0x18, true,  true),
        };

        public GameMemory M;
        public long Block;
        public CodeHook PlayerHook, DamageHook, MeterHook;
        public readonly List<CodeHook> Optional = new List<CodeHook>();
        public readonly List<string> Missing = new List<string>();

        public Cheats(GameMemory m) { M = m; }

        static byte[] Bytes(string hex)
        {
            string[] p = hex.Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            byte[] r = new byte[p.Length];
            for (int i = 0; i < p.Length; i++) r[i] = Convert.ToByte(p[i], 16);
            return r;
        }

        long Find(string pattern, int siteOffset, byte[] original, string what, out string err)
        {
            err = null;
            List<long> hits = M.Scan(pattern);
            if (hits.Count == 1) return hits[0] + siteOffset;
            if (hits.Count == 0)
            {
                string[] p = pattern.Split(' ');
                for (int i = 0; i < original.Length; i++) p[siteOffset + i] = "??";
                List<long> loose = M.Scan(string.Join(" ", p));
                if (loose.Count == 1)
                {
                    long site = loose[0] + siteOffset;
                    byte[] now = M.Read(site, 1);
                    if (now != null && now[0] == 0xE9 && M.WriteCode(site, original)) return site;
                }
            }
            err = what + ": expected 1 match, found " + hits.Count;
            return 0;
        }

        CodeHook Hook(string name, string pattern, int siteOffset, string originalHex, Func<CodeHook, Asm> cave, out string err)
        {
            byte[] orig = Bytes(originalHex);
            long site = Find(pattern, siteOffset, orig, name, out err);
            if (err != null) return null;
            CodeHook h = new CodeHook(name, site, orig);
            err = h.Install(M, cave(h).Build());
            return err == null ? h : null;
        }

        void OptionalHook(string name, string pattern, int siteOffset, string originalHex, Func<CodeHook, Asm> cave)
        {
            string err;
            CodeHook h = null;
            try { h = Hook(name, pattern, siteOffset, originalHex, cave, out err); }
            catch (Exception) { h = null; }
            if (h != null) Optional.Add(h); else Missing.Add(name);
        }

        public List<KeyValuePair<long, byte[]>> CodeRanges()
        {
            var r = new List<KeyValuePair<long, byte[]>>();
            foreach (CodeHook h in new[] { PlayerHook, DamageHook, MeterHook }) if (h != null && h.Installed) r.Add(new KeyValuePair<long, byte[]>(h.Site, h.Original));
            foreach (CodeHook h in Optional) if (h.Installed) r.Add(new KeyValuePair<long, byte[]>(h.Site, h.Original));
            foreach (long s in CraftSites) r.Add(new KeyValuePair<long, byte[]>(s, new byte[] { 0x0F, 0x8D }));
            return r;
        }

        public bool Has(string hookName) { foreach (CodeHook h in Optional) if (h.Name == hookName) return true; return false; }

        long B(int off) { return Block + off; }

        public string Install()
        {
            string err;
            if (Block == 0)
            {
                Block = M.AllocNear(0x1000);
                if (Block == 0) return "could not allocate settings memory";
                M.WriteFloat(B(OFF_DMG_MULT), 1f);
                M.WriteFloat(B(OFF_TAKEN_MULT), 1f);
                M.WriteFloat(B(OFF_STUN_MULT), 1f);
                M.WriteInt32(B(OFF_HACK_MULT), 1);
                M.WriteInt32(B(OFF_XP_MULT), 1);
                M.WriteFloat(B(OFF_ZERO), 0f);
                M.WriteFloat(B(OFF_BIG), 999999f);
                M.WriteFloat(B(OFF_EPS), 0.05f);
            }

            PlayerHook = Hook("player", "48 8D 8F 68 2B 00 00 E8 ?? ?? ?? ?? F3 0F 10 97 90 2B 00 00 F3 0F 59 15", 12,
                "F3 0F 10 97 90 2B 00 00", h => PlayerCave(h), out err);
            if (PlayerHook == null) return err;

            DamageHook = Hook("damage", "F3 0F 59 C6 0F 28 F0 F3 41 0F 11 34 24 49 8B 8F C8 00 00 00", 7,
                "F3 41 0F 11 34 24", h => new Asm()
                    .PushRax()
                    .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                    .TestRaxRax().JeFar("done")
                    .CmpRaxR15(0xA0).JneFar("notAttacker")
                    .CmpRaxR15(0xC8).JeFar("done")
                    .MovRaxImm(B(OFF_HITS_DEALT)).Raw(0xFF, 0x00)
                    .Raw(0x51, 0x49, 0x8B, 0x8F, 0xC8, 0, 0, 0)
                    .MovRaxImm(B(OFF_LAST_TARGET)).Raw(0x48, 0x89, 0x08, 0x59)
                    .MovRaxImm(B(OFF_DMG_MULT)).MulssXmm6Rax()
                    .Raw(0x51, 0x52)
                    .Raw(0x49, 0x8B, 0x8F, 0xC8, 0, 0, 0)
                    .Raw(0x48, 0x85, 0xC9).Je("noRing")
                    .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax().TestRaxRax().Je("noRing")
                    .MovRaxDerefRax().Raw(0x48, 0x3B, 0x01).Jne("noRing")
                    .MovRdxImm(B(OFF_DMG_RING))
                    .Raw(0xB8, 0x01, 0, 0, 0, 0xF0, 0x0F, 0xC1, 0x02)
                    .Raw(0x83, 0xE0, 0x1F, 0xC1, 0xE0, 0x04)
                    .Raw(0x48, 0x89, 0x4C, 0x02, 0x10)
                    .Raw(0x8B, 0x89, 0x90, 0x2B, 0, 0)
                    .Raw(0x89, 0x4C, 0x02, 0x18)
                    .Raw(0xF3, 0x0F, 0x11, 0x74, 0x02, 0x1C)
                    .Raw(0xF0, 0xFF, 0x42, 0x04)
                    .Label("noRing").Raw(0x5A, 0x59)
                    .Jmp("done")
                    .Label("notAttacker")
                    .CmpRaxR15(0xC8).Jne("done")
                    .MovRaxImm(B(OFF_HITS_TAKEN)).Raw(0xFF, 0x00)
                    .MovRaxImm(B(OFF_TAKEN_MULT)).MulssXmm6Rax()
                    .Label("done")
                    .PopRax()
                    .Raw(h.Original), out err);
            if (DamageHook == null) return err;

            try { AmmoHooked = InstallAmmo(); } catch { AmmoHooked = false; }
            if (!AmmoHooked) Missing.Add("ammo");

            MeterHook = Hook("meter", "41 0F 28 F0 0F 28 CF F3 41 0F 5D F1 F3 0F 5F CE F3 41 0F 5D C8 0F 2E CF", 12,
                "F3 0F 5F CE F3 41 0F 5D C8", h =>
                {
                    Asm a = new Asm()
                        .PushRax()
                        .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                        .TestRaxRax().JeFar("done")
                        .CmpRaxRbx(0x10).JneFar("others")
                        .Raw(0x51)
                        .MovRaxImm(B(OFF_METER_LOG))
                        .Raw(0x8B, 0x08, 0x83, 0xE1, 0x3F, 0xFF, 0x00)
                        .Raw(0x48, 0x89, 0x5C, 0xC8, 0x08)
                        .Raw(0x59);
                    EmitStats(a, false);
                    a.JmpFar("done").Label("others");
                    EmitStats(a, true);
                    return a.Label("done").PopRax().Raw(h.Original);
                }, out err);
            if (MeterHook == null) return err;

            OptionalHook("fov", "C6 80 E1 02 00 00 00 F3 0F 11 89 A0 01 00 00 C3", 7, "F3 0F 11 89 A0 01 00 00", h => new Asm()
                .PushRax()
                .MovRaxImm(B(OFF_FOV_ADD)).AddssXmm1Rax()
                .MovssRaxDispXmm1(OFF_FOV_NOW - OFF_FOV_ADD)
                .PopRax()
                .Raw(h.Original));

            OptionalHook("cooldown", "F3 0F 10 4F 38 F3 0F 59 C7 F3 0F 5C C8 F3 0F 5F CE 0F 2F CE F3 0F 11 4F 38", 0, "F3 0F 10 4F 38", h => new Asm()
                .PushRax()
                .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                .TestRaxRax().Je("done")
                .Raw(0x48, 0x3B, 0x47, 0x18).Jne("companion")
                .MovRaxImm(B(OFF_CD_PLAYER)).CmpDwordRaxZero().Je("done").Jmp("cap")
                .Label("companion")
                .MovRaxImm(B(OFF_CD_COMPANION)).CmpDwordRaxZero().Je("done")
                .Label("cap")
                .Raw(0x81, 0x7F, 0x38, 0x00, 0x00, 0x80, 0x3F).Jle("done")
                .Raw(0xC7, 0x47, 0x38, 0x00, 0x00, 0x80, 0x3F)
                .Label("done")
                .PopRax()
                .Raw(h.Original));

            OptionalHook("stun", "F3 0F 10 7B 28 45 84 E4 75 13 0F 57 C0 0F 2E F0", 0, "F3 0F 10 7B 28", h => new Asm()
                .Raw(h.Original)
                .PushRax()
                .MovRaxImm(B(OFF_ZERO)).ComissXmm6Rax().Jbe("done")
                .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                .TestRaxRax().Je("done")
                .CmpRaxRbx(0x10).Je("done")
                .MovRaxImm(B(OFF_STUN_MULT)).MulssXmm6Rax()
                .MovRaxImm(B(OFF_ONE_HIT_STUN)).CmpDwordRaxZero().Je("done")
                .MovRaxImm(B(OFF_BIG)).MovssXmm6Rax()
                .Label("done")
                .PopRax());

            List<long> h1 = M.Scan("4C 8B E1 ?? ?? ?? ?? ?? 48 85 C0 74 0D F6 80 DD 08 00 00 01 0F 85");
            if (h1.Count == 1)
            {
                long jne = h1[0] + 0x14;
                long target = jne + 6 + M.ReadInt32(jne + 2);
                OptionalHook("hits1", "4C 8B E1 48 89 5C 24 60 48 85 C0 74 0D F6 80 DD 08 00 00 01 0F 85", 3, "48 89 5C 24 60", h => new Asm()
                    .Raw(h.Original)
                    .PushRax()
                    .MovRaxImm(B(OFF_IGNORE_HITS)).CmpDwordRaxZero().Je("back")
                    .Raw(0x48, 0x85, 0xD2).Je("back")
                    .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                    .TestRaxRax().Je("back")
                    .Raw(0x48, 0x3B, 0x42, 0x20).Jne("back")
                    .PopRax().JmpAbs(target)
                    .Label("back").PopRax());
            }
            else Missing.Add("hits1");

            List<long> h2 = M.Scan("48 8B 12 ?? ?? ?? ?? ?? ?? ?? E8 ?? ?? ?? ?? 84 C0 75 0F");
            if (h2.Count == 1)
            {
                long jne = h2[0] + 0x11;
                long target = jne + 2 + 0x0F;
                OptionalHook("hits2", "48 8B 12 48 8B 8E 10 65 00 00 E8 ?? ?? ?? ?? 84 C0 75 0F", 3, "48 8B 8E 10 65 00 00", h => new Asm()
                    .Raw(h.Original)
                    .PushRax()
                    .MovRaxImm(B(OFF_IGNORE_HITS)).CmpDwordRaxZero().Je("back")
                    .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax()
                    .TestRaxRax().Je("back")
                    .Raw(0x48, 0x39, 0xF0).Jne("back")
                    .PopRax().JmpAbs(target)
                    .Label("back").PopRax());
            }
            else Missing.Add("hits2");

            long wg = WalletGlobal();
            if (wg != 0)
            {
                OptionalHook("gain", "48 8B 57 38 44 88 44 24 28 44 8B 84 24 D0 00 00 00", 9, "44 8B 84 24 D0 00 00 00", h =>
                {
                    Asm a = new Asm()
                        .PushRax().Raw(0x52)
                        .MovRaxImm(wg).MovRaxDerefRax()
                        .Raw(0x48, 0x39, 0xF8).JneFar("done")
                        .Raw(0x83, 0xBC, 0x24, 0xE0, 0, 0, 0, 0x00).JleFar("done")
                        .Raw(0x48, 0x8B, 0x01).TestRaxRax().JeFar("done")
                        .Raw(0x48, 0x8B, 0x40, 0x28).TestRaxRax().JeFar("done")
                        .Raw(0x48, 0x8B, 0x00).TestRaxRax().JeFar("done")
                        .MovRdxImm(0x766C69736B636148L).Raw(0x48, 0x39, 0x50, 0x18).Jne("xp1")
                        .Raw(0x66, 0x81, 0x78, 0x20, 0x65, 0x72).Jne("xp1")
                        .Raw(0x80, 0x78, 0x22, 0x00).Jne("xp1")
                        .MovRaxImm(B(OFF_HACK_MULT)).JmpFar("apply")
                        .Label("xp1").MovRdxImm(0x58796D6F6E6F6345L).Raw(0x48, 0x39, 0x50, 0x18).Jne("xp2")
                        .Raw(0x66, 0x83, 0x78, 0x20, 0x50).Jne("xp2")
                        .MovRaxImm(B(OFF_XP_MULT)).Jmp("apply")
                        .Label("xp2").MovRdxImm(0x5058737565727441L).Raw(0x48, 0x39, 0x50, 0x18).Jne("xp3")
                        .Raw(0x80, 0x78, 0x20, 0x00).Jne("xp3")
                        .MovRaxImm(B(OFF_XP_MULT)).Jmp("apply")
                        .Label("xp3").MovRdxImm(0x0050586179657246L).Raw(0x48, 0x39, 0x50, 0x18).Jne("done")
                        .MovRaxImm(B(OFF_XP_MULT))
                        .Label("apply")
                        .Raw(0x8B, 0x10)
                        .Raw(0x0F, 0xAF, 0x94, 0x24, 0xE0, 0, 0, 0)
                        .Raw(0x89, 0x94, 0x24, 0xE0, 0, 0, 0)
                        .Label("done")
                        .Raw(0x5A).PopRax()
                        .Raw(h.Original);
                    return a;
                });
            }
            else Missing.Add("gain");

            Clock = new GameClock(M);
            if (Clock.Install() != null) { Missing.Add("speed"); Clock = null; }

            List<long> cr = M.Scan("8B 4B 08 41 0F AF CC 3B C1 ?? ?? ?? ?? ?? ?? 32 C0 48 8B 5C 24 50");
            CraftSites.Clear();
            foreach (long hit in cr)
            {
                byte[] b2 = M.Read(hit + 9, 2);
                if (b2 == null) continue;
                bool orig = b2[0] == 0x0F && b2[1] == 0x8D, patched = b2[0] == 0x90 && b2[1] == 0xE9;
                if (!orig && !patched) continue;
                if (patched) M.WriteCode(hit + 9, new byte[] { 0x0F, 0x8D });
                CraftSites.Add(hit + 9);
            }
            CraftSite = CraftSites.Count > 0 ? CraftSites[0] : 0;
            if (CraftSite == 0) Missing.Add("crafting");

            try { if (!InstallForceEvade()) Missing.Add("forceevade"); } catch { Missing.Add("forceevade"); }
            try { if (!InstallMinigun()) Missing.Add("minigun"); } catch { Missing.Add("minigun"); }
            return null;
        }

        public const int OFF_FORCE_EVADE = 0xE24, OFF_FE_COUNT = 0xE2C;
        public CodeHook ForceEvadeHook;

        bool InstallForceEvade()
        {
            long site = M.Base + 0x9CDAA0;
            byte[] orig = { 0x48, 0x8B, 0xC4, 0x48, 0x89, 0x58, 0x10 };
            byte[] next = M.Read(site + 7, 4);
            if (next == null || next[0] != 0x48 || next[1] != 0x89 || next[2] != 0x70 || next[3] != 0x20) return false;
            byte[] now = M.Read(site, 7);
            if (now != null && now[0] == 0xE9 && now[5] == 0x90 && now[6] == 0x90) M.WriteCode(site, orig);
            CodeHook h = new CodeHook("forceevade", site, orig);
            Asm a = new Asm()
                .Raw(0x49, 0xBA).Imm64(B(OFF_FORCE_EVADE)).Raw(0x41, 0x83, 0x3A, 0x00).JeFar("done")
                .Raw(0x49, 0xBA).Imm64(B(OFF_PLAYER)).Raw(0x4D, 0x8B, 0x12)
                .Raw(0x4C, 0x39, 0xD1).JneFar("done")
                .Raw(0x4D, 0x85, 0xC9).JeFar("done")
                .Raw(0x41, 0x83, 0x39, 0x01).JneFar("done")
                .Raw(0x4C, 0x8B, 0x91, 0x10, 0x65, 0x00, 0x00, 0x4D, 0x85, 0xD2).JeFar("done")
                .Raw(0x4D, 0x8D, 0x9A, 0x68, 0x01, 0x00, 0x00)
                .Raw(0xB8, 0x08, 0x00, 0x00, 0x00)
                .Label("slot")
                .Raw(0x4D, 0x39, 0x0B).Je("found")
                .Raw(0x49, 0x81, 0xC3, 0xA8, 0x00, 0x00, 0x00)
                .Raw(0xFF, 0xC8).Jne("slot")
                .JmpFar("done")
                .Label("found")
                .Raw(0x48, 0x8B, 0x44, 0x24, 0x28)
                .Raw(0x49, 0x89, 0xC3, 0x49, 0xF7, 0xD3)
                .Raw(0x49, 0xBA).Imm64(0x300000000L).Raw(0x4D, 0x85, 0xD3).JneFar("done")
                .Raw(0x49, 0xBA).Imm64(unchecked((long)0xFFFFFFFCFFFFFFFFUL)).Raw(0x4C, 0x21, 0xD0)
                .Raw(0x48, 0x89, 0x44, 0x24, 0x28)
                .Raw(0x49, 0xBA).Imm64(B(OFF_FE_COUNT)).Raw(0xF0, 0x41, 0xFF, 0x02)
                .Label("done")
                .Raw(orig);
            if (h.Install(M, a.Build()) != null) return false;
            ForceEvadeHook = h; Optional.Add(h);
            return true;
        }
        public CodeHook MinigunHook;
        bool InstallMinigun()
        {
            M.WriteInt32(B(OFF_MINIGUN), 0); M.WriteInt32(B(OFF_MINIGUN + 4), 0);
            M.WriteInt32(B(OFF_MINIGUN + 8), 2); M.WriteInt32(B(OFF_MINIGUN + 12), 1);
            string err;
            CodeHook h = Hook("minigun", "48 83 E0 BF 48 89 43 28 44 89 61 18 45 8B D4 41 83 FD 04 0F 82", 12,
                "45 8B D4 41 83 FD 04", x => new Asm()
                    .PushRax().Raw(0x51)
                    .MovRaxImm(B(OFF_MINIGUN)).CmpDwordRaxZero().Je("reset")
                    .Raw(0x48, 0xB9).Imm64(M.Base + 0x5FD1A20)
                    .Raw(0x48, 0x39, 0x19).Jne("out")
                    .Raw(0x8B, 0x4B, 0x28)
                    .Raw(0x81, 0xE1, 0xC0, 0, 0, 0, 0x81, 0xF9, 0xC0, 0, 0, 0)
                    .Jne("reset")
                    .Raw(0x8B, 0x48, 0x04, 0xFF, 0xC1)
                    .Raw(0x3B, 0x48, 0x08).Jb("keep")
                    .Raw(0x31, 0xC9)
                    .Label("keep")
                    .Raw(0x89, 0x48, 0x04)
                    .Raw(0x3B, 0x48, 0x0C).Jb("out")
                    .Raw(0x81, 0x63, 0x28, 0x7F, 0xFF, 0xFF, 0xFF)
                    .Raw(0x48, 0x8B, 0x4B, 0x20, 0x48, 0x85, 0xC9).Je("out")
                    .Raw(0xC7, 0x41, 0x1C, 0, 0, 0, 0)
                    .Jmp("out")
                    .Label("reset")
                    .Raw(0xC7, 0x40, 0x04, 0xFF, 0xFF, 0xFF, 0xFF)
                    .Label("out")
                    .Raw(0x59).PopRax()
                    .Raw(x.Original), out err);
            if (h == null) return false;
            MinigunHook = h; Optional.Add(h);
            return true;
        }
        public void SetMinigun(bool on) { if (MinigunHook != null) M.WriteInt32(B(OFF_MINIGUN), on ? 1 : 0); }

        public const int OFF_AMMO_COUNT = 0xE30, OFF_DROP_LOG = 0x600, OFF_REFILL = 0xE34, OFF_MAX_CACHE = 0xE40;
        static readonly string[] RefillStats = { "health", "rage", "energy" };
        public bool AmmoHooked;
        public CodeHook AmmoHook;
        public int AmmoRestores { get { return M.ReadInt32(B(OFF_AMMO_COUNT)); } }
        static long StatHash(string name) { foreach (StatInfo s in Stats) if (s.Name == name) return s.Hash; return 0; }
        bool InstallAmmo()
        {
            StatInfo comp = null;
            foreach (StatInfo s in Stats) if (s.Name == "companion") comp = s;
            if (comp == null) return false;
            string err;
            CodeHook h = Hook("ammo", "F3 0F 5D F9 76 07 F3 0F 5D C7 0F 28 F8 41 0F 2E F9 48 89 9C 24 88 00 00 00 F3 0F 11 7E 28", 25,
                "F3 0F 11 7E 28", x => new Asm()
                    .PushRax()
                    .Raw(0x48, 0x83, 0x7E, 0x18, 0x00).JeFar("done")
                    .MovRaxImm(B(OFF_PLAYER)).MovRaxDerefRax().TestRaxRax().JeFar("done")
                    .Raw(0x48, 0x39, 0x46, 0x10).JeFar("player")
                    .MovRaxImm(B(OFF_STAT_FLAGS + comp.FlagOffset)).CmpDwordRaxZero().JeFar("done")
                    .Raw(0x41, 0x0F, 0x2F, 0xF9).Jae("check")
                    .Raw(0x51, 0x52)
                    .Raw(0x48, 0xBA).Imm64(B(OFF_DROP_LOG))
                    .Raw(0x8B, 0x0A, 0x83, 0xE1, 0x0F, 0xC1, 0xE1, 0x05)
                    .Raw(0x48, 0x8B, 0x46, 0x10, 0x48, 0x89, 0x44, 0x0A, 0x08)
                    .Raw(0x48, 0x8B, 0x46, 0x20, 0x48, 0x89, 0x44, 0x0A, 0x10)
                    .Raw(0xF3, 0x44, 0x0F, 0x11, 0x4C, 0x0A, 0x18)
                    .Raw(0xF3, 0x0F, 0x11, 0x7C, 0x0A, 0x1C)
                    .Raw(0xF0, 0xFF, 0x02)
                    .Raw(0x5A, 0x59)
                    .Label("check")
                    .MovRaxImm(comp.Hash).Raw(0x48, 0x39, 0x46, 0x20).JneFar("done")
                    .Raw(0x41, 0x0F, 0x2F, 0xF9).Jae("fill")
                    .MovRaxImm(B(OFF_AMMO_COUNT)).Raw(0xF0, 0xFF, 0x00)
                    .Label("fill")
                    .Raw(0x0F, 0x28, 0xF9)
                    .Raw(0x83, 0xBE, 0x94, 0x00, 0x00, 0x00, 0x00).JleFar("done")
                    .Raw(0xF3, 0x0F, 0x5D, 0xBE, 0x94, 0x00, 0x00, 0x00)
                    .JmpFar("done")
                    .Label("player")
                    .Raw(0x51)
                    .MovRaxImm(StatHash("health")).Raw(0x48, 0x39, 0x46, 0x20).Jne("p2")
                    .Raw(0x48, 0xB9).Imm64(B(OFF_MAX_CACHE + 0x00)).Jmp("pcache")
                    .Label("p2")
                    .MovRaxImm(StatHash("rage")).Raw(0x48, 0x39, 0x46, 0x20).Jne("p3")
                    .Raw(0x48, 0xB9).Imm64(B(OFF_MAX_CACHE + 0x10)).Jmp("pcache")
                    .Label("p3")
                    .MovRaxImm(StatHash("energy")).Raw(0x48, 0x39, 0x46, 0x20).Jne("pout")
                    .Raw(0x48, 0xB9).Imm64(B(OFF_MAX_CACHE + 0x20))
                    .Label("pcache")
                    .Raw(0x48, 0x89, 0x31)
                    .Raw(0xF3, 0x0F, 0x11, 0x49, 0x08)
                    .Raw(0x59)
                    .MovRaxImm(B(OFF_REFILL)).CmpDwordRaxZero().JeFar("done")
                    .JmpFar("fill")
                    .Label("pout")
                    .Raw(0x59)
                    .Label("done")
                    .PopRax()
                    .Raw(0x41, 0x0F, 0x2E, 0xF9)
                    .Raw(x.Original), out err);
            if (h == null) return false;
            AmmoHook = h; Optional.Add(h);
            return true;
        }

        public long NativeFrameTick;
        Asm PlayerCave(CodeHook h)
        {
            Asm a = new Asm().PushRax().MovRaxImm(B(OFF_PLAYER)).MovDerefRaxRdi();
            if (NativeFrameTick != 0)
                a.Raw(0x9C, 0x51, 0x52, 0x41, 0x50, 0x41, 0x51, 0x41, 0x52, 0x41, 0x53)
                 .Raw(0x55, 0x48, 0x89, 0xE5)
                 .Raw(0x48, 0x83, 0xE4, 0xF0)
                 .Raw(0x48, 0x81, 0xEC, 0x80, 0x00, 0x00, 0x00)
                 .Raw(0x0F, 0x11, 0x44, 0x24, 0x20, 0x0F, 0x11, 0x4C, 0x24, 0x30)
                 .Raw(0x0F, 0x11, 0x54, 0x24, 0x40, 0x0F, 0x11, 0x5C, 0x24, 0x50)
                 .Raw(0x0F, 0x11, 0x64, 0x24, 0x60, 0x0F, 0x11, 0x6C, 0x24, 0x70)
                 .Raw(0x48, 0x89, 0xF9)
                 .MovRaxImm(NativeFrameTick).Raw(0xFF, 0xD0)
                 .Raw(0x0F, 0x10, 0x44, 0x24, 0x20, 0x0F, 0x10, 0x4C, 0x24, 0x30)
                 .Raw(0x0F, 0x10, 0x54, 0x24, 0x40, 0x0F, 0x10, 0x5C, 0x24, 0x50)
                 .Raw(0x0F, 0x10, 0x64, 0x24, 0x60, 0x0F, 0x10, 0x6C, 0x24, 0x70)
                 .Raw(0x48, 0x89, 0xEC, 0x5D)
                 .Raw(0x41, 0x5B, 0x41, 0x5A, 0x41, 0x59, 0x41, 0x58, 0x5A, 0x59, 0x9D);
            return a.PopRax().Raw(h.Original);
        }

        public int Refill()
        {
            if (!AmmoHooked) return -1;
            M.WriteInt32(B(OFF_REFILL), 1);
            return 1;
        }
        public void EndRefill() { M.WriteInt32(B(OFF_REFILL), 0); }
        public void SetForceEvade(bool on) { M.WriteInt32(B(OFF_FORCE_EVADE), on ? 1 : 0); }

        public GameClock Clock;
        public long CraftSite;
        public readonly List<long> CraftSites = new List<long>();
        public bool Crafting { get; private set; }
        public void SetCrafting(bool on)
        {
            if (CraftSites.Count == 0 || on == Crafting) return;
            bool ok = true;
            foreach (long s in CraftSites) ok &= M.WriteCode(s, on ? new byte[] { 0x90, 0xE9 } : new byte[] { 0x0F, 0x8D });
            if (ok) Crafting = on;
        }
        public void SetSpeed(double s) { if (Clock != null) Clock.SetSpeed(s); }

        public long LastTarget { get { return M.ReadInt64(B(OFF_LAST_TARGET)); } }
        public float HealthOf(long creature)
        {
            if (creature == 0) return -1f;
            float v = M.ReadFloat(creature + OFF_HEALTH_METER + 0x28);
            return (v >= 0f && v < 1e7f) ? v : -1f;
        }
        public int HitsDealt { get { return M.ReadInt32(B(OFF_HITS_DEALT)); } }
        public int HitsTaken { get { return M.ReadInt32(B(OFF_HITS_TAKEN)); } }

        public float PlayerMeter(string hexId)
        {
            long id = Convert.ToInt64(hexId, 16);
            for (int i = 0; i < 64; i++)
            {
                long p = M.ReadInt64(B(OFF_METER_LOG) + 8 + i * 8);
                if (p != 0 && M.ReadInt64(p + 0x20) == id && M.ReadInt64(p + 0x10) == Player) return M.ReadFloat(p + 0x28);
            }
            return -1f;
        }

        void EmitStats(Asm a, bool companion)
        {
            for (int i = 0; i < Stats.Count; i++)
            {
                StatInfo s = Stats[i];
                if (s.Companion != companion) continue;
                if (s.Name == "companion" && AmmoHooked) continue;
                string next = (companion ? "c" : "p") + i;
                a.MovRaxImm(B(OFF_STAT_FLAGS + s.FlagOffset)).CmpDwordRaxZero().Je(next)
                 .MovRaxImm(s.Hash).CmpRaxRbx(0x20).Jne(next);
                if (s.Double)
                    a.Raw(0x48, 0x83, 0xEC, 0x10, 0x0F, 0x11, 0x04, 0x24)
                     .Raw(0xF3, 0x41, 0x0F, 0x10, 0xC0, 0xF3, 0x0F, 0x58, 0xC0)
                     .Raw(0xF3, 0x0F, 0x11, 0x43, 0x28)
                     .Raw(0xC7, 0x43, 0x78, 0x00, 0x00, 0x00, 0x00)
                     .Raw(0xC6, 0x83, 0x80, 0x00, 0x00, 0x00, 0x01)
                     .Raw(0x0F, 0x10, 0x04, 0x24, 0x48, 0x83, 0xC4, 0x10);
                else if (s.MinusEps) a.MovRaxImm(B(OFF_EPS)).MeterSetMaxMinus();
                else a.MovssRbxXmm8(0x28);
                a.Label(next);
            }
        }

        public void Uninstall()
        {
            SetCrafting(false);
            if (Clock != null) Clock.Release();
            for (int i = Optional.Count - 1; i >= 0; i--) Optional[i].Uninstall(M);
            if (MeterHook != null) MeterHook.Uninstall(M);
            if (DamageHook != null) DamageHook.Uninstall(M);
            if (PlayerHook != null) PlayerHook.Uninstall(M);
        }

        public long Player { get { return M.ReadInt64(B(OFF_PLAYER)); } }
        public void SetDamageMult(float v) { M.WriteFloat(B(OFF_DMG_MULT), v); }
        public void SetTakenMult(float v) { M.WriteFloat(B(OFF_TAKEN_MULT), v); }
        public void SetFovAdd(float degrees) { M.WriteFloat(B(OFF_FOV_ADD), degrees); }
        public float FovNow { get { return M.ReadFloat(B(OFF_FOV_NOW)); } }
        public void SetFlag(int off, bool on) { M.WriteInt32(B(off), on ? 1 : 0); }
        public void SetStunMult(float v) { M.WriteFloat(B(OFF_STUN_MULT), v); }
        public void SetHackMult(int v) { M.WriteInt32(B(OFF_HACK_MULT), v); }
        public void SetXpMult(int v) { M.WriteInt32(B(OFF_XP_MULT), v); }
        public void SetStat(string name, bool on) { foreach (StatInfo s in Stats) if (s.Name == name) M.WriteInt32(B(OFF_STAT_FLAGS + s.FlagOffset), on ? 1 : 0); }

        long MaxHealthBaseAddr()
        {
            long p = Player; if (p == 0) return 0;
            long handle = M.ReadInt64(p + OFF_HEALTH_METER + 0x18); if (handle == 0) return 0;
            float v = M.ReadFloat(handle + 0x14);
            return (v >= 1f && v <= 100000f) ? handle + 0x14 : 0;
        }
        public float GetMaxHealthBase() { long a = MaxHealthBaseAddr(); return a == 0 ? -1f : M.ReadFloat(a); }
        public bool SetMaxHealthBase(float v) { long a = MaxHealthBaseAddr(); return a != 0 && M.WriteFloat(a, v); }

        long walletGlobal;
        long WalletGlobal()
        {
            if (walletGlobal == 0)
            {
                List<long> hits = M.Scan("48 63 C2 48 8D 0C C0 48 8B 05 ?? ?? ?? ?? 48 8D 04 C8 C3");
                if (hits.Count == 1) walletGlobal = hits[0] + 14 + M.ReadInt32(hits[0] + 10);
            }
            return walletGlobal;
        }

        public long WalletEntry(string name)
        {
            long g = WalletGlobal(); if (g == 0) return 0;
            long wallets = M.ReadInt64(g); if (wallets == 0) return 0;
            long entries = M.ReadInt64(wallets + 0x10); if (entries == 0) return 0;
            string want = name + "\0";
            long loose = 0;
            for (int i = 0; i < 1024; i++)
            {
                long e = entries + i * 16;
                long def = M.ReadInt64(e); if (def == 0) continue;
                long a = M.ReadInt64(def + 0x28); if (a == 0) continue;
                long b = M.ReadInt64(a); if (b == 0) continue;
                byte[] raw = M.Read(b + 0x18, 64); if (raw == null) continue;
                string s = Encoding.ASCII.GetString(raw);
                if (s.StartsWith(want)) return e;
                if (loose == 0 && s.IndexOf(want, StringComparison.Ordinal) > 0) loose = e;
            }
            return loose;
        }

        public int GetWallet(string name) { long e = WalletEntry(name); return e == 0 ? -1 : M.ReadInt32(e + 8); }
        public bool SetWallet(string name, int amount) { long e = WalletEntry(name); return e != 0 && M.WriteInt32(e + 8, amount); }
    }
}
