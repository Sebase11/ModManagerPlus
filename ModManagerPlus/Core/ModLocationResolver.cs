using System;
using System.Collections.Generic;
using System.IO;

namespace ModManagerPlus
{
    // Anchor Chain can load a DLL from a subfolder. Match the directory that
    // Sea Power actually registered, not a display name or a Steam library path.
    internal static class ModLocationResolver
    {
        public static T? FindOwner<T>(string? assemblyPath, IEnumerable<T> directories,
            Func<T, string?> rootOf) where T : class
        {
            string? path = CanonicalPath(assemblyPath);
            if (path == null) return null;
            T? owner = null;
            int bestLength = 0;
            foreach (T directory in directories)
            {
                string? root = CanonicalPath(rootOf(directory));
                if (root == null) continue;
                string prefix = root.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                    + Path.DirectorySeparatorChar;
                if (prefix.Length <= bestLength || !path.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)) continue;
                bestLength = prefix.Length;
                owner = directory;
            }
            return owner;
        }

        private static string? CanonicalPath(string? path)
        {
            if (string.IsNullOrWhiteSpace(path) || !Path.IsPathRooted(path)) return null;
            try { return Path.GetFullPath(path); }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is IOException)
            {
                return null;
            }
        }

        public static bool EnabledRow(string row, string folder, ulong workshopId)
        {
            if (string.IsNullOrWhiteSpace(folder) || string.IsNullOrWhiteSpace(row)) return false;
            string[] fields = row.Split(',');
            if (fields.Length < 2 || fields.Length > 3 || string.IsNullOrWhiteSpace(fields[0]) ||
                !bool.TryParse(fields[1], out bool enabled) || !enabled) return false;
            if (fields.Length == 3)
            {
                if (!ulong.TryParse(fields[2], out ulong id)) return false;
                if (id != 0 || workshopId != 0) return id == workshopId;
            }
            return string.Equals(fields[0].Trim(), folder, StringComparison.OrdinalIgnoreCase);
        }
    }
}
