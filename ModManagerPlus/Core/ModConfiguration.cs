using SeaPower;
using System;
using System.IO;
using UnityEngine;

namespace ModManagerPlus
{
    internal static class ModConfiguration
    {
        internal static bool PreferListView { get; set; }

        internal static void Load()
        {
            try
            {
                IniHandler? iniHandler = OpenOptions(create: false);
                if (iniHandler == null) return;

                ModManagerPlus.alwaysActive = iniHandler.readValue("config", "alwaysEnabled", false, true);
                ModManagerPlus.autoIgnoreCompatibilityWarnings = iniHandler.readValue(
                    "config",
                    "autoIgnoreCompatibilityWarnings",
                    false,
                    true);
                PreferListView = iniHandler.readValue("config", "listView", false, performLogging: false);
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[ModManagerPlus] Could not load options: " + ex.Message);
            }
        }

        // Bind options to the running copy, whether local or Workshop-installed.
        private static IniHandler? OpenOptions(bool create) =>
            ModConfig.Open(Path.GetDirectoryName(typeof(ModManagerPlus).Assembly.Location), create);

        internal static void SaveOption(string key, bool value)
        {
            try
            {
                IniHandler? iniHandler = OpenOptions(create: true);
                if (iniHandler == null) return;
                iniHandler.writeValue("config", key, value);
                iniHandler.saveFile();
                if (OpenOptions(create: false)?.readValue("config", key, !value, performLogging: false) != value)
                    Debug.LogError($"[ModManagerPlus] Could not verify saved option '{key}'.");
            }
            catch (Exception ex)
            {
                Debug.LogError($"[ModManagerPlus] Failed to save option '{key}': {ex}");
            }
        }
    }
}
