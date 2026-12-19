using SeaPower;
using System.IO;

namespace ModManagerPlus
{
    internal static class ModConfig
    {
        public static IniHandler? Open(string? folder, bool create)
        {
            if (string.IsNullOrEmpty(folder)) return null;
            string path = Path.Combine(folder, "mm+_config.ini");
            if (!File.Exists(path))
            {
                if (!create) return null;
                using (var writer = new StreamWriter(new FileStream(path, FileMode.CreateNew, FileAccess.Write)))
                    writer.WriteLine("[config]");
            }
            var ini = new IniHandler();
            ini.open(path, useCaching: false, forceDisk: true);
            return ini;
        }
    }
}
