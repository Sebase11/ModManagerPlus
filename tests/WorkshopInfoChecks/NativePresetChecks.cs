using ModManagerPlus;

internal static class NativePresetChecks
{
    internal static void Run(Action<bool, string> check)
    {
        void Bad(string ini, string label)
        {
            bool rejected = false;
            try { PresetIniCodec.Read(ini); } catch (FormatException) { rejected = true; }
            check(rejected, label);
        }
        const string native = """
        [Graphics]
        Quality=Ultra
        [LoadOrderProfile_Fleet]
        NumberOfModFiles=3
        Mod1Directory=3380210757,True,3380210757
        Mod1Name=Anchor Chain
        Mod2Directory=LocalFolder,False,0
        Mod2Name=Different display name
        Mod3Directory=3642656500,True,3642656500
        Mod3Name=Nordic Navy
        [LoadOrderProfile_Empty]
        NumberOfModFiles=0
        """;
        var presets = PresetIniCodec.Read(native);
        check(presets.Count == 2, "Multiple native profiles; ignore unrelated settings");
        check(PresetIniCodec.Read("[Other]\nKey=1\nKey=2\n[Other]\nKey=3\n" + native).Count == 2,
            "Unrelated repeated settings do not break native profile import");
        check(PresetIniCodec.Read(native + "\n[LoadOrderProfile_Broken\nNumberOfModFiles=999\n" +
            "Key=1\nKey=2\n").Count == 2, "Malformed multiline profile name does not corrupt preceding valid profiles");
        var fleet = presets[0];
        check(fleet.Mods.Count == 2 && fleet.DisabledMods.Count == 1, "Preserve native enabled/disabled state");
        check(fleet.Mods[1].LoadOrder == 3 && fleet.DisabledMods[0].LoadOrder == 2, "Disabled rows retain load-order gaps");
        check(fleet.DisabledMods[0].DirectoryName == "LocalFolder" && fleet.DisabledMods[0].Name == "Different display name",
            "Local folder identity is separate from translated display name");
        check(fleet.NativeProfileName == "Fleet" && fleet.FilePath == "native-profile:Fleet", "Native profile UI identity");
        string exported = PresetIniCodec.Write(fleet);
        check(exported.Contains("[LoadOrderProfile_Fleet]") && exported.Contains("Mod2Directory=LocalFolder,False,0"), "Native exchange INI matches game format");
        check(!exported.Contains("Quality=") && !exported.Contains("[Graphics]"), "Export only profile, never unrelated user settings");
        var roundtrip = PresetIniCodec.Read(exported)[0];
        check(roundtrip.Mods[1].SteamId == 3642656500 && roundtrip.DisabledMods.Count == 1, "Native export/import round trip");
        check(PresetIniCodec.Read(PresetIniCodec.Write(presets[1]))[0].Mods.Count == 0, "Empty native profile round trip");
        Bad(native.Replace("NumberOfModFiles=3", "NumberOfModFiles=-1"), "Reject negative profile count");
        Bad(native.Replace("NumberOfModFiles=3", "NumberOfModFiles=10001"), "Reject oversized profile count");
        Bad(native.Replace("LocalFolder,False,0", "../outside,False,0"), "Reject unsafe local folder");
        Bad(native.Replace("LocalFolder,False,0", "LocalFolder,perhaps,0"), "Reject malformed enabled flag");
        Bad(native.Replace("3642656500,True,3642656500", "3642656500,True,abc"), "Reject invalid Steam ID");
        Bad(native.Replace("3642656500,True,3642656500", "3380210757,True,3380210757"), "Reject duplicate mod IDs");
        Bad(native.Replace("Mod2Directory=LocalFolder,False,0", "Mod1Directory=LocalFolder,False,0"), "Reject duplicate INI keys");
        Bad("[LoadOrderProfile_Name]\nNumberOfModFiles=1", "Reject missing mod rows");
        check(!PresetIniCodec.ValidName("broken]\n[Injected") && !PresetIniCodec.ValidName(new string('a', 121)), "Reject injected/oversized profile names");
        check(PresetIniCodec.ValidName("Fleet α (1)"), "Unicode and ordinary punctuation in profile names");
        const string legacy = """
        [Preset]
        Name=Legacy Fleet
        NumberOfMods=2
        [Mod1]
        IsSteam=True
        SteamId=3642656500
        Name=Nordic Navy
        LoadOrder=4
        [Mod2]
        IsSteam=False
        SteamId=0
        Name=Different display name
        LoadOrder=2
        """;
        var old = PresetIniCodec.Read(legacy)[0];
        check(old.NativeProfileName == "" && old.Mods[0].LoadOrder == 4, "Legacy INI accepted without premature native identity");
        var installed = new[] {
            new PresetModEntry { IsSteam = true, SteamId = 100, DirectoryName = "100", Name = "Disabled Workshop", LoadOrder = 1 },
            new PresetModEntry { DirectoryName = "LocalFolder", Name = "Different display name", LoadOrder = 2 },
            new PresetModEntry { IsSteam = true, SteamId = 200, DirectoryName = "200", Name = "Other", LoadOrder = 3 },
            new PresetModEntry { IsSteam = true, SteamId = 3642656500, DirectoryName = "3642656500", Name = "Nordic Navy", LoadOrder = 4 } };
        PresetIniCodec.Normalize(old, installed);
        check(old.Mods[0].DirectoryName == "LocalFolder" && old.Mods[0].LoadOrder == 2, "Resolve legacy local display name to native folder");
        check(old.Mods[1].LoadOrder == 4 && old.DisabledMods.Count == 2, "Migration fills disabled slots without changing installed state");
        check(PresetIniCodec.Read(PresetIniCodec.Write(old))[0].Mods.Count == 2, "Legacy converts to native exchange format");
        check(installed[0].LoadOrder == 1 && installed[1].DirectoryName == "LocalFolder", "Normalization does not mutate installed snapshot");
        var missing = new ModPreset { Name = "Missing", Mods = new() {
            new PresetModEntry { IsSteam = true, SteamId = 900, Name = "Missing workshop mod", LoadOrder = 50 } } };
        PresetIniCodec.Normalize(missing, installed.Take(1));
        check(missing.Mods[0].DirectoryName == "900" && missing.Mods[0].LoadOrder == 2, "Missing Workshop identity preserved; out-of-range order clamped");
        check(PresetIniCodec.Read(PresetIniCodec.Write(missing))[0].Mods[0].SteamId == 900, "Missing Workshop dependency survives export/import");
        var copy = PresetIniCodec.Clone(fleet); copy.Mods[0].Name = "Changed";
        check(fleet.Mods[0].Name == "Anchor Chain", "Draft edits cannot mutate original preset");
        check(PresetIniCodec.SameMod(new() { DirectoryName = "LocalFolder", Name = "Renamed" }, fleet.DisabledMods[0]), "Local match uses folder even after display-name change");
        var empty = new ModPreset { Name = "Disable all" };
        PresetIniCodec.Normalize(empty, installed);
        check(empty.Mods.Count == 0 && empty.DisabledMods.Count == 4, "Empty preset preserves disabled order");
        var rng = new Random(31);
        for (int iteration = 0; iteration < 100; iteration++)
        {
            var p = new ModPreset { Name = "Fuzz" };
            for (int i = 0; i < 20; i++)
                p.Mods.Add(new() { IsSteam = true, SteamId = (ulong)(1000 + i), Name = "Workshop", LoadOrder = rng.Next(1, 100) });
            PresetIniCodec.Normalize(p, Array.Empty<PresetModEntry>());
            var back = PresetIniCodec.Read(PresetIniCodec.Write(p))[0];
            check(back.Mods.Select(m => m.LoadOrder).SequenceEqual(Enumerable.Range(1, 20)), "Collision/gap normalization round trip " + iteration);
        }
    }
}
