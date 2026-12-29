namespace MedievalLife.Core.Localization
{
    public interface ILocalizationService
    {
        LanguageCode CurrentLanguage { get; set; }
        string Get(string key);
        string Get(string key, LanguageCode language);
        string Format(string key, params object[] args);
        string Format(string key, LanguageCode language, params object[] args);
    }
}
