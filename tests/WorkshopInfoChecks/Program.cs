using ModManagerPlus;
using System.Diagnostics;

int assertions = 0;
void Check(bool condition, string label)
{
    assertions++;
    if (!condition) throw new InvalidOperationException(label);
}
Check(LoadOrderInput.TryPosition("12", 60, out int position) && position == 12, "Inline load order accepts complete number");
Check(LoadOrderInput.TryPosition(" 2 ", 60, out position) && position == 2, "Pasted whitespace around number");
Check(LoadOrderInput.TryPosition("0", 60, out position) && position == 1, "Zero position clamps to first editable mod");
Check(LoadOrderInput.TryPosition("-10", 60, out position) && position == 1, "Negative position cannot displace protected directories");
Check(LoadOrderInput.TryPosition("999", 12, out position) && position == 12, "Position beyond installed count clamps to last mod");
Check(!LoadOrderInput.TryPosition("", 60, out _) && !LoadOrderInput.TryPosition(null, 60, out _), "Empty edit is rejected");
Check(!LoadOrderInput.TryPosition("abc", 60, out _) && !LoadOrderInput.TryPosition("1.5", 60, out _), "Noninteger edits are rejected");
Check(!LoadOrderInput.TryPosition("2147483648", 60, out _), "Overflow cannot reorder a mod");
Check(!LoadOrderInput.TryPosition("1", 0, out _) && !LoadOrderInput.TryPosition("1", -1, out _), "No editable entries cannot be reordered");
Check(LoadOrderInput.TryPosition("1", 1, out position) && position == 1, "Single editable mod remains first");
var selection = new CompactModSelection<string>();
string[] rows = ["A", "B", "C", "D", "E"];
selection.Click(rows, "B", control: false, shift: false);
Check(selection.Count == 1 && selection.Primary == "B", "Plain click selects one details row");
selection.Click(rows, "D", control: true, shift: false);
Check(selection.Count == 2 && selection.Contains("B") && selection.Primary == "D", "Ctrl-click adds a noncontiguous row");
selection.Click(rows, "D", control: true, shift: false);
Check(selection.Count == 1 && selection.Primary == "B" && !selection.Contains("D"), "Ctrl-click removes selected row and shows a remaining row");
selection.Click(rows, "A", control: false, shift: false);
selection.Click(rows, "D", control: false, shift: true);
Check(selection.Count == 4 && rows.Take(4).All(selection.Contains), "Shift selects inclusive visible range");
selection.Click(rows, "B", control: false, shift: true);
Check(selection.Count == 2 && selection.Contains("A") && selection.Contains("B"), "Repeated Shift uses original anchor and can shrink range");
selection.Click(rows, "E", control: false, shift: false);
selection.Click(rows, "C", control: false, shift: true);
Check(selection.Count == 3 && rows.Skip(2).All(selection.Contains), "Backwards Shift range");
selection.Click(rows, "B", control: false, shift: false);
selection.Click(rows, "D", control: true, shift: false);
selection.Click(rows, "E", control: true, shift: true);
Check(selection.Count == 3 && selection.Contains("B") && selection.Contains("D") && selection.Contains("E"), "Ctrl+Shift adds a range");
selection.KeepVisible(["E", "D", "C", "B", "A"]);
Check(selection.Count == 3 && selection.Primary == "E", "Reordering preserves selection by mod identity");
selection.KeepVisible(["A", "B", "C"]);
Check(selection.Count == 1 && selection.Primary == "B", "Filtered-out selections cannot be affected by bulk actions");
selection.Click(["A", "B", "C"], "E", control: true, shift: false);
Check(selection.Count == 1 && selection.Primary == "B", "Hidden item cannot be selected");
selection.Click(["A", "B", "C"], "C", control: false, shift: true);
Check(selection.Count == 2 && selection.Contains("B") && selection.Contains("C"), "Hidden anchor falls back to visible primary");
selection.KeepVisible([]);
Check(selection.Count == 0 && selection.Primary == null, "Empty results clear selection and details");
selection.Click(rows, "D", control: false, shift: true);
Check(selection.Count == 1 && selection.Primary == "D", "Shift without anchor selects only clicked row");
selection.Click(rows, "D", control: true, shift: false);
Check(selection.Count == 0 && selection.Primary == null, "Ctrl-click can deselect the last row");
selection.Click(rows, "B", control: false, shift: false);
selection.Click(rows, "D", control: true, shift: false);
Check(!selection.ContextClick(rows, "B") && selection.Count == 2 && selection.Primary == "D",
    "Right-click inside selection preserves the batch and details row");
Check(!selection.ContextClick(rows, "hidden") && selection.Count == 2, "A stale context menu cannot change selection");
Check(selection.ContextClick(rows, "C") && selection.Count == 1 && selection.Primary == "C",
    "Right-click outside selection uses the clicked row only");
Check(ViewModeIcons.ReadPath(list: false).Count(c => c == 'M') == 4, "Embedded grid SVG has four tiles");
Check(ViewModeIcons.ReadPath(list: true).Count(c => c == 'M') == 6, "Embedded list SVG has three markers and three lines");
var nested = SteamBbCode.Parse("[h1]Title[/h1]\n[b]Bold [i]italic[/i][/b]");
Check(nested.Children[0].Tag == "h1", "Heading parsed");
Check(nested.Children[2].Children[1].Tag == "i", "Nested inline format");
Check(nested.PlainText() == "Title\nBold italic", "Text preserved");
Check(SteamBbCode.Parse("[B]x[/b]").Children[0].Tag == "b", "Case insensitive tags");
Check(SteamBbCode.Parse("[noparse][b]raw[/b][/noparse]").PlainText() == "[b]raw[/b]", "No-parse contents");
Check(SteamBbCode.Parse("[code]x[y][/code]").Children[0].Value == "x[y]", "Code contents preserved");
Check(SteamBbCode.Parse("[noparse]unclosed [b]").PlainText() == "unclosed [b]", "Unclosed no-parse");
Check(SteamBbCode.Parse("<Grid/> [unknown]literal[/unknown]").PlainText() == "<Grid/> [unknown]literal[/unknown]", "Unknown markup stays literal");
Check(SteamBbCode.Parse("[b]unclosed").PlainText() == "unclosed", "Unclosed known tag");
Check(SteamBbCode.Parse("plain [").PlainText() == "plain [", "Trailing bracket");
var list = SteamBbCode.Parse("[list][*]one[*][b]two[/b][/list]").Children[0];
Check(list.Children.Count == 2 && list.Children.All(n => n.Tag == "*"), "Implicit list item closure");
Check(list.Children[1].PlainText() == "two", "Formatted list item");
var table = SteamBbCode.Parse("[table][tr][th]Name[/th][td]Value[/td][/tr][/table]");
Check(table.Children[0].Children[0].Children.Count == 2, "Table rows and cells");
var link = SteamBbCode.Parse("[url=https://steamcommunity.com]Steam[/url]").Children[0];
Check(link.Value == "https://steamcommunity.com" && link.PlainText() == "Steam", "Link target separated from label");
Check(SteamBbCode.Parse("[img]https://cdn.steamusercontent.com/test.png[/img]").Children[0].Tag == "img", "Image tag");
Check(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img]https://cdn.steamusercontent.com/test.png[/img]").Children[0]) ==
    "https://cdn.steamusercontent.com/test.png", "Description image body URL");
Check(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img=https://i.imgur.com/test.png][/img]").Children[0]) ==
    "https://i.imgur.com/test.png", "Description image attribute URL");
Check(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img=\"https://cdn.steamusercontent.com/test.png?a=1&amp;b=2\"][/img]").Children[0]) ==
    "https://cdn.steamusercontent.com/test.png?a=1&b=2", "Quoted attribute URL and HTML entities");
Check(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img] https://i.imgur.com/test.png?a=1&amp;b=2 [/img]").Children[0]) ==
    "https://i.imgur.com/test.png?a=1&b=2", "Body URL and HTML entities");
Check(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img=320x200]https://i.imgur.com/test.png[/img]").Children[0]) ==
    "https://i.imgur.com/test.png", "Body URL takes precedence over size-like attribute");
Check(!WorkshopLinks.TryImageUrl(DescriptionMedia.ImageUrl(SteamBbCode.Parse("[img=https://127.0.0.1/private][/img]").Children[0]), out _),
    "Attribute image cannot bypass image URL policy");
Check(DescriptionMedia.NearViewport(true, 0f, 228f, 400f), "Visible reserved frame loads without a decoded Image Source");
Check(DescriptionMedia.NearViewport(true, 500f, 228f, 400f), "Prefetch frame approaching viewport");
Check(!DescriptionMedia.NearViewport(true, 800f, 228f, 400f), "Distant description frame remains lazy");
Check(!DescriptionMedia.NearViewport(false, 0f, 228f, 400f), "Closed spoiler does not download media");
Check(!DescriptionMedia.NearViewport(true, -500f, 228f, 400f), "Far-offscreen image can be released");
Check(!DescriptionMedia.NearViewport(true, 0f, 0f, 400f), "Wait for frame layout");
Check(!DescriptionMedia.NearViewport(true, float.NaN, 228f, 400f), "Invalid frame coordinate");
Check(!DescriptionMedia.NearViewport(true, 0f, 228f, 0f), "Wait for viewport layout");
Check(DescriptionMedia.TransitionProgress(0f, 0.18f) == 0f, "Gallery transition starts transparent");
Check(Math.Abs(DescriptionMedia.TransitionProgress(0.09f, 0.18f) - 0.5f) < 0.0001f, "Gallery smoothstep midpoint");
Check(DescriptionMedia.TransitionProgress(0.18f, 0.18f) == 1f, "Gallery transition completes");
Check(DescriptionMedia.TransitionProgress(1f, 0.18f) == 1f, "Delayed animation frame clamps to completion");
Check(DescriptionMedia.TransitionProgress(-1f, 0.18f) == 0f, "Animation progress never goes negative");
Check(DescriptionMedia.TransitionProgress(0f, 0f) == 1f, "Invalid duration cannot stall transition");
Check(Math.Abs(DescriptionMedia.GalleryHeight(930f) - 436.8f) < 0.001f, "Gallery panel reserves window-based height");
Check(DescriptionMedia.GalleryHeight(700f) < DescriptionMedia.GalleryHeight(930f), "Panel adapts only to window size");
Check(DescriptionMedia.GalleryHeight(100f) == 120f, "Gallery minimum height");
Check(Math.Abs(DescriptionMedia.GalleryHeight(756f, embedded: true) - 446.22f) < 0.001f,
    "List View reserves a larger gallery at the reference pane height");
Check(DescriptionMedia.GalleryHeight(756f, embedded: true) > DescriptionMedia.GalleryHeight(756f),
    "Only the embedded gallery uses the larger height budget");
Check(CompactViewLayout.MetadataWidth(350f) == 144f, "Compact details preserve usable metadata width");
Check(CompactViewLayout.MetadataWidth(600f) == 180f, "Metadata adapts to the details pane instead of image aspect ratio");
Check(CompactViewLayout.MetadataWidth(1400f) == 268f, "Wide details pane leaves extra width for gallery and description");
Check(CompactViewLayout.MetadataWidth(float.NaN) == 196f && CompactViewLayout.MetadataWidth(0f) == 196f,
    "Details layout has a safe width before its first measure");
Check(DescriptionMedia.GalleryHeight(float.NaN) == DescriptionMedia.GalleryHeight(930f) &&
    DescriptionMedia.GalleryHeight(float.PositiveInfinity) == DescriptionMedia.GalleryHeight(930f), "Invalid window size uses safe fallback");
Check(UiImagePixels.Premultiply(240, 0) == 0, "Transparent hidden RGB removed");
Check(UiImagePixels.Premultiply(240, 255) == 240, "Opaque image colour unchanged");
Check(UiImagePixels.Premultiply(240, 128) == 120, "Semi-transparent RGB scales by alpha");
Check(UiImagePixels.Premultiply(0, 128) == 0, "Transparent black stays black");
bool alphaCorrect = true;
for (int alpha = 0; alpha <= 255; alpha++)
    for (int channel = 0; channel <= 255; channel++)
    {
        byte actual = UiImagePixels.Premultiply((byte)channel, (byte)alpha);
        alphaCorrect &= actual <= alpha && actual <= channel &&
            actual == (byte)Math.Round(channel * alpha / 255d, MidpointRounding.AwayFromZero);
    }
Check(alphaCorrect, "All 65,536 channel/opacity combinations match rounded premultiplication");
Check(SteamBbCode.Parse("[spoiler][b]hidden[/b][/spoiler]").Children[0].Children[0].Tag == "b", "Spoiler subtree preserved");
Check(SteamBbCode.Parse("a[hr][/hr]b").PlainText() == "ab", "Horizontal rule close ignored");
Check(SteamBbCode.Parse(null).Children.Count == 0, "Null description");
Check(SteamBbCode.Parse("a\r\nb\rc").PlainText() == "a\nb\nc", "Newlines normalized");
Check(WorkshopLinks.TryWebUrl("steamcommunity.com", out var safe) && safe == "https://steamcommunity.com/", "Scheme-less Steam link");
Check(!WorkshopLinks.TryWebUrl("file:///C:/example/test.ini", out _), "Reject filesystem URI");
Check(!WorkshopLinks.TryWebUrl("javascript://example.com/run", out _), "Reject executable URI");
Check(!WorkshopLinks.TryWebUrl("https://127.0.0.1/test", out _), "Reject IP address");
Check(!WorkshopLinks.TryWebUrl("https://localhost/test", out _), "Reject localhost");
Check(!WorkshopLinks.TryWebUrl("https://user:password@example.com", out _), "Reject credentials");
Check(WorkshopLinks.TryImageUrl("http://steamuserimages-a.akamaihd.net/ugc/123/test/", out safe) && safe.StartsWith("https://"), "Steam CDN upgraded to HTTPS");
Check(WorkshopLinks.TryImageUrl("https://images.steamusercontent.com/test.png", out _), "Steam image subdomain");
Check(!WorkshopLinks.TryImageUrl("https://steamusercontent.com.attacker.example/test.png", out _), "Reject suffix spoof");
Check(!WorkshopLinks.TryImageUrl("https://notsteamusercontent.com/test.png", out _), "Reject prefix spoof");
Check(!WorkshopLinks.TryImageUrl("https://example.com/test.png", out _), "No third-party automatic image fetch");
Check(WorkshopLinks.TryImageUrl("http://i.imgur.com/test.jpg", out safe) && safe == "https://i.imgur.com/test.jpg", "Allow direct Imgur images over HTTPS");
Check(!WorkshopLinks.TryImageUrl("https://i.imgur.com.attacker.example/test.jpg", out _), "Reject Imgur suffix spoof");
Check(!WorkshopLinks.TryImageUrl("https://imgur.com/a/album", out _), "Do not fetch album HTML as an image");
string[] additionalHosts = { "i.ibb.co", "image.ibb.co", "i.postimg.cc", "cdn.discordapp.com",
    "media.discordapp.net", "images2.imgbox.com", "thumbs2.imgbox.com", "live.staticflickr.com", "upload.wikimedia.org" };
foreach (string host in additionalHosts)
{
    Check(WorkshopLinks.TryImageUrl("http://" + host + "/test.png?a=1&b=2", out safe) &&
        safe == "https://" + host + "/test.png?a=1&b=2", "HTTPS upgrade and query preserved: " + host);
    Check(WorkshopLinks.TryImageUrl("https://" + host.ToUpperInvariant() + "/test.jpg", out _), "Case-insensitive CDN: " + host);
    Check(!WorkshopLinks.TryImageUrl("https://" + host + ".attacker.example/test.png", out _), "Suffix spoof rejected: " + host);
    Check(!WorkshopLinks.TryImageUrl("https://attacker." + host + "/test.png", out _), "Untrusted child host rejected: " + host);
}
Check(!WorkshopLinks.TryImageUrl("https://i.ibb.co:8443/test.png", out _), "Reject nonstandard CDN ports");
Check(!WorkshopLinks.TryImageUrl("https://user:password@i.ibb.co/test.png", out _), "Reject CDN URL credentials");
Check(!WorkshopLinks.TryImageUrl("https://ibb.co/viewer", out _) &&
    !WorkshopLinks.TryImageUrl("https://postimg.cc/gallery", out _), "Viewer pages are not direct image hosts");
Check(!WorkshopLinks.TryImageUrl("https://127.0.0.1/image.png", out _) &&
    !WorkshopLinks.TryImageUrl("https://[::1]/image.png", out _), "Redirect validation still rejects local addresses");
Check(WorkshopDependencyIds.Normalize(new ulong[] { 0, 11, 22, 11, 33, 0, 22 }, 33).SequenceEqual(new ulong[] { 11, 22 }),
    "Dependency IDs exclude zero/root and deduplicate in declared order");
Check(WorkshopDependencyIds.Normalize(Array.Empty<ulong>()).Count == 0, "No dependencies is empty");
var boundedDependencies = WorkshopDependencyIds.Normalize(Enumerable.Range(1, 1000).Select(i => (ulong)i));
Check(boundedDependencies.Count == WorkshopDependencyIds.Limit && boundedDependencies[^1] == 256,
    "Untrusted dependency list is bounded");
Check(WorkshopDependencyState.Get(false, true, false, false) == WorkshopDependencyInstallation.Missing,
    "Known not-installed dependency is missing, not installed merely because subscribed");
Check(WorkshopDependencyState.Get(false, true, true, false) == WorkshopDependencyInstallation.Installed,
    "Installed Steam item need not be enabled");
Check(WorkshopDependencyState.Get(true, true, false, false) == WorkshopDependencyInstallation.Installed,
    "Native detected directory counts as installed");
Check(WorkshopDependencyState.Get(false, true, true, true) == WorkshopDependencyInstallation.UpdateAvailable,
    "Installed but outdated dependency keeps installed status");
Check(WorkshopDependencyState.Get(false, true, false, true) == WorkshopDependencyInstallation.Missing,
    "NeedsUpdate alone does not prove installation");
Check(WorkshopDependencyState.Get(false, false, false, false) == WorkshopDependencyInstallation.Unknown,
    "Offline item is unknown, not assumed missing");
Check(WorkshopDependencyState.Get(true, false, false, false) == WorkshopDependencyInstallation.Installed,
    "Offline detected installation still recognised");
Check(WorkshopDependencyState.Get(false, false, true, true) == WorkshopDependencyInstallation.Unknown,
    "Unknown Steam state cannot report stale installed/update flags");
Check(WorkshopDependencyState.Get(true, false, false, true) == WorkshopDependencyInstallation.Installed,
    "Offline detection ignores unverified update flag");
byte[] png = new byte[24];
new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 }.CopyTo(png, 0);
new byte[] { 73, 72, 68, 82 }.CopyTo(png, 12);
png[18] = 4; png[22] = 3;
Check(WorkshopImageHeader.TryGetSize(png, out int width, out int height) && width == 1024 && height == 768, "PNG header dimensions");
Check(!WorkshopImageHeader.TryGetSize(png.Take(20).ToArray(), out _, out _), "Truncated PNG");
byte[] jpg = { 255, 216, 255, 224, 0, 4, 0, 0, 255, 192, 0, 7, 8, 3, 0, 4, 0 };
Check(WorkshopImageHeader.TryGetSize(jpg, out width, out height) && width == 1024 && height == 768, "JPEG frame dimensions");
Check(!WorkshopImageHeader.TryGetSize(jpg.Take(14).ToArray(), out _, out _), "Truncated JPEG segment");
Check(!WorkshopImageHeader.TryGetSize(new byte[] { 0, 1, 2 }, out _, out _), "Unknown format");
var timer = Stopwatch.StartNew();
var invalid = SteamBbCode.Parse(new string('[', 64000));
Check(invalid.PlainText() == new string('[', 64000), "Malformed bracket text preserved");
Check(timer.Elapsed < TimeSpan.FromSeconds(2), "Malformed input remains bounded");
var deep = SteamBbCode.Parse(string.Concat(Enumerable.Repeat("[b]", 3000)) + "x");
Check(deep.PlainText().EndsWith("x"), "Deep input preserves final text");
var huge = SteamBbCode.Parse(new string('a', 100000));
Check(huge.PlainText().Length < 65000 && huge.PlainText().Contains("truncated"), "Huge description bounded");
var random = new Random(17);
for (int iteration = 0; iteration < 1000; iteration++)
{
    var text = new string(Enumerable.Range(0, random.Next(200)).Select(_ => "[]/b=xyz\n"[random.Next(9)]).ToArray());
    _ = SteamBbCode.Parse(text).PlainText();
}
string peopleHtml = """
<div class="friendBlock" data-miniprofile="999"><div class="friendBlockContent">Commenter<br></div></div>
<div class="rightDetailsBlock"><div class="creatorsBlock">
<div class="friendBlock persona offline" data-miniprofile="101">
  <div class="playerAvatar"><img src="https://avatars.fastly.steamstatic.com/a_medium.jpg"></div>
  <div class="friendBlockContent">Example Author<br><span>Offline</span></div>
</div>
<div data-miniprofile='102' class='friendBlock persona online'>
  <div class='friendBlockContent'>Alice &amp; Bob<br/>Online</div>
</div>
<div class="friendBlock" data-miniprofile="102"><div class="friendBlockContent">Duplicate<br></div></div>
<div class="friendBlock" data-miniprofile="4294967296"><div class="friendBlockContent">Invalid ID<br></div></div>
</div></div><div class="friendBlock" data-miniprofile="888"><div class="friendBlockContent">Commenter 2<br></div></div>
""";
Check(WorkshopContributors.TryParse(peopleHtml, out var people), "Created by section found");
Check(people.Count == 2, "Exclude outside commenters, duplicates, invalid accounts");
Check(people[0].SteamId == 76561197960265829, "Convert account ID to Steam ID");
Check(people[0].AvatarUrl == "https://avatars.fastly.steamstatic.com/a_medium.jpg", "Public Workshop avatar URL preserved");
Check(people[1].AvatarUrl == string.Empty, "Missing avatar does not fabricate a URL");
Check(people[1].Name == "Alice & Bob", "Decode contributor name entities");
Check(!WorkshopContributors.TryParse("<div>Private or unavailable item</div>", out _), "No invented contributors");
Check(!WorkshopContributors.TryParse("<div class='creatorsBlock'><div>Unclosed", out _), "Truncated creator section");
Check(!WorkshopContributors.TryParse("<div>Private item</div>", out _, out string contributorError) &&
    contributorError.Contains("Created by"), "Missing creator section gives a specific error");
Check(!WorkshopContributors.TryParse(new string('x', 2 * 1024 * 1024 + 1), out _, out contributorError) &&
    contributorError.Contains("2 MiB"), "Oversized contributor page rejected");
Check(!WorkshopContributors.TryParse(peopleHtml.Replace("creatorsBlock", "not-creatorsBlock"), out _),
    "Creator class must match a complete class token");
Check(WorkshopContributors.TryParse("<div data-panel='{&quot;flow-children&quot;:&quot;column&quot;}' class='other creatorsBlock extra'>" +
    "<div class='friendBlock persona online' data-miniprofile='103'><div class='friendBlockContent'>Example Creator<br>Online</div></div></div>",
    out var creators, out contributorError) && creators.Count == 1 && creators[0].SteamId == 76561197960265831 &&
    contributorError == string.Empty, "Creator markup with extra attributes and account ID");
timer.Restart();
Check(WorkshopContributors.TryParse(string.Concat(Enumerable.Repeat("<div class='unrelated'>ignore</div>", 6000)) + peopleHtml, out _),
    "Contributor scan survives many preceding non-creator elements");
Check(timer.Elapsed < TimeSpan.FromSeconds(2), "Large creator scan remains bounded");
Check(WorkshopAvatarPixels.FlipRows(new byte[] { 1, 2, 3, 4, 5, 6 }, 2).SequenceEqual(new byte[] { 5, 6, 3, 4, 1, 2 }), "Avatar row orientation");
Check(WorkshopAvatarPixels.FlipRows(new byte[] { 1, 2 }, 2).SequenceEqual(new byte[] { 1, 2 }), "Single avatar row unchanged");
bool invalidStride = false;
try { WorkshopAvatarPixels.FlipRows(new byte[] { 1, 2, 3 }, 2); }
catch (ArgumentException) { invalidStride = true; }
Check(invalidStride, "Invalid avatar stride rejected");
Check(WorkshopImageSizing.TryTarget(3840, 2160, 1024 * 1024, out width, out height), "Large description image resized, not rejected");
Check((long)width * height <= 1024 * 1024 && Math.Abs((double)width / height - 3840d / 2160) < 0.01, "Resized image fits budget and preserves aspect ratio");
Check(WorkshopImageSizing.TryTarget(64, 64, 128 * 128, out width, out height) && width == 64 && height == 64, "Avatar not unnecessarily resized");
Check(!WorkshopImageSizing.TryTarget(16384, 16384, 1024 * 1024, out _, out _), "Unsafe decompression dimensions rejected");
Check(!WorkshopImageSizing.TryTarget(0, 20, 1024, out _, out _), "Invalid source dimensions rejected");
Check(WorkshopImageSizing.ShouldRetry(429, false) && WorkshopImageSizing.ShouldRetry(503, false) && WorkshopImageSizing.ShouldRetry(0, true), "Retry transient failures");
Check(!WorkshopImageSizing.ShouldRetry(404, false) && !WorkshopImageSizing.ShouldRetry(403, false), "Permanent failures not retried automatically");
var cache = new WorkshopMediaCache(6);
cache.Put("one", new byte[] { 1, 2 }); cache.Put("two", new byte[] { 3, 4 }); cache.Put("three", new byte[] { 5, 6 });
Check(cache.Count == 3 && cache.Bytes == 6, "Cache byte accounting");
_ = cache.Get("one"); cache.Put("four", new byte[] { 7, 8 });
Check(cache.Get("two") == null && cache.Get("one") != null, "Evict least recently used item");
cache.Put("one", new byte[] { 9 });
Check(cache.Bytes == 5 && cache.Get("one")![0] == 9, "Replacement byte accounting");
cache.Put("huge", new byte[7]);
Check(cache.Bytes <= 6 && cache.Get("huge") == null, "Oversized entry cannot exceed cache budget");
cache.Remove("one"); Check(cache.Bytes == 4, "Cache removal accounting");
var none = new WorkshopMediaCache(0); none.Put("x", new byte[] { 1 }); Check(none.Count == 0, "Zero cache budget");
PhaseOneChecks.Run(Check);
SteamQueryChecks.Run(Check);
DownloadChecks.Run(Check);
NativePresetChecks.Run(Check);
Console.WriteLine($"PASS: {assertions} checks, plus 1,000 malformed-input fuzz cases.");
if (args.Length == 2 && args[0] == "--native-check")
{
    var native = PresetIniCodec.Read(File.ReadAllText(args[1]));
    Console.WriteLine("READ-ONLY NATIVE CHECK: " + native.Count + " profiles.");
    foreach (var preset in native)
    {
        if (string.IsNullOrEmpty(preset.NativeProfileName)) PresetIniCodec.Normalize(preset, Array.Empty<PresetModEntry>());
        Check(PresetIniCodec.Read(PresetIniCodec.Write(preset)).Count == 1, "Native file round trip");
        Console.WriteLine(preset.Name + ": " + preset.Mods.Count + " enabled, " + preset.DisabledMods.Count + " disabled");
    }
}
if (args.Length is 2 or 3 && args[0] == "--live" && ulong.TryParse(args[1], out ulong workshopId))
{
    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    string html = await client.GetStringAsync("https://steamcommunity.com/sharedfiles/filedetails/?id=" + workshopId + "&l=english");
    Check(WorkshopContributors.TryParse(html, out var livePeople), "Live Steam contributor parsing");
    Check(livePeople.Count > 0, "At least one Workshop creator present");
    if (args.Length == 3)
        Check(ulong.TryParse(args[2], out var ownerId) && livePeople.Any(p => p.SteamId == ownerId), "Expected Workshop owner present");
    Check(livePeople.All(p => WorkshopLinks.TryImageUrl(p.AvatarUrl, out _)), "Live Workshop avatar URLs pass the trusted-host policy");
    Console.WriteLine("LIVE PASS: " + livePeople.Count + " people in Created by (owner + contributors). Names: " +
        string.Join(", ", livePeople.Select(p => p.Name)));
    var descriptionImage = System.Text.RegularExpressions.Regex.Match(html, @"https://i\.imgur\.com/[A-Za-z0-9]+\.(?:png|jpg|jpeg)",
        System.Text.RegularExpressions.RegexOptions.IgnoreCase);
    foreach (string url in new[] { livePeople[0].AvatarUrl, descriptionImage.Success ? descriptionImage.Value : string.Empty })
    {
        if (string.IsNullOrEmpty(url)) continue;
        Check(WorkshopLinks.TryImageUrl(url, out string mediaUrl), "Live media host accepted");
        using var response = await client.GetAsync(mediaUrl, HttpCompletionOption.ResponseHeadersRead);
        response.EnsureSuccessStatusCode();
        using var stream = await response.Content.ReadAsStreamAsync();
        using var bytes = new MemoryStream();
        byte[] buffer = new byte[8192]; int count;
        while ((count = await stream.ReadAsync(buffer)) > 0)
        {
            if (bytes.Length + count > 12 * 1024 * 1024) throw new InvalidOperationException("Live media exceeds download limit.");
            bytes.Write(buffer, 0, count);
        }
        Check(WorkshopImageHeader.TryGetSize(bytes.ToArray(), out int mediaWidth, out int mediaHeight), "Live media format decoded by header parser");
        Check(WorkshopImageSizing.TryTarget(mediaWidth, mediaHeight, 1024 * 1024, out _, out _), "Live media has safe resize dimensions");
        Console.WriteLine("LIVE MEDIA PASS: " + new Uri(mediaUrl).Host + " " + mediaWidth + "x" + mediaHeight);
    }
}
