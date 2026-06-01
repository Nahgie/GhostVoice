using GhostVoice.Models;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static IReadOnlyList<TtsLanguageOption> SortLanguages(IEnumerable<TtsLanguageOption> source)
    {
        return [.. source
            .Where(language => language.Voices.Count > 0)
            .OrderBy(LanguageSortGroup)
            .ThenBy(LanguagePriorityIndex)
            .ThenBy(language => language.DisplayName, StringComparer.OrdinalIgnoreCase)];
    }

    private static int LanguageSortGroup(TtsLanguageOption language)
    {
        return LanguageFamilyCode(language.Code) switch
        {
            "ko" => 0,
            "ja" => 1,
            "zh" => 2,
            "en" => 3,
            "ru" => 4,
            _ => 10,
        };
    }

    private static int LanguagePriorityIndex(TtsLanguageOption language)
    {
        int index = Array.IndexOf(PriorityLocales, language.Code);
        return index >= 0 ? index : int.MaxValue;
    }

    private static string LanguageFamilyCode(string locale)
    {
        string languageCode = locale
            .Replace('_', '-')
            .Split('-', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?
            .ToLowerInvariant() ?? locale.ToLowerInvariant();

        return languageCode is "yue" or "wuu" ? "zh" : languageCode;
    }

    private static string BuildLanguageDisplayName(string locale) => NormalizeLanguageCode(locale);

    private static string NormalizeLanguageCode(string locale) => locale.Replace('_', '-').Trim();
}
