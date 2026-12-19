using ModManagerPlus;
using SeaPower;
using UnityEngine;
using System.Collections.ObjectModel;

string temporaryParent = Path.Combine(Path.GetTempPath(), "ModManagerPlusNativePresetChecks");
string root = Path.Combine(temporaryParent, Guid.NewGuid().ToString("N"));
string legacyFolder = Path.Combine(AppContext.BaseDirectory, "mod_presets");
string legacyFile = Path.Combine(legacyFolder, Guid.NewGuid().ToString("N") + "_modPreset.ini");
Directory.CreateDirectory(root);
Application.persistentDataPath = root;
int checks = 0, changed = 0;
void Check(bool value, string label) { checks++; if (!value) throw new InvalidOperationException(label); }
try
{
    string configPath = Path.Combine(root, "mm+_config.ini");
    Check(ModConfig.Open(root, create: false) == null && !File.Exists(configPath), "Reading absent config has no side effect");
    var options = ModConfig.Open(root, create: true)!;
    Check(File.Exists(configPath) && !options.readValue("config", "listView", false), "First write creates the mod's own INI with grid default");
    options.writeValue("config", "alwaysEnabled", true);
    options.writeValue("config", "autoIgnoreCompatibilityWarnings", true);
    options.saveFile();
    options = ModConfig.Open(root, create: true)!;
    options.writeValue("config", "listView", true);
    options.saveFile();
    options = ModConfig.Open(root, create: false)!;
    Check(options.readValue("config", "listView", false), "List preference survives reopening the config");
    Check(options.readValue("config", "alwaysEnabled", false) && options.readValue("config", "autoIgnoreCompatibilityWarnings", false),
        "Saving the view does not overwrite existing options");
    options.writeValue("config", "listView", false);
    options.saveFile();
    Check(!ModConfig.Open(root, create: false)!.readValue("config", "listView", true), "Grid preference round trip");
    string settings = Path.Combine(root, "usersettings.ini");
    File.WriteAllText(settings, "[Graphics]\nQuality=Ultra\n[LoadOrder]\nNumberOfModFiles=0\n" +
        "[LoadOrderProfile_Existing]\nNumberOfModFiles=1\nMod1Directory=100,True,100\n");
    string original = File.ReadAllText(settings);
    var baseDir = new SearchDirectory { Name = "Base", DirectoryInfo = new DirectoryInfo(Path.Combine(root, "original")), IsEnabled = false, IsChecked = true };
    var userDir = new SearchDirectory { Name = "User Data", DirectoryInfo = new DirectoryInfo(Path.Combine(root, "user")), IsEnabled = false, IsChecked = true };
    var a = new SearchDirectory { Name = "Workshop A", DirectoryInfo = new DirectoryInfo(Path.Combine(root, "100")), IsSteam = true, steamId = 100, IsChecked = true };
    var b = new SearchDirectory { Name = "Display name", DirectoryInfo = new DirectoryInfo(Path.Combine(root, "local-folder")), IsChecked = false };
    var fm = Singleton<FileManager>.Instance;
    fm.Directories.AddRange(new[] { userDir, a, b, baseDir });
    fm.specialDirectories.AddRange(new[] { userDir.DirectoryInfo, baseDir.DirectoryInfo });
    var rows = new ObservableCollection<SearchDirectory>(fm.Directories);
    var order = new LoadOrderService(rows);
    var catalog = new ModCatalog(rows);
    catalog.Rebuild();
    var cached = catalog.Entries[a];
    cached.ResolvedThumbnail = new Noesis.ImageSource();
    cached.SteamTags.Add("Ship");
    var filter = new ModFilter { NameQuery = "WORKSHOP", RequiredTags = ["ship"] };
    Check(order.Positions().Count == 2 && order.Position(userDir) == 0 && order.Position(baseDir) == 0,
        "User Data and Base Game have no editable slot");
    Check(!order.TryMove(userDir, 2, out _) && !order.TryMove(baseDir, 1, out _),
        "Protected rows cannot be moved");
    int collectionEvents = 0;
    rows.CollectionChanged += (_, _) => { collectionEvents++; catalog.Rebuild(); };
    Check(order.TryMove(a, 1, out bool moved) && !moved && collectionEvents == 0,
        "Editing the current position leaves the collection alone");
    Check(order.TryMove(a, 999, out moved) && moved && rows.SequenceEqual([userDir, b, a, baseDir]) &&
        order.Positions()[a] == 2, "Move to last editable position with an oversized number");
    catalog.Prune();
    Check(ReferenceEquals(catalog.Visible(filter).Single(), cached) && cached.ResolvedThumbnail != null,
        "Remove/insert notifications preserve thumbnail, tags and filtered entry identity");
    Check(order.TryMove(a, 0, out moved) && moved && rows.SequenceEqual(fm.Directories),
        "Move back to the first editable position");
    rows.Remove(a);
    catalog.Prune();
    rows.Insert(1, a);
    Check(!catalog.IsCurrent(cached) && catalog.Entries[a].ResolvedThumbnail == null, "Reject stale thumbnail callbacks");
    catalog.Clear();
    Check(catalog.Entries.Count == 0, "Catalog clears on menu detach");
    PresetManager.CurrentDirectories = () => fm.Directories;
    PresetManager.ProfilesChanged = () => changed++;
    Check(PresetManager.LoadAll().Single().Name == "Existing", "Native profile listing");
    var profile = new ModPreset { Name = "Fleet", Mods = new() { new() { IsSteam = true, SteamId = 100, Name = "Workshop A", LoadOrder = 1 } } };
    Check(PresetManager.Save(profile) == "native-profile:Fleet", "Save to native profile store");
    Check(File.ReadAllText(settings).Contains("[LoadOrderProfile_Fleet]"), "Native profile in usersettings.ini");
    Check(File.ReadAllText(settings).Contains("Quality=Ultra") && File.ReadAllText(settings).Contains("[LoadOrder]"), "Unrelated settings preserved");
    Check(File.ReadAllText(settings + ".ModManagerPlus-presets.bak") == original, "Pre-migration settings backup");
    Check(profile.DisabledMods.Count == 1 && profile.DisabledMods[0].DirectoryName == "local-folder", "Save includes disabled mod order, not protected directories");
    Check(userDir.IsChecked && baseDir.IsChecked && a.IsChecked && !b.IsChecked && fm.Directories[1] == a, "Saving does not alter current selection or order");
    var batch = PresetIniCodec.Clone(profile);
    Check(PresetManager.SetModEnabled(batch, a, 1, false) && PresetManager.SetModEnabled(batch, b, 2, true), "Stage mixed native profile states");
    Check(!PresetManager.SetModEnabled(batch, a, 1, false) && !PresetManager.SetModEnabled(batch, b, 2, true), "Repeating batch edits is a no-op");
    Check(!PresetManager.SetModEnabled(batch, userDir, 1, false) && !PresetManager.SetModEnabled(batch, baseDir, 1, false), "Protected directories not staged");
    var batchRead = PresetIniCodec.Read(PresetIniCodec.Write(batch)).Single();
    Check(batchRead.Mods.Single().DirectoryName == "local-folder" && batchRead.Mods[0].LoadOrder == 2 &&
        batchRead.DisabledMods.Single().SteamId == 100 && batchRead.DisabledMods[0].LoadOrder == 1,
        "Batch edits preserve native identities and order without duplicate rows");
    Check(a.IsChecked && !b.IsChecked && profile.Mods.Single().SteamId == 100, "Staging does not mutate live checkboxes or original profile");
    string beforeToggle = File.ReadAllText(settings);
    int beforeNotifications = changed;
    var downloaded = new SearchDirectory { Name = "Dependency", DirectoryInfo = new DirectoryInfo(Path.Combine(root, "555")),
        IsSteam = true, steamId = 555 };
    IniHandler.FailNextSave = true;
    Check(!ModActivationService.TryApply(rows, profile, [b], true, [downloaded]) &&
        !rows.Contains(downloaded) && !b.IsChecked && !downloaded.IsChecked && profile.Mods.Count == 1,
        "A failed save rolls back both current and newly discovered dependencies");
    Check(ModActivationService.TryApply(rows, null, [b], true, [downloaded, userDir]) &&
        rows.SequenceEqual([userDir, a, b, downloaded, baseDir]) && b.IsChecked && downloaded.IsChecked,
        "New Workshop dependencies are added ahead of Base Game, without protected duplicates");
    Check(ModActivationService.TryApply(rows, null, [userDir, b, baseDir], false, null) &&
        userDir.IsChecked && baseDir.IsChecked && !b.IsChecked && a.IsChecked && File.ReadAllText(settings) == beforeToggle,
        "A live-only multi-select edit skips both protected rows and the preset store");
    IniHandler.FailNextSave = true;
    Check(!PresetManager.TrySetModsEnabled(profile, [(a, 1)], false), "Unverified single-checkbox save reports failure");
    Check(a.IsChecked && profile.Mods.Single().SteamId == 100 && File.ReadAllText(settings) == beforeToggle &&
        changed == beforeNotifications, "Rejected single edit leaves live state, disk and active profile unchanged");
    Check(PresetManager.TrySetModsEnabled(profile, [(b, 2)], true) && b.IsChecked &&
        PresetManager.LoadAll().Single(p => p.Name == "Fleet").Mods.Count == 2, "Single toggle updates active native profile");
    IniHandler.FailNextSave = true;
    Check(!PresetManager.TrySetModsEnabled(profile, [(a, 1), (b, 2)], false) && a.IsChecked && b.IsChecked &&
        profile.Mods.Count == 2, "Failed bulk write applies no partial changes");
    Check(PresetManager.TrySetModsEnabled(profile, [(a, 1), (b, 2), (userDir, 0), (baseDir, 0)], false) &&
        changed == beforeNotifications + 2 && !a.IsChecked && !b.IsChecked && userDir.IsChecked && baseDir.IsChecked,
        "Bulk edit writes once and skips protected rows");
    Check(PresetManager.TrySetModsEnabled(profile, [(a, 1)], true) && a.IsChecked && !b.IsChecked, "Restore single checked entry");
    Check(PresetManager.TrySetModsEnabled(null, [(b, 2)], true) && b.IsChecked &&
        PresetManager.TrySetModsEnabled(null, [(b, 2)], false) && !b.IsChecked && changed == beforeNotifications + 3,
        "No active preset means no disk writes");
    var gap = PresetIniCodec.Clone(profile);
    gap.DisabledMods.Single().LoadOrder = 3;
    gap.Mods.Add(new PresetModEntry { IsSteam = true, SteamId = 777, DirectoryName = "777", Name = "Missing", LoadOrder = 2 });
    Check(!PresetManager.ApplyInstalledOrder(gap, [a, b]), "Compressed installed positions don't trigger a rewrite");
    Check(PresetManager.ApplyInstalledOrder(gap, [b, a]) && gap.Mods.Single(m => m.SteamId == 777).LoadOrder == 2 &&
        gap.Mods.Single(m => m.SteamId == 100).LoadOrder == 3 && gap.DisabledMods.Single().LoadOrder == 1,
        "Reorder including a disabled mod preserves the missing Workshop slot");
    Check(PresetManager.SetModEnabled(gap, a, 2, false) && gap.DisabledMods.Single(m => m.SteamId == 100).LoadOrder == 3,
        "Toggling after a missing slot does not collapse the gap");
    string export = Path.Combine(root, "export.ini");
    Check(PresetManager.Export(profile, export) == export, "Export succeeds");
    string exchange = File.ReadAllText(export);
    Check(exchange.Contains("[LoadOrderProfile_Fleet]") && !exchange.Contains("[Graphics]"), "Export contains only profile");
    Check(PresetManager.Export(profile, settings) == null && File.ReadAllText(settings).Contains("[Graphics]"), "Prevent export over native user settings");
    var identical = PresetManager.ImportFiles(new[] { export });
    Check(identical.SkippedCount == 1 && identical.ImportedPresets.Count == 0, "Skip unchanged import");
    File.WriteAllText(export, exchange.Replace("100,True,100", "900,True,900"));
    var conflict = PresetManager.ImportFiles(new[] { export });
    Check(conflict.ImportedPresets.Single().Name == "Fleet (Imported)", "Conflict gets new name");
    Check(PresetManager.LoadAll().Single(p => p.Name == "Fleet").Mods[0].SteamId == 100, "Import never overwrites existing profile");
    var again = PresetManager.ImportFiles(new[] { export });
    Check(again.SkippedCount == 1 && again.ImportedPresets.Count == 0, "Repeated conflicting import also skips unchanged renamed copy");
    File.WriteAllText(export, "[LoadOrderProfile_Bad]\nNumberOfModFiles=1\nMod1Directory=../bad,True,0\n");
    Check(PresetManager.ImportFiles(new[] { export }).FailedCount == 1, "Reject malformed import");
    profile.Name = "Existing";
    Check(PresetManager.Save(profile) == null && PresetManager.LoadAll().Any(p => p.Name == "Fleet"), "Rename collision rejected without data loss");
    profile.Name = "Renamed";
    Check(PresetManager.Save(profile) == "native-profile:Renamed", "Rename profile");
    Check(!fm.GetLoadOrderProfileNames().Contains("Fleet") && fm.GetLoadOrderProfileNames().Contains("Renamed"), "Rename removes old native section after replacement");
    Check(fm.DeleteCalls == 1, "Rename uses native deletion API");
    Directory.CreateDirectory(legacyFolder);
    File.WriteAllText(legacyFile, "[Preset]\nName=Existing\nNumberOfMods=1\n[Mod1]\nIsSteam=True\nSteamId=300\nName=Missing\nLoadOrder=50\n");
    var migrated = PresetManager.LoadAll().Single(p => p.Name == "Existing (Legacy)");
    Check(migrated.Mods[0].SteamId == 300 && migrated.Mods[0].DirectoryName == "300", "Migration preserves missing Workshop mod IDs");
    Check(File.Exists(legacyFile), "Legacy originals retained");
    Check(PresetManager.LoadAll().Count(p => p.Name == "Existing (Legacy)") == 1, "Migration is idempotent");
    Check(PresetManager.Delete(migrated), "Delete migrated native profile");
    Check(!PresetManager.LoadAll().Any(p => p.Name.StartsWith("Existing (Legacy)")), "Deleted migrated preset does not reappear");
    Check(PresetManager.Delete(profile) && fm.DeleteCalls == 3, "Delete uses native API");
    Check(changed >= 5, "Native profile UI gets change notifications");
    string beforeFailure = File.ReadAllText(settings);
    IniHandler.FailNextSave = true;
    var broken = new ModPreset { Name = "Disk failure" };
    Check(PresetManager.Save(broken) == null && broken.NativeProfileName == "", "Silent native serializer failure is detected");
    Check(File.ReadAllText(settings) == beforeFailure, "Failed save does not report a nonexistent profile");
    var first = new ModPreset { Name = "Multi One" };
    var second = new ModPreset { Name = "Multi Two", Mods = new() { new() { IsSteam = true, SteamId = 777, DirectoryName = "777", Name = "Missing", LoadOrder = 1 } } };
    File.WriteAllText(export, PresetIniCodec.Write(first) + "\n" + PresetIniCodec.Write(second));
    var multi = PresetManager.ImportFiles(new[] { export });
    Check(multi.ImportedPresets.Count == 2 && multi.FailedCount == 0, "Import INI containing multiple native profiles");
    Check(File.ReadAllText(settings + ".ModManagerPlus-presets.bak") == original, "Later writes do not replace session backup");
    Console.WriteLine("PASS: " + checks + " native preset adapter lifecycle checks (fake game API, isolated files).");
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex);
    Environment.ExitCode = 1;
}
finally
{
    if (File.Exists(legacyFile)) File.Delete(legacyFile);
    string resolved = Path.GetFullPath(root);
    if (!resolved.StartsWith(Path.GetFullPath(temporaryParent) + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
        throw new InvalidOperationException("Unsafe test cleanup path.");
    Directory.Delete(resolved, recursive: true);
}
