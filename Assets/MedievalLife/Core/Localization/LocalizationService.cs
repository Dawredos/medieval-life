using System;
using System.Collections.Generic;

namespace MedievalLife.Core.Localization
{
    /// <summary>
    /// Lightweight localization service prioritizing Bahasa Indonesia (LanguageCode.Id)
    /// with optional English fallback. Safe for Android 4 GB RAM target (single static-like table).
    /// </summary>
    public sealed class LocalizationService : ILocalizationService
    {
        private readonly Dictionary<string, string> _idTable;
        private readonly Dictionary<string, string> _enTable;

        private LanguageCode _currentLanguage = LanguageCode.Id;
        public LanguageCode CurrentLanguage
        {
            get { return _currentLanguage; }
            set { _currentLanguage = value; }
        }

        public LocalizationService()
        {
            _idTable = MedievalLifeStringsId.CreateTable();
            _enTable = MedievalLifeStringsEn.CreateTable();
        }

        public void RegisterOverride(LanguageCode language, string key, string value)
        {
            if (string.IsNullOrEmpty(key) || value == null)
            {
                return;
            }

            Dictionary<string, string> target = language == LanguageCode.Id ? _idTable : _enTable;
            target[key] = value;
        }

        public string Get(string key)
        {
            return Get(key, CurrentLanguage);
        }

        public string Get(string key, LanguageCode language)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            Dictionary<string, string> primary = language == LanguageCode.Id ? _idTable : _enTable;
            string localized;
            if (primary.TryGetValue(key, out localized))
            {
                return localized;
            }

            // Always fall back to Indonesian first, then English, then raw key.
            string idFallback;
            if (language != LanguageCode.Id && _idTable.TryGetValue(key, out idFallback))
            {
                return idFallback;
            }

            string enFallback;
            if (language != LanguageCode.En && _enTable.TryGetValue(key, out enFallback))
            {
                return enFallback;
            }

            return key;
        }

        public string Format(string key, params object[] args)
        {
            return Format(key, CurrentLanguage, args);
        }

        public string Format(string key, LanguageCode language, params object[] args)
        {
            string template = Get(key, language);
            if (args == null || args.Length == 0)
            {
                return template;
            }

            try
            {
                return string.Format(template, args);
            }
            catch (FormatException)
            {
                return template;
            }
        }
    }
}
