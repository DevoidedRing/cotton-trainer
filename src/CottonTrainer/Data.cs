using System;
using System.IO;

namespace CottonTrainer
{
    static class Data
    {
        static string dir;
        public static string Dir
        {
            get
            {
                if (dir != null) return dir;
                string local = Path.Combine(AppContext.BaseDirectory, "Data");
                dir = Usable(local) ? local : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Cotton Trainer");
                try { Directory.CreateDirectory(dir); } catch { }
                return dir;
            }
        }

        static bool Usable(string d)
        {
            try
            {
                Directory.CreateDirectory(d);
                string t = Path.Combine(d, "write.test"); File.WriteAllText(t, ""); File.Delete(t);
                return true;
            }
            catch { return false; }
        }
    }
}
