using System;
using System.Collections.Generic;

namespace CottonTrainer
{
    public class CodeHook
    {
        public string Name;
        public long Site;
        public byte[] Original;
        public long Cave;
        public bool Installed;

        public CodeHook(string name, long site, byte[] original) { Name = name; Site = site; Original = original; }

        public string Install(GameMemory m, byte[] caveBody)
        {
            if (Installed) return null;
            byte[] now = m.Read(Site, Original.Length);
            if (now == null) return Name + ": cannot read game code";
            for (int i = 0; i < Original.Length; i++)
                if (now[i] != Original[i]) return Name + ": game code is not what we expect (game updated, or another trainer is hooked here)";

            if (Cave == 0) Cave = m.AllocNear(0x1000);
            if (Cave == 0) return Name + ": could not allocate memory near the game";

            List<byte> code = new List<byte>(caveBody);
            code.Add(0xFF); code.Add(0x25); code.AddRange(new byte[4]);
            code.AddRange(BitConverter.GetBytes(Site + Original.Length));
            if (!m.Write(Cave, code.ToArray())) return Name + ": could not write code cave";

            long rel = Cave - (Site + 5);
            if (rel > int.MaxValue || rel < int.MinValue) return Name + ": code cave too far away";
            byte[] patch = new byte[Original.Length];
            patch[0] = 0xE9;
            Array.Copy(BitConverter.GetBytes((int)rel), 0, patch, 1, 4);
            for (int i = 5; i < patch.Length; i++) patch[i] = 0x90;
            if (!m.WriteCode(Site, patch)) return Name + ": could not patch game code";
            Installed = true;
            return null;
        }

        public string Uninstall(GameMemory m)
        {
            if (!Installed) return null;
            if (!m.WriteCode(Site, Original)) return Name + ": could not restore game code";
            Installed = false;
            return null;
        }
    }
}
