using SeaPower;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using UnityEngine;
using static ModManagerPlus.ModDirectoryRules;

namespace ModManagerPlus
{
    // Native profiles are the source of truth. Portable INIs are exchange files only.
    public static class PresetManager
    {
        public static Func<IEnumerable<SearchDirectory>>? CurrentDirectories { get; set; }
        public static Action? ProfilesChanged { get; set; }
        public static string LastError { get; private set; } = string.Empty;
        public static string SettingsPath => Path.Combine(Application.persistentDataPath, "usersettings.ini");
        public static string PresetsFolder => Application.persistentDataPath;
        private static string ModFolder => Path.GetDirectoryName(Assembly.GetExecutingAssembly().Location) ?? string.Empty;
        public static string ExchangeFolder => Path.Combine(ModFolder, "preset_exports");
        private static bool _backedUp;
        public static bool Matches(PresetModEntry mod, SearchDirectory dir) => mod.IsSteam == dir.IsSteam &&
            (mod.IsSteam ? mod.SteamId == (ulong)dir.steamId : !string.IsNullOrEmpty(mod.DirectoryName)
                ? string.Equals(mod.DirectoryName, dir.DirectoryInfo.Name, StringComparison.OrdinalIgnoreCase)
                : string.Equals(mod.Name, dir.Name, StringComparison.OrdinalIgnoreCase));

        // A native profile can contain mods which aren't installed here.
        // Reorder only the occupied slots, leaving the missing entries in place.
        internal static bool ApplyInstalledOrder(ModPreset preset, IEnumerable<SearchDirectory> order)
        {
            var rows = preset.Mods.Concat(preset.DisabledMods).ToList();
            var installed = new List<PresetModEntry>();
            foreach (var dir in order)
            {
                var row = rows.FirstOrDefault(mod => Matches(mod, dir));
                if (row != null) installed.Add(row);
            }
            var slots = installed.Select(mod => mod.LoadOrder).OrderBy(n => n).ToArray();
            bool changed = false;
            for (int i = 0; i < slots.Length; i++)
            {
                changed |= installed[i].LoadOrder != slots[i];
                installed[i].LoadOrder = slots[i];
            }
            return changed;
        }

        // Stage an edit without a disk write. A multi-mod action saves once,
        // with both the enabled and disabled portions of the native profile.
        public static bool SetModEnabled(ModPreset preset, SearchDirectory directory, int position, bool enabled)
        {
            if (!IsLoadOrderEntry(directory)) return false;
            var destination = enabled ? preset.Mods : preset.DisabledMods;
            var source = enabled ? preset.DisabledMods : preset.Mods;
            var previous = source.FirstOrDefault(mod => Matches(mod, directory));
            int removed = source.RemoveAll(mod => Matches(mod, directory));
            if (destination.Any(mod => Matches(mod, directory))) return removed > 0;
            destination.Add(previous ?? new PresetModEntry { IsSteam = directory.IsSteam,
                SteamId = directory.IsSteam ? (ulong)directory.steamId : 0UL,
                Name = directory.Name, DirectoryName = directory.DirectoryInfo.Name, LoadOrder = position });
            return true;
        }

        // Both the single checkbox and multi-select edit the same native profile.
        // Save verifies the write before we publish either the draft or the live changes.
        internal static bool TrySetModsEnabled(ModPreset? active,
            IReadOnlyList<(SearchDirectory Dir, int Position)> changes, bool enabled)
        {
            if (active != null)
            {
                ModPreset draft = PresetIniCodec.Clone(active);
                bool changed = false;
                foreach (var item in changes)
                    changed |= SetModEnabled(draft, item.Dir, item.Position, enabled);
                if (changed)
                {
                    if (Save(draft) == null) return false;
                    active.Mods = draft.Mods;
                    active.DisabledMods = draft.DisabledMods;
                }
            }
            foreach (var item in changes)
                if (IsLoadOrderEntry(item.Dir) && item.Dir.IsChecked != enabled) item.Dir.IsChecked = enabled;
            return true;
        }

        internal static List<PresetModEntry> Installed()
        {
            var directories = CurrentDirectories?.Invoke() ?? Singleton<FileManager>.Instance.Directories;
            return directories.Where(IsLoadOrderEntry)
                .Select((d, i) => new PresetModEntry { IsSteam = d.IsSteam, SteamId = d.IsSteam ? (ulong)d.steamId : 0,
                    Name = d.Name, DirectoryName = d.DirectoryInfo.Name, LoadOrder = i + 1 }).ToList();
        }

        internal static IniHandler OpenSettings() => Utils.openPersistentIniFile("", "usersettings.ini", logErrors: true, useCaching: false)
            ?? throw new IOException(UiText.Text("CouldNotOpenNativeUsersettingsIni"));

        private static ModPreset ReadNative(IniHandler ini, string name)
        {
            string section = PresetIniCodec.Prefix + name;
            int count = ini.readValue(section, "NumberOfModFiles", -1, performLogging: false);
            if (count < 0 || count > PresetIniCodec.MaxMods) throw new FormatException(UiText.Text("InvalidNumberOfModFiles"));
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
                { ["NumberOfModFiles"] = count.ToString(),
                  ["ModManagerPlusLegacySource"] = ini.readValue(section, "ModManagerPlusLegacySource", "", performLogging: false) };
            for (int i = 1; i <= count; i++)
            {
                string key = "Mod" + i;
                values[key + "Directory"] = ini.readValue(section, key + "Directory", "", performLogging: false);
                string label = ini.readValue(section, key + "Name", "", performLogging: false);
                if (!string.IsNullOrWhiteSpace(label)) values[key + "Name"] = label;
            }
            ModPreset preset = PresetIniCodec.ReadNative(name, values);
            foreach (var mod in preset.Mods.Concat(preset.DisabledMods))
            {
                var dir = CurrentDirectories?.Invoke().FirstOrDefault(d => Matches(mod, d));
                if (dir != null) mod.Name = dir.Name;
            }
            return preset;
        }

        private static List<ModPreset> LoadNative()
        {
            var ini = OpenSettings();
            var presets = new List<ModPreset>();
            foreach (string name in Singleton<FileManager>.Instance.GetLoadOrderProfileNames())
            {
                try { presets.Add(ReadNative(ini, name)); }
                catch (Exception ex) { Debug.LogWarning("[ModManagerPlus] Invalid native profile '" + name + "': " + ex.Message); }
            }
            return presets;
        }

        public static List<ModPreset> LoadAll()
        {
            try
            {
                List<ModPreset> presets = LoadNative();
                PresetMigration.ImportLegacyProfiles(ModFolder, presets);
                return presets.OrderBy(p => p.Name, StringComparer.OrdinalIgnoreCase).ToList();
            }
            catch (Exception ex) { Fail("Load presets", ex); return new List<ModPreset>(); }
        }

        public static ModPreset? Read(string filePath)
        {
            try { return ReadExchange(filePath).FirstOrDefault(); }
            catch (Exception ex) { Fail("Read preset", ex); return null; }
        }

        private static List<ModPreset> ReadExchange(string path)
        {
            if (new FileInfo(path).Length > 16 * 1024 * 1024) throw new FormatException(UiText.Text("PresetINIExceeds16MiB"));
            return PresetIniCodec.Read(File.ReadAllText(path));
        }

        internal static void BackupSettings()
        {
            if (_backedUp) return;
            if (File.Exists(SettingsPath)) File.Copy(SettingsPath, SettingsPath + ".ModManagerPlus-presets.bak", overwrite: true);
            _backedUp = true;
        }

        public static string? Save(ModPreset preset)
        {
            try
            {
                LastError = string.Empty;
                ModPreset draft = PresetIniCodec.Clone(preset);
                draft.Name = draft.Name.Trim();
                PresetIniCodec.Normalize(draft, Installed());
                var values = PresetIniCodec.NativeValues(draft, includeMigrationSource: true);
                var ini = OpenSettings();
                string section = PresetIniCodec.Prefix + draft.Name;
                bool sameName = string.Equals(preset.NativeProfileName, draft.Name, StringComparison.Ordinal);
                if (!sameName && ini.doesSectionExist(section)) throw new IOException(UiText.Text("ANativePresetWithThisNameAlreadyExists"));
                BackupSettings();
                ini.RemoveSection(section);
                foreach (var pair in values) ini.writeValue(section, pair.Key, pair.Value);
                if (!string.IsNullOrEmpty(draft.LegacySource))
                    ini.writeValue(PresetMigration.Section, PresetMigration.Key(draft.LegacySource), true);
                ini.saveFile();
                // IniHandler logs some disk failures instead of throwing: confirm a fresh read.
                ModPreset written = ReadNative(OpenSettings(), draft.Name);
                if (!HaveSameMods(written, draft)) throw new IOException(UiText.Text("CouldNotVerifyTheSavedNativeProfile"));
                string oldName = preset.NativeProfileName;
                if (!string.IsNullOrEmpty(oldName) && !sameName)
                {
                    Singleton<FileManager>.Instance.DeleteLoadOrderProfile(oldName);
                    if (Singleton<FileManager>.Instance.GetLoadOrderProfileNames().Contains(oldName))
                        throw new IOException(UiText.Text("NewProfileSavedButTheOldProfileCouldNot"));
                }
                preset.Name = draft.Name;
                preset.NativeProfileName = draft.Name;
                preset.FilePath = "native-profile:" + draft.Name;
                preset.Mods = draft.Mods;
                preset.DisabledMods = draft.DisabledMods;
                NotifyChanged();
                Debug.Log("[ModManagerPlus] Saved native load-order profile: " + draft.Name);
                return preset.FilePath;
            }
            catch (Exception ex) { Fail("Save preset", ex); return null; }
        }

        public static bool Delete(ModPreset preset)
        {
            try
            {
                BackupSettings();
                Singleton<FileManager>.Instance.DeleteLoadOrderProfile(preset.NativeProfileName);
                if (Singleton<FileManager>.Instance.GetLoadOrderProfileNames().Contains(preset.NativeProfileName))
                    throw new IOException(UiText.Text("CouldNotDeleteNativeProfile"));
                NotifyChanged();
                return true;
            }
            catch (Exception ex) { Fail("Delete preset", ex); return false; }
        }

        public static string? Export(ModPreset preset, string destinationPath)
        {
            try
            {
                string exportPath = Path.GetFullPath(destinationPath);
                // Never replace usersettings.ini with a one-profile exchange file.
                if (string.Equals(exportPath, Path.GetFullPath(SettingsPath), StringComparison.OrdinalIgnoreCase))
                    throw new IOException(UiText.Text("ChooseAStandaloneINIFileNotUsersettingsIni"));
                var draft = PresetIniCodec.Clone(preset);
                PresetIniCodec.Normalize(draft, Installed());
                File.WriteAllText(exportPath, PresetIniCodec.Write(draft));
                return exportPath;
            }
            catch (Exception ex) { Fail("Export preset", ex); return null; }
        }

        public static string GetExportFileName(ModPreset preset)
        {
            string safe = string.Concat(preset.Name.Select(c => char.IsLetterOrDigit(c) || c == '-' || c == '_' ? c : '_'));
            return (string.IsNullOrWhiteSpace(safe) ? "Preset" : safe) + "_modPreset.ini";
        }

        public static PresetImportResult ImportFiles(IEnumerable<string> paths)
        {
            var result = new PresetImportResult();
            var existing = LoadAll();
            foreach (string path in paths)
            {
                try
                {
                    var imported = ReadExchange(path);
                    if (imported.Count == 0) throw new FormatException(UiText.Text("NoNativeOrLegacyModPresetsFound"));
                    foreach (var preset in imported)
                    {
                        preset.NativeProfileName = string.Empty;
                        preset.LegacySource = string.Empty;
                        PresetIniCodec.Normalize(preset, Installed());
                        string baseName = preset.Name;
                        var used = new HashSet<string>(Singleton<FileManager>.Instance.GetLoadOrderProfileNames(), StringComparer.OrdinalIgnoreCase);
                        bool unchanged = false;
                        for (int suffix = 1; used.Contains(preset.Name); suffix++)
                        {
                            var collision = existing.FirstOrDefault(p => string.Equals(p.Name, preset.Name, StringComparison.OrdinalIgnoreCase));
                            if (collision != null && HaveSameMods(collision, preset)) { unchanged = true; break; }
                            preset.Name = ConflictName(baseName, "Imported", suffix);
                        }
                        if (unchanged) { result.SkippedCount++; continue; }
                        if (Save(preset) == null) { result.FailedCount++; continue; }
                        existing.Add(preset); result.ImportedPresets.Add(preset);
                    }
                }
                catch (Exception ex) { result.FailedCount++; Fail("Import preset", ex); }
            }
            return result;
        }

        internal static string UniqueName(string name, List<ModPreset> presets, string suffix)
        {
            var used = new HashSet<string>(Singleton<FileManager>.Instance.GetLoadOrderProfileNames(), StringComparer.OrdinalIgnoreCase);
            used.UnionWith(presets.Select(p => p.Name));
            string candidate = name;
            for (int i = 1; used.Contains(candidate); i++)
                candidate = ConflictName(name, suffix, i);
            return candidate;
        }

        private static string ConflictName(string name, string suffix, int index) =>
            name.Substring(0, Math.Min(name.Length, 95)) + " (" + suffix + (index == 1 ? "" : " " + index) + ")";

        internal static bool HaveSameMods(ModPreset a, ModPreset b)
        {
            bool Same(List<PresetModEntry> x, List<PresetModEntry> y) => x.Count == y.Count &&
                x.OrderBy(m => m.LoadOrder).Zip(y.OrderBy(m => m.LoadOrder), (l, r) =>
                    PresetIniCodec.SameMod(l, r) && l.LoadOrder == r.LoadOrder).All(equal => equal);
            return Same(a.Mods, b.Mods) && Same(a.DisabledMods, b.DisabledMods);
        }
        private static void NotifyChanged()
        { try { ProfilesChanged?.Invoke(); } catch (Exception ex) { Debug.LogWarning("[ModManagerPlus] Profile UI refresh: " + ex.Message); } }
        private static void Fail(string action, Exception ex)
        { LastError = ex.Message; Debug.LogError("[ModManagerPlus] " + action + " failed: " + ex); }
        public static bool EnsureExchangeFolder()
        {
            try { Directory.CreateDirectory(ExchangeFolder); return true; }
            catch (Exception ex) { Fail("Create preset exchange folder", ex); return false; }
        }
    }
}
