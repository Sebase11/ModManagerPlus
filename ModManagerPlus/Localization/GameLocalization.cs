using SeaPower;
using System;
using System.Collections.Generic;

namespace ModManagerPlus
{
    internal static class GameLocalization
    {
        private static LanguageResourceHandler? _handler;

        internal static void Shutdown()
        {
            if (_handler != null) _handler.LanguageChanged -= Refresh;
            _handler = null;
        }

        // Call on the Unity/UI thread. Do not scan StreamingAssets or assume a local mod path.
        public static void Initialize()
        {
            var handler = Singleton<LanguageResourceHandler>.Instance;
            if (handler == null) return;
            if (!ReferenceEquals(_handler, handler))
            {
                if (_handler != null) _handler.LanguageChanged -= Refresh;
                _handler = handler;
                handler.LanguageChanged += Refresh;
            }
            Refresh(null, EventArgs.Empty);
        }

        private static void Refresh(object? sender, EventArgs e)
        {
            var translations = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (_handler?.LanguageDictionary != null)
                foreach (string key in UiText.Keys)
                {
                    // Check existence to avoid MISSING TEXT/UNINITIALISED messages and log spam.
                    if (_handler.LanguageDictionary.TryGetValue((UiText.Section + key).ToLower(), out _))
                        translations[key] = _handler.getText(UiText.Section, key, logError: false);
                }
            UiText.SetTranslations(translations);
        }
    }
}
