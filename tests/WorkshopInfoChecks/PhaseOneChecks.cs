using System.Collections.ObjectModel;
using ModManagerPlus;

internal static class PhaseOneChecks
{
    private static class FakeKeel
    {
        public static string? Source { get; set; }
        public static string? SourceOf(System.Reflection.Assembly plugin) =>
            plugin == typeof(PhaseOneChecks).Assembly ? Source : null;
    }

    public static void Run(Action<bool, string> check)
    {
        var changes = new LoadOrderChanges<string>();
        changes.Reset(["A", "B", "C"]);
        check(!changes.Record(["A", "B", "C"]), "Refresh unchanged order");
        check(!changes.Record(["A", "C"]) && !changes.Record(["A", "D", "C"]), "Removal or discovery alone is not a reorder");
        check(changes.Record(["C", "D", "A"]) && !changes.Record(["C", "D", "A"]), "One settled reorder, one save");
        changes.Reset(["A", "D", "C"]);
        check(!changes.Record(["A", "D", "C"]), "Applied profile becomes the baseline");

        static bool Editable(string row) => row != "User" && row != "Base";
        var all = new ObservableCollection<string>(["User", "A", "X", "B", "Y", "C", "Base"]);
        string[] visible = ["User", "A", "B", "C", "Base"];
        int events = 0;
        all.CollectionChanged += (_, _) => events++;
        var single = new VisibleDrop<string>(["C"], "C", Editable);
        check(!single.CanMove && !single.Apply(all, ["C"], 0), "A single result cannot jump to the top");
        check(!new VisibleDrop<string>(visible, "User", Editable).CanMove, "Protected source cannot move");
        var up = new VisibleDrop<string>(visible, "C", Editable);
        check(up.TargetCell(0) == 1 && up.TargetCell(99) == 3, "Clamp ghost at protected ends");
        check(!up.Apply(all, visible, 3) && !up.Apply(all, visible, 0), "Same and protected cells are not destinations");
        check(!up.Apply(all, ["User", "A", "C", "Base"], 1) && events == 0, "Stale filter never mutates collection");
        check(up.Apply(all, visible, 1) && all.SequenceEqual(["User", "C", "X", "A", "Y", "B", "Base"]), "Filtered drag up keeps hidden slots");
        string[] after = ["User", "C", "A", "B", "Base"];
        check(new VisibleDrop<string>(after, "C", Editable).Apply(all, after, 3) &&
            all.SequenceEqual(["User", "A", "X", "B", "Y", "C", "Base"]), "Filtered drag down keeps hidden slots");
        var direct = new VisibleDrop<string>(all, "B", Editable);
        check(direct.Apply(all, all, direct.TargetCell(2)) && all.IndexOf("B") == 2, "Dropping 3 on 2 means position 2");
        check(!up.Apply(all, ["User", "B", "A", "C", "Base"], 1), "Stale order cannot be committed");

        string root = Path.Combine(Path.GetTempPath(), "MMPlus-" + Guid.NewGuid().ToString("N"));
        string local = Path.Combine(root, "local", "ModManagerPlus");
        string steam = Path.Combine(root, "OtherLibrary", "941");
        string[] roots = [local, root, steam];
        string? Owner(string path) => ModLocationResolver.FindOwner(path, roots, x => x);
        var plugin = typeof(PhaseOneChecks).Assembly;
        check(ModLocationResolver.ResolvePluginPath(plugin, null) == plugin.Location, "No Keel API: ordinary DLL path");
        check(ModLocationResolver.ResolvePluginPath(plugin, typeof(FakeKeel)) == plugin.Location, "Unmodified Keel DLL");
        FakeKeel.Source = Path.Combine(steam, "ModManagerPlus.dll");
        check(Owner(ModLocationResolver.ResolvePluginPath(plugin, typeof(FakeKeel))) == steam, "Keel prepared copy uses published Workshop folder");
        FakeKeel.Source = "relative.dll";
        check(ModLocationResolver.ResolvePluginPath(plugin, typeof(FakeKeel)) == plugin.Location, "Reject relative prepared paths");
        FakeKeel.Source = null;
        check(Owner(Path.Combine(steam, "bin", "plugin.dll")) == steam, "Nested Workshop assembly under arbitrary library");
        check(Owner(Path.Combine(local, "plugins", "..", "mm.dll")) == local, "Canonical local path chooses most specific owner");
        check(Owner(Path.Combine(local + "Extra", "plugin.dll")) == root, "Folder boundary, not a string prefix");
        check(Owner("relative.dll") == null && Owner(Path.Combine(root + "-other", "plugin.dll")) == null, "Unknown owner fails closed");
        check(ModLocationResolver.EnabledRow("MM, true,0", "mm", 0) && ModLocationResolver.EnabledRow("mm,TRUE", "MM", 0), "Local and legacy activation");
        check(ModLocationResolver.EnabledRow("renamed,True,941", "941", 941), "Workshop identity by ID");
        check(!ModLocationResolver.EnabledRow("941,True,0", "941", 941) &&
              !ModLocationResolver.EnabledRow("941,True,941", "941", 0) &&
              !ModLocationResolver.EnabledRow("941,True,940", "941", 941), "Same-name local and Workshop copies stay separate");
        check(!ModLocationResolver.EnabledRow("MM,False,0", "MM", 0) && !ModLocationResolver.EnabledRow("MM,true,bad", "MM", 0), "Disabled or malformed rows");
        check(!ModLocationResolver.EnabledRow("MM,True,", "MM", 0) && !ModLocationResolver.EnabledRow(",True,941", "941", 941),
            "Malformed identities cannot activate the wrong installation");

        check(ThumbnailStorage.PixelLimit(10) == 256 * 256 && ThumbnailStorage.PixelLimit(1000) * 4000L <= 48 * 1024 * 1024,
            "Decoded thumbnail budget scales down for large libraries");
        string file = Path.Combine(root, "123.png");
        try
        {
            DateTime now = DateTime.UtcNow;
            check(ThumbnailStorage.Read(file, 0, now).Data == null, "No permanent negative cache");
            ThumbnailStorage.Write(file, [1, 2]);
            File.SetLastWriteTimeUtc(file, now.AddMinutes(-5));
            check(ThumbnailStorage.Read(file, 0, now).Fresh, "Reuse recent disk cache");
            check(!ThumbnailStorage.Read(file, (uint)new DateTimeOffset(now).ToUnixTimeSeconds(), now).Fresh, "Updated Workshop item expires disk preview");
            var stale = ThumbnailStorage.Read(file, 0, now.AddDays(2));
            check(!stale.Fresh && stale.Data!.Length == 2, "A stale preview remains available offline");
            ThumbnailStorage.Write(file, [3]);
            ThumbnailStorage.Write(file, []);
            check(File.ReadAllBytes(file).Single() == 3 && Directory.GetFiles(root).Length == 1, "Successful refresh replaces, failed refresh preserves, no temporary file");
        }
        finally
        {
            if (File.Exists(file)) File.Delete(file);
            if (Directory.Exists(root)) Directory.Delete(root);
        }
    }
}
