using System.Collections.Generic;

namespace ModManagerPlus
{
    public sealed class ModPreset
    {
        public string Name { get; set; } = "Unnamed Preset";
        // Stable UI identity, not an individual file for native profiles.
        public string FilePath { get; set; } = string.Empty;
        public string NativeProfileName { get; set; } = string.Empty;
        public string LegacySource { get; set; } = string.Empty;
        public List<PresetModEntry> Mods { get; set; } = new List<PresetModEntry>();
        public List<PresetModEntry> DisabledMods { get; set; } = new List<PresetModEntry>();
    }

    public sealed class PresetModEntry
    {
        public bool IsSteam { get; set; }
        public ulong SteamId { get; set; }
        public string Name { get; set; } = string.Empty;
        public string DirectoryName { get; set; } = string.Empty;
        public int LoadOrder { get; set; }
    }

    public sealed class PresetImportResult
    {
        public List<ModPreset> ImportedPresets { get; } = new List<ModPreset>();
        public int SkippedCount { get; set; }
        public int FailedCount { get; set; }
    }
}
