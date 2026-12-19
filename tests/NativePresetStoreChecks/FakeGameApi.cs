// Test-only API stand-ins. Exercise the adapter's disk and lifecycle logic without
// booting Unity or writing to the real game's user settings. Not an engine test.
using ModManagerPlus;

namespace Noesis { public class ImageSource { } }

namespace UnityEngine
{
    public static class Application { public static string persistentDataPath = ""; }
    public static class Debug
    {
        public static void Log(string text) => Console.WriteLine(text);
        public static void LogWarning(string text) => Console.WriteLine(text);
        public static void LogError(string text) => Console.WriteLine(text);
    }
}
namespace SeaPower
{
    public sealed class Singleton<T> where T : new() { public static T Instance { get; } = new T(); }
    public sealed class SearchDirectory
    {
        public bool IsEnabled = true, IsSteam, IsChecked;
        public ulong steamId;
        public string Name = "";
        public DirectoryInfo DirectoryInfo = null!;
    }
    public sealed class FileManager
    {
        public List<SearchDirectory> Directories = new();
        public List<DirectoryInfo> specialDirectories = new();
        public int DeleteCalls;
        public List<string> GetLoadOrderProfileNames() => Utils.openPersistentIniFile("", "usersettings.ini").Names
            .Where(s => s.StartsWith(PresetIniCodec.Prefix, StringComparison.Ordinal)).Select(s => s[PresetIniCodec.Prefix.Length..]).ToList();
        public void DeleteLoadOrderProfile(string name)
        {
            DeleteCalls++;
            var ini = Utils.openPersistentIniFile("", "usersettings.ini");
            ini.RemoveSection(PresetIniCodec.Prefix + name); ini.saveFile(overwrite: true);
        }
    }
    public static class Utils
    {
        public static IniHandler openPersistentIniFile(string root, string name, bool logErrors = true, bool useCaching = true) =>
            new IniHandler(Path.Combine(UnityEngine.Application.persistentDataPath, root, name));
    }
    public sealed class IniHandler
    {
        public static bool FailNextSave;
        private string _path = "";
        private readonly Dictionary<string, Dictionary<string, string>> _sections = new(StringComparer.OrdinalIgnoreCase);
        public IEnumerable<string> Names => _sections.Keys;
        public IniHandler() { }
        public IniHandler(string path) => open(path);
        public void open(string path, bool useCaching = true, bool forceDisk = false)
        {
            _path = path;
            _sections.Clear();
            Dictionary<string, string>? section = null;
            if (!File.Exists(path)) return;
            foreach (string raw in File.ReadLines(path))
            {
                string line = raw.Trim();
                if (line.StartsWith("[") && line.EndsWith("]"))
                { section = new(StringComparer.OrdinalIgnoreCase); _sections[line[1..^1]] = section; }
                else if (section != null && line.IndexOf('=') is int pos && pos > 0)
                    section[line[..pos].Trim()] = line[(pos + 1)..].Trim();
            }
        }
        public bool doesSectionExist(string name) => _sections.ContainsKey(name);
        public void RemoveSection(string name) => _sections.Remove(name);
        public string readValue(string section, string key, string fallback, bool performLogging = true) =>
            _sections.TryGetValue(section, out var values) && values.TryGetValue(key, out var value) ? value : fallback;
        public int readValue(string section, string key, int fallback, bool performLogging = true) =>
            int.TryParse(readValue(section, key, ""), out var value) ? value : fallback;
        public bool readValue(string section, string key, bool fallback, bool performLogging = true) =>
            bool.TryParse(readValue(section, key, ""), out var value) ? value : fallback;
        public void writeValue(string section, string key, string value)
        {
            if (!_sections.TryGetValue(section, out var values)) _sections[section] = values = new(StringComparer.OrdinalIgnoreCase);
            values[key] = value;
        }
        public void writeValue(string section, string key, bool value) => writeValue(section, key, value.ToString());
        public void saveFile(bool overwrite = false)
        {
            if (FailNextSave) { FailNextSave = false; return; }
            File.WriteAllText(_path,
                string.Join("\n", _sections.Select(s => "[" + s.Key + "]\n" + string.Join("\n", s.Value.Select(v => v.Key + "=" + v.Value)))));
        }
    }
}
