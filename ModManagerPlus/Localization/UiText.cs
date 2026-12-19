using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Reflection;

namespace ModManagerPlus
{
    // English is a safety fallback only. GameLocalization supplies the native translations.
    internal static class UiText
    {
        internal const string Section = "ModManagerPlus";
        private static readonly IReadOnlyDictionary<string, string> English = ReadEnglish();
        private static volatile IReadOnlyDictionary<string, string> _translations =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        internal static IEnumerable<string> Keys => English.Keys;

        internal static void SetTranslations(IDictionary<string, string> translations)
        {
            _translations = new Dictionary<string, string>(translations, StringComparer.OrdinalIgnoreCase);
        }

        public static string Text(string key)
        {
            if (_translations.TryGetValue(key, out string? value) && !string.IsNullOrWhiteSpace(value)) return Decode(value!);
            return English.TryGetValue(key, out value) && value != null ? value : key;
        }

        public static string Format(string key, params object?[] arguments)
        {
            try { return string.Format(CultureInfo.CurrentCulture, Text(key), arguments); }
            catch (FormatException)
            {
                // A malformed translation must not break menu creation or download callbacks.
                return English.TryGetValue(key, out string? fallback) && fallback != null
                    ? string.Format(CultureInfo.CurrentCulture, fallback, arguments) : key;
            }
        }

        public static string Tag(string canonicalTag)
        {
            string key = "Tag";
            foreach (char c in canonicalTag)
                if (c >= 'A' && c <= 'Z' || c >= 'a' && c <= 'z' || c >= '0' && c <= '9') key += c;
            return English.ContainsKey(key) ? Text(key) : canonicalTag;
        }

        private static IReadOnlyDictionary<string, string> ReadEnglish()
        {
            using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("ModManagerPlus.Localization.English.ini")
                ?? throw new InvalidOperationException("Embedded English UI localization is missing.");
            using var reader = new StreamReader(stream);
            var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            bool inSection = false;
            string? line;
            while ((line = reader.ReadLine()) != null)
            {
                string trimmed = line.Trim();
                if (trimmed.StartsWith(";") || trimmed.Length == 0) continue;
                if (trimmed.StartsWith("[")) { inSection = trimmed == "[" + Section + "]"; continue; }
                int equals = line.IndexOf('=');
                if (inSection && equals > 0) values.Add(line.Substring(0, equals).Trim(), Decode(line.Substring(equals + 1)));
            }
            return values;
        }

        private static string Decode(string value) => value.Replace("\\n", "\n").Replace("\\r", "\r")
            .Replace("\\u0020", " ").Replace("\\u0023", "#").Replace("\\u003B", ";")
            .Replace("\\u002F", "/").Replace("\\u003D", "=").Replace("\\u005C", "\\");
    }
}
