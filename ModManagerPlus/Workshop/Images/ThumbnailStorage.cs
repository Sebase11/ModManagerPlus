using System;
using System.IO;

namespace ModManagerPlus
{
    // Only encoded, straight-alpha images survive between menus. Never put a
    // failed download on disk or erase the previous preview on a failed refresh.
    internal static class ThumbnailStorage
    {
        private const long MenuPixels = 48L * 1024 * 1024 / 4;
        public static long PixelLimit(int installed) =>
            Math.Max(1L, Math.Min(256L * 256, MenuPixels / Math.Max(1, installed)));

        public static (byte[]? Data, bool Fresh) Read(string path, uint updated, DateTime nowUtc)
        {
            var file = new FileInfo(path);
            if (!file.Exists || file.Length <= 0 || file.Length > 12 * 1024 * 1024)
                return (null, false);
            DateTime written = file.LastWriteTimeUtc;
            bool fresh = written <= nowUtc && nowUtc - written < TimeSpan.FromDays(1)
                && written >= DateTimeOffset.FromUnixTimeSeconds(updated).UtcDateTime;
            return (File.ReadAllBytes(path), fresh);
        }

        public static void Write(string path, byte[] bytes)
        {
            if (bytes.Length == 0) return;
            Directory.CreateDirectory(Path.GetDirectoryName(path)!);
            string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                File.WriteAllBytes(temp, bytes);
                if (File.Exists(path)) File.Replace(temp, path, null);
                else File.Move(temp, path);
            }
            finally { if (File.Exists(temp)) File.Delete(temp); }
        }
    }
}
