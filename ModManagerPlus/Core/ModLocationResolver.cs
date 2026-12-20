using System;
using System.Collections.Generic;
using System.IO;
using System.Reflection;

namespace ModManagerPlus
{
    // Keep mod-owned files beside the published DLL, even if a Keel compatibility
    // pack loaded a prepared copy from its cache.
    internal static class ModLocationResolver
    {
        internal static string PluginPath { get; } = ResolvePluginPath(
            typeof(ModLocationResolver).Assembly, Type.GetType("SeaPowerKeel.Keel, SeaPowerKeel"));

        internal static string PluginFolder => Path.GetDirectoryName(PluginPath)
            ?? throw new InvalidOperationException("The ModManager+ plugin has no parent directory.");

        internal static string ResolvePluginPath(Assembly plugin, Type? keel)
        {
            var sourceOf = keel?.GetMethod("SourceOf", BindingFlags.Public | BindingFlags.Static,
                null, new[] { typeof(Assembly) }, null);
            try
            {
                string? source = sourceOf?.Invoke(null, new object[] { plugin }) as string;
                return CanonicalPath(source) ?? plugin.Location;
            }
            catch (TargetInvocationException)
            {
                return plugin.Location;
            }
        }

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
