using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using ModManagerPlus;
using SeaPower;
using System.Globalization;
using System.Text.RegularExpressions;

int checks = 0;
void Check(bool valid, string message) { checks++; if (!valid) throw new Exception(message); }
string directory = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "../../../../../ModManagerPlus"));
string ini = File.ReadAllText(Path.Combine(directory, "language_en/ui.ini"));
var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
bool inSection = false;
// Mirrors the game's line trimming, inline comment separators, and '=' reassembly.
foreach (string raw in ini.Split('\n'))
{
    string line = raw.Trim().Split(new[] { ";", "//", "#" }, StringSplitOptions.None)[0].Trim();
    if (line == "[ModManagerPlus]") { inSection = true; continue; }
    if (line.StartsWith("[")) { inSection = false; continue; }
    int equals = line.IndexOf('=');
    if (!inSection || equals <= 0) continue;
    string key = line.Substring(0, equals).Trim();
    Check(!values.ContainsKey(key), "Duplicate/case-colliding localization key: " + key);
    values.Add(key, string.Join("=", line.Substring(equals + 1).Split('=').Select(v => v.Trim())));
}
Check(values.Count > 350, "English catalogue incomplete");
Check(UiText.Keys.Count() == values.Count, "Embedded and native English catalogue differ");
foreach (string key in UiText.Keys) Check(values.ContainsKey(key), "Missing external English key: " + key);
var english = UiText.Keys.ToDictionary(k => k, UiText.Text, StringComparer.OrdinalIgnoreCase);
Check(!values.ContainsKey("OpenImage") && !english.Values.Any(v => v.Contains("Open Image", StringComparison.OrdinalIgnoreCase)),
    "Removed image-opening action must not remain in the catalogue or error hints");
GameLocalization.Initialize(); // Native handler exists, dictionary not yet initialized.
Check(UiText.Text("Close") == "Close", "Early lookup must use English");
var handler = Singleton<LanguageResourceHandler>.Instance;
handler.ChangeLanguage(values.ToDictionary(p => (UiText.Section + p.Key).ToLower(), p => p.Value));
foreach (var pair in english) Check(UiText.Text(pair.Key) == pair.Value, "Native INI truncates/changes: " + pair.Key);
Check(handler.GetTextCalls == values.Count, "Adapter must use native getText for every available key");
Check(UiText.Format("LoadOrder", 3) == "Load order #3", "Escaped hash");
Check(UiText.Format("ActivatedDependenciesSummary", 2, 1) == "Activated 2 dependencies; 1 newly enabled.", "Escaped semicolon");
Check(UiText.Format("WorkshopRatingVotes", "3.8", "128") == "3.8 / 5 · 128 votes", "Escaped slash");
Check(UiText.Text("SubscribersLoadingVisitorsLoading").Contains('\n'), "Native newline escaping");
Check(UiText.Format("CouldNotBeAdded", 2).StartsWith(' '), "Leading whitespace must survive native trim");
Check(UiText.Text("PresetINIFileFilter") + "\0*.ini\0\0" == "Preset INI files (*.ini)\0*.ini\0\0", "Windows filter delimiters");

var usedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
var sources = Directory.EnumerateFiles(directory, "*.cs", SearchOption.AllDirectories)
    .Where(file => Path.GetRelativePath(directory, file).Split(Path.DirectorySeparatorChar)[0] is not ("bin" or "obj"));
foreach (string file in sources)
{
    var tree = CSharpSyntaxTree.ParseText(File.ReadAllText(file), new CSharpParseOptions(LanguageVersion.Latest));
    Check(!tree.GetDiagnostics().Any(d => d.Severity == DiagnosticSeverity.Error), "Invalid source: " + file);
    foreach (var call in tree.GetRoot().DescendantNodes().OfType<InvocationExpressionSyntax>())
    {
        if (call.Expression.ToString() != "UiText.Text" && call.Expression.ToString() != "UiText.Format") continue;
        var argument = call.ArgumentList.Arguments[0].Expression;
        var keys = argument.DescendantNodesAndSelf().OfType<LiteralExpressionSyntax>()
            .Where(l => l.IsKind(SyntaxKind.StringLiteralExpression)).Select(l => l.Token.ValueText).ToList();
        Check(keys.Count != 0, "Localization call has no inspectable key: " + call);
        foreach (string key in keys)
        {
            usedKeys.Add(key);
            Check(values.ContainsKey(key), "Uncatalogued source key: " + key);
            var indices = Regex.Matches(english[key], @"(?<!\{)\{(\d+)(?:[^}]*)\}(?!\})")
                .Select(m => int.Parse(m.Groups[1].Value)).ToList();
            int argumentCount = call.ArgumentList.Arguments.Count - 1;
            Check(indices.Count == 0 || indices.Max() < argumentCount, "Missing format arguments: " + call);
            Check(call.Expression.ToString() != "UiText.Text" || indices.Count == 0, "Formatted value used as literal: " + key);
            if (call.Expression.ToString() == "UiText.Format")
                _ = string.Format(CultureInfo.InvariantCulture, english[key], Enumerable.Repeat<object>("sample", argumentCount).ToArray());
        }
        // Identifiers, reflection names and control-flow comparisons are not display text.
        Check(!call.Ancestors().Any(n => n is BinaryExpressionSyntax b &&
            (b.IsKind(SyntaxKind.EqualsExpression) || b.IsKind(SyntaxKind.NotEqualsExpression))), "Localized identity comparison: " + call);
    }
}
Check(values.Keys.All(k => usedKeys.Contains(k) || k.StartsWith("Tag")), "Unused catalogue keys: " +
    string.Join(", ", values.Keys.Where(k => !usedKeys.Contains(k) && !k.StartsWith("Tag"))));
Check(!values.ContainsKey("DLLViewer") && values.ContainsKey("DllMod") &&
    !values.ContainsKey("TheGameHasNotDetectedTheAnchorChainFramework"), "Native DLL badge must not require Anchor Chain");

foreach (string code in new[] { "en", "de", "cn", "fr", "es" })
{
    string text = File.ReadAllText(Path.Combine(directory, "language_" + code, "ui.ini"), new System.Text.UTF8Encoding(false, true));
    Check(text.Split('\n')[0].Trim() == "#!extend language_" + code + "/ui.ini", "Native extend target: " + code);
    var translated = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
    bool section = false;
    foreach (string raw in text.Split('\n'))
    {
        string line = raw.Trim().Split(new[] { ";", "//", "#" }, StringSplitOptions.None)[0].Trim();
        if (line.StartsWith("["))
        {
            Check(line == "[ModManagerPlus]", "Translation must not replace native UI sections: " + code);
            section = true; continue;
        }
        int equals = line.IndexOf('=');
        if (!section || equals <= 0) continue;
        string key = line.Substring(0, equals).Trim();
        Check(!translated.ContainsKey(key), "Duplicate translated key: " + code + "/" + key);
        translated.Add(key, string.Join("=", line.Substring(equals + 1).Split('=').Select(v => v.Trim())));
    }
    Check(translated.Count == values.Count && values.Keys.All(translated.ContainsKey), "Complete translation coverage: " + code);
    foreach (var pair in translated)
    {
        Check(pair.Value.Length > 0, "Empty translation: " + code + "/" + pair.Key);
        string[] PlaceholderIds(string value) => Regex.Matches(value, @"(?<!\{)\{(\d+)(?:[^}]*)\}(?!\})")
            .Select(m => m.Groups[1].Value).Order().ToArray();
        Check(PlaceholderIds(pair.Value).SequenceEqual(PlaceholderIds(values[pair.Key])), "Translation placeholder mismatch: " + code + "/" + pair.Key);
        if (values[pair.Key].StartsWith("\\u0020"))
            Check(pair.Value.StartsWith("\\u0020"), "Fragment spacing: " + code + "/" + pair.Key);
    }
    // Model the native extend merge: modifier entries are read before the base.
    // The separate section must leave the game's own Generic.Close untouched.
    var merged = translated.ToDictionary(p => (UiText.Section + p.Key).ToLower(), p => p.Value);
    merged.Add("genericclose", "Native close");
    handler.ChangeLanguage(merged);
    Check(handler.LanguageDictionary!["genericclose"] == "Native close", "Extend must preserve native labels: " + code);
    foreach (var pair in translated)
    {
        string rendered = UiText.Text(pair.Key);
        Check(!rendered.Contains("\\u00"), "INI escape leak: " + code + "/" + pair.Key);
        int arguments = Regex.Matches(pair.Value, @"(?<!\{)\{(\d+)(?:[^}]*)\}(?!\})")
            .Select(m => int.Parse(m.Groups[1].Value) + 1).DefaultIfEmpty(0).Max();
        _ = string.Format(CultureInfo.InvariantCulture, rendered, Enumerable.Repeat<object>("42", arguments).ToArray());
        Check(UiText.Format(pair.Key, Enumerable.Repeat<object>("42", arguments).ToArray()) ==
            string.Format(CultureInfo.InvariantCulture, rendered, Enumerable.Repeat<object>("42", arguments).ToArray()),
            "Translated format falls back unexpectedly: " + code + "/" + pair.Key);
    }
    Check(UiText.Text("Close") == code switch { "de" => "Schließen", "cn" => "关闭", "fr" => "Fermer", "es" => "Cerrar", _ => "Close" },
        "Native locale snapshot: " + code);
    Check(UiText.Tag("Ship") != "TagShip", "Localized filter label available: " + code);
}

Dictionary<string, string> Native(params (string Key, string Value)[] pairs) => pairs.ToDictionary(p => (UiText.Section + p.Key).ToLower(), p => p.Value);
handler.ChangeLanguage(Native(("Close", "Schließen"), ("PresetDetailTitle", "{1} Mods — {0}"), ("TagShip", "Schiff"),
    ("Options", ""), ("DownloadDependencies", "Broken {"), ("GalleryImageFailed", "Fehler {99}")));
Check(UiText.Text("Close") == "Schließen", "Native translation precedence");
Check(UiText.Text("Cancel") == "Cancel", "Missing native key fallback");
Check(UiText.Text("Options") == "Options", "Empty native key fallback");
Check(UiText.Format("PresetDetailTitle", "Fleet", 4) == "4 Mods — Fleet", "Translators can reorder placeholders");
Check(UiText.Format("DownloadDependencies", 2) == "Download 2 dependencies", "Malformed braces fallback");
Check(UiText.Format("GalleryImageFailed", "error") == "error Open Workshop to view it.", "Out-of-range placeholder fallback");
Check(UiText.Tag("Ship") == "Schiff", "Translated tag label");
var tag = new SteamTag { TagValue = "Ship" };
_ = UiText.Tag(tag.TagValue);
Check(tag.TagValue == "Ship", "Translated tag must not change Workshop identity");
var entry = new EnrichedDirectory(new SearchDirectory { Name = "A ship" }) { SteamTags = ["Ship"] };
var filter = new ModFilter { RequiredTags = ["Ship"], NameQuery = "SHIP" };
Check(filter.Apply([entry]).Count() == 1, "Tag and case-insensitive name filtering unchanged");
Check(UiText.Tag("Future tag") == "Future tag", "Unknown canonical tag survives");
int nativeCalls = handler.GetTextCalls;
Check(Task.Run(() => UiText.Text("Close")).GetAwaiter().GetResult() == "Schließen", "Worker uses translation snapshot");
Check(handler.GetTextCalls == nativeCalls, "Worker must not call native API");
var replacement = new LanguageResourceHandler { LanguageDictionary = Native(("Close", "Fermer")) };
Singleton<LanguageResourceHandler>.Instance = replacement;
GameLocalization.Initialize();
Check(UiText.Text("Close") == "Fermer", "New scene handler reattaches");
handler.ChangeLanguage(Native(("Close", "Old handler")));
Check(UiText.Text("Close") == "Fermer", "Old handler unsubscribed");
replacement.ChangeLanguage(null);
Check(UiText.Text("Close") == "Close", "Uninitialized replacement resets to fallback");
GameLocalization.Shutdown();
replacement.ChangeLanguage(Native(("Close", "Fermer")));
Check(UiText.Text("Close") == "Close", "Plugin shutdown releases the game's language event");
GameLocalization.Initialize();
Check(UiText.Text("Close") == "Fermer", "Plugin reload restores translations");
Console.WriteLine($"PASS: {checks} localization/catalogue checks (fake native API; no in-game rendering).");
