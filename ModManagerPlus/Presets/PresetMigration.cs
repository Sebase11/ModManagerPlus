using SeaPower;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using UnityEngine;
using static ModManagerPlus.PresetManager;

namespace ModManagerPlus
{
    internal static class PresetMigration
    {
        internal const string Section = "ModManagerPlusPresetMigrations";
        internal static string Key(string path)
        {
            using var hash = SHA256.Create();
            return "Migrated_" + BitConverter.ToString(hash.ComputeHash(Encoding.UTF8.GetBytes(Path.GetFullPath(path).ToUpperInvariant()))).Replace("-", "");
        }

        internal static void ImportLegacyProfiles(string modFolder, List<ModPreset> presets)
        {
            var migrationIni = OpenSettings();
            string legacyFolder = Path.Combine(modFolder, "mod_presets");
            if (Directory.Exists(legacyFolder))
                foreach (string file in Directory.GetFiles(legacyFolder, "*_modPreset.ini"))
                {
                    if (migrationIni.readValue(Section, Key(file), false, performLogging: false)) continue;
                    if (presets.Any(p => string.Equals(p.LegacySource, Path.GetFullPath(file), StringComparison.OrdinalIgnoreCase))) continue;
                    try
                    {
                        ModPreset? legacy = Read(file);
                        if (legacy == null) continue;
                        legacy.NativeProfileName = string.Empty;
                        legacy.LegacySource = Path.GetFullPath(file);
                        PresetIniCodec.Normalize(legacy, Installed());
                        // Leave a pre-existing identical native profile and the legacy file untouched.
                        if (presets.Any(p => p.Name == legacy.Name && HaveSameMods(p, legacy)))
                        {
                            BackupSettings();
                            var markerIni = OpenSettings();
                            markerIni.writeValue(Section, Key(file), true);
                            markerIni.saveFile();
                            continue;
                        }
                        legacy.Name = UniqueName(legacy.Name, presets, "Legacy");
                        if (Save(legacy) != null) presets.Add(legacy);
                    }
                    catch (Exception ex) { Debug.LogWarning("[ModManagerPlus] Legacy preset migration failed: " + file + " — " + ex.Message); }
                }
        }
    }
}
