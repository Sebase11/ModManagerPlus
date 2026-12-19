// Test-only stand-ins: verify native adapter calls without Unity or real game settings.
namespace Noesis { public class ImageSource { } }
namespace SeaPower
{
    public sealed class SearchDirectory { public string Name = ""; }
    public sealed class Singleton<T> where T : new() { public static T Instance = new T(); }
    public sealed class LanguageResourceHandler
    {
        public Dictionary<string, string>? LanguageDictionary;
        public event EventHandler? LanguageChanged;
        public int GetTextCalls;
        public int MainThread = Environment.CurrentManagedThreadId;
        public string getText(string section, string key, bool logError = true)
        {
            if (Environment.CurrentManagedThreadId != MainThread) throw new Exception("Native lookup used outside UI thread");
            GetTextCalls++;
            return LanguageDictionary![(section + key).ToLower()].Replace("\\n", "\n").Replace("\\r", "\r");
        }
        public void ChangeLanguage(Dictionary<string, string>? values)
        {
            LanguageDictionary = values;
            LanguageChanged?.Invoke(this, EventArgs.Empty);
        }
    }
}
