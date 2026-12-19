using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;

namespace ModManagerPlus
{
    // Pure format conversion: no game state, filesystem writes, or downloaded code.
    internal static class PresetIniCodec
    {
        internal const string Prefix = "LoadOrderProfile_";
        internal const int MaxMods = 10000;

        public static bool ValidName(string name) => !string.IsNullOrWhiteSpace(name) && name.Length <= 120 &&
            name.IndexOfAny(new[] { '[', ']', '\r', '\n', '\0' }) < 0 && !name.Any(char.IsControl);

        public static bool ValidDirectory(string name) => !string.IsNullOrWhiteSpace(name) && name.Length <= 255 &&
            name != "." && name != ".." && !name.Any(char.IsControl) &&
            name.IndexOfAny(new[] { '/', '\\', ':', ',', '[', ']', '<', '>', '"', '|', '?', '*' }) < 0;

        public static List<ModPreset> Read(string text)
        {
            if (text.Length > 16 * 1024 * 1024) throw new FormatException(UiText.Text("PresetINIExceeds16MiB"));
            var sections = new Dictionary<string, Dictionary<string, string>>(StringComparer.OrdinalIgnoreCase);
            Dictionary<string, string>? section = null;
            using var reader = new StringReader(text);
            string? raw;
            while ((raw = reader.ReadLine()) != null)
            {
                string line = raw.Trim().TrimStart('\uFEFF');
                if (line.Length == 0 || line.StartsWith(";") || line.StartsWith("#") || line.StartsWith("//")) continue;
                // Do not attach a malformed/multiline heading and its following text
                // to the preceding valid profile (older UI allowed arbitrary names).
                if (line.StartsWith("[") && !line.EndsWith("]")) { section = null; continue; }
                if (line.StartsWith("[") && line.EndsWith("]"))
                {
                    string name = line.Substring(1, line.Length - 2);
                    bool relevant = name.StartsWith(Prefix, StringComparison.Ordinal) ||
                        string.Equals(name, "Preset", StringComparison.OrdinalIgnoreCase) ||
                        (name.StartsWith("Mod", StringComparison.OrdinalIgnoreCase) &&
                         int.TryParse(name.Substring(3), out int index) && index > 0 && index <= MaxMods);
                    // Full usersettings.ini can contain unrelated, repeated configuration
                    // keys (including embedded text). They are not part of preset import.
                    if (!relevant) { section = null; continue; }
                    if (sections.ContainsKey(name)) throw new FormatException(UiText.Format("DuplicateINISection", name));
                    section = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    sections.Add(name, section);
                }
                else if (section != null)
                {
                    int equals = line.IndexOf('=');
                    if (equals <= 0) continue;
                    string key = line.Substring(0, equals).Trim();
                    if (section.ContainsKey(key)) throw new FormatException(UiText.Format("DuplicateINIKey", key));
                    section.Add(key, line.Substring(equals + 1).Trim());
                }
            }
            var presets = new List<ModPreset>();
            foreach (var pair in sections.Where(s => s.Key.StartsWith(Prefix, StringComparison.Ordinal)))
                presets.Add(ReadNative(pair.Key.Substring(Prefix.Length), pair.Value));
            if (presets.Count == 0 && sections.TryGetValue("Preset", out var legacy))
            {
                var preset = new ModPreset { Name = Get(legacy, "Name", "Imported Preset") };
                RequireName(preset.Name);
                int count = Count(legacy, "NumberOfMods");
                for (int i = 1; i <= count; i++)
                {
                    if (!sections.TryGetValue("Mod" + i, out var row)) throw new FormatException(UiText.Format("MissingModEntry", i));
                    if (!bool.TryParse(Get(row, "IsSteam"), out bool steam)) throw new FormatException(UiText.Text("InvalidIsSteam"));
                    ulong id = Id(Get(row, "SteamId", "0"));
                    if (steam && id == 0) throw new FormatException(UiText.Text("WorkshopEntryHasNoSteamID"));
                    var mod = new PresetModEntry { IsSteam = steam, SteamId = steam ? id : 0,
                        Name = Get(row, "Name"), DirectoryName = Get(row, "DirectoryName"), LoadOrder = i };
                    if (int.TryParse(Get(row, "LoadOrder"), out int order) && order > 0) mod.LoadOrder = order;
                    if (!steam && string.IsNullOrWhiteSpace(mod.Name) && !ValidDirectory(mod.DirectoryName))
                        throw new FormatException(UiText.Text("LocalEntryHasNoName"));
                    preset.Mods.Add(mod);
                }
                RejectDuplicates(preset.Mods);
                presets.Add(preset);
            }
            return presets;
        }

        public static ModPreset ReadNative(string name, IDictionary<string, string> values)
        {
            RequireName(name);
            var preset = new ModPreset { Name = name, NativeProfileName = name,
                FilePath = "native-profile:" + name, LegacySource = Get(values, "ModManagerPlusLegacySource") };
            int count = Count(values, "NumberOfModFiles");
            for (int i = 1; i <= count; i++)
            {
                string[] parts = Get(values, "Mod" + i + "Directory").Split(',');
                if (parts.Length != 3 || !ValidDirectory(parts[0].Trim()) || !bool.TryParse(parts[1], out bool enabled))
                    throw new FormatException(UiText.Format("InvalidNativeModDirectory", i));
                ulong id = Id(parts[2].Trim());
                var mod = new PresetModEntry { DirectoryName = parts[0].Trim(), SteamId = id, IsSteam = id != 0,
                    Name = Get(values, "Mod" + i + "Name", parts[0].Trim()), LoadOrder = i };
                (enabled ? preset.Mods : preset.DisabledMods).Add(mod);
            }
            RejectDuplicates(preset.Mods.Concat(preset.DisabledMods));
            return preset;
        }

        public static Dictionary<string, string> NativeValues(ModPreset preset, bool includeMigrationSource = false)
        {
            RequireName(preset.Name);
            var rows = preset.Mods.Select(m => (Mod: m, Enabled: true))
                .Concat(preset.DisabledMods.Select(m => (Mod: m, Enabled: false)))
                .OrderBy(x => x.Mod.LoadOrder).ToList();
            if (rows.Count > MaxMods) throw new FormatException(UiText.Text("TooManyModsInPreset"));
            RejectDuplicates(rows.Select(x => x.Mod));
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                { ["NumberOfModFiles"] = rows.Count.ToString(CultureInfo.InvariantCulture) };
            for (int i = 0; i < rows.Count; i++)
            {
                var row = rows[i];
                if (!ValidDirectory(row.Mod.DirectoryName) || (row.Mod.IsSteam && row.Mod.SteamId == 0))
                    throw new FormatException(UiText.Format("CannotRepresentModDirectory", row.Mod.Name));
                string key = "Mod" + (i + 1);
                values[key + "Directory"] = row.Mod.DirectoryName + "," + row.Enabled + "," +
                    (row.Mod.IsSteam ? row.Mod.SteamId : 0).ToString(CultureInfo.InvariantCulture);
                values[key + "Name"] = CleanText(row.Mod.Name);
            }
            if (includeMigrationSource && !string.IsNullOrEmpty(preset.LegacySource))
                values["ModManagerPlusLegacySource"] = CleanText(preset.LegacySource);
            return values;
        }

        public static string Write(ModPreset preset)
        {
            var output = new StringBuilder();
            output.AppendLine("; Sea Power native load-order profile. Import through ModManagerPlus.");
            output.AppendLine("[" + Prefix + preset.Name + "]");
            foreach (var pair in NativeValues(preset)) output.AppendLine(pair.Key + "=" + pair.Value);
            return output.ToString();
        }

        public static void Normalize(ModPreset preset, IEnumerable<PresetModEntry> installed)
        {
            var available = installed.ToList();
            var enabled = preset.Mods.Select(m => Resolve(m, available)).ToList();
            RejectDuplicates(enabled);
            var disabled = preset.DisabledMods.Select(m => Resolve(m, available))
                .Where(m => !enabled.Any(e => SameMod(e, m))).ToList();
            foreach (var mod in available)
                if (!enabled.Concat(disabled).Any(m => SameMod(m, mod))) disabled.Add(Copy(mod));
            RejectDuplicates(disabled);
            int count = enabled.Count + disabled.Count;
            if (count > MaxMods) throw new FormatException(UiText.Text("TooManyModsInPreset"));
            var slots = new PresetModEntry?[count];
            foreach (var mod in enabled.OrderBy(m => m.LoadOrder > 0 ? m.LoadOrder : int.MaxValue)
                .Concat(disabled.OrderBy(m => m.LoadOrder > 0 ? m.LoadOrder : int.MaxValue)))
            {
                int wanted = Math.Max(0, Math.Min(count - 1, mod.LoadOrder > 0 ? mod.LoadOrder - 1 : count - 1));
                int free = wanted;
                while (free < count && slots[free] != null) free++;
                if (free == count) { free = wanted - 1; while (free >= 0 && slots[free] != null) free--; }
                if (free < 0) throw new FormatException(UiText.Text("CannotPlacePresetMod"));
                slots[free] = mod;
            }
            for (int i = 0; i < slots.Length; i++) slots[i]!.LoadOrder = i + 1;
            preset.Mods = enabled.OrderBy(m => m.LoadOrder).ToList();
            preset.DisabledMods = disabled.OrderBy(m => m.LoadOrder).ToList();
        }

        public static bool SameMod(PresetModEntry left, PresetModEntry right) => left.IsSteam == right.IsSteam &&
            (left.IsSteam ? left.SteamId == right.SteamId :
                string.Equals(!string.IsNullOrEmpty(left.DirectoryName) && !string.IsNullOrEmpty(right.DirectoryName)
                    ? left.DirectoryName : left.Name,
                    !string.IsNullOrEmpty(left.DirectoryName) && !string.IsNullOrEmpty(right.DirectoryName)
                    ? right.DirectoryName : right.Name, StringComparison.OrdinalIgnoreCase));

        public static ModPreset Clone(ModPreset preset) => new ModPreset { Name = preset.Name, FilePath = preset.FilePath,
            NativeProfileName = preset.NativeProfileName, LegacySource = preset.LegacySource,
            Mods = preset.Mods.Select(Copy).ToList(), DisabledMods = preset.DisabledMods.Select(Copy).ToList() };

        private static PresetModEntry Resolve(PresetModEntry entry, List<PresetModEntry> available)
        {
            var mod = Copy(entry);
            var match = available.FirstOrDefault(m => SameMod(entry, m));
            if (match != null) { mod.DirectoryName = match.DirectoryName; mod.Name = match.Name; }
            if (string.IsNullOrEmpty(mod.DirectoryName))
                mod.DirectoryName = mod.IsSteam ? mod.SteamId.ToString(CultureInfo.InvariantCulture) : mod.Name;
            if (!ValidDirectory(mod.DirectoryName)) throw new FormatException(UiText.Format("InvalidLocalDirectory", mod.Name));
            return mod;
        }

        private static PresetModEntry Copy(PresetModEntry m) => new PresetModEntry { IsSteam = m.IsSteam,
            SteamId = m.SteamId, Name = m.Name, DirectoryName = m.DirectoryName, LoadOrder = m.LoadOrder };
        private static void RequireName(string name)
        { if (!ValidName(name)) throw new FormatException(UiText.Text("PresetNameRequirements")); }
        private static string CleanText(string value) => value.Replace('\r', ' ').Replace('\n', ' ').Replace('\0', ' ');
        private static string Get(IDictionary<string, string> row, string key, string fallback = "") =>
            row.TryGetValue(key, out string? value) ? value : fallback;
        private static int Count(IDictionary<string, string> row, string key)
        { if (!int.TryParse(Get(row, key), out int count) || count < 0 || count > MaxMods) throw new FormatException(UiText.Format("InvalidPresetField", key)); return count; }
        private static ulong Id(string value)
        { if (!ulong.TryParse(value, NumberStyles.None, CultureInfo.InvariantCulture, out ulong id)) throw new FormatException(UiText.Text("InvalidSteamID")); return id; }
        private static void RejectDuplicates(IEnumerable<PresetModEntry> mods)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var mod in mods)
                if (!seen.Add(mod.IsSteam ? "steam:" + mod.SteamId : "local:" +
                    (string.IsNullOrEmpty(mod.DirectoryName) ? mod.Name : mod.DirectoryName)))
                    throw new FormatException(UiText.Format("DuplicateModInPreset", mod.Name));
        }
    }
}
