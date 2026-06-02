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

    private static string BuildLanguageDisplayName(string locale)
    {
        string normalizedLocale = NormalizeLanguageCode(locale);
        string[] localeParts = SplitLocaleParts(normalizedLocale);
        if (localeParts.Length == 0)
            return normalizedLocale;

        string languageCode = localeParts[0].ToLowerInvariant();
        string languageName = LanguageDisplayNames.GetValueOrDefault(languageCode, languageCode);
        if (localeParts.Length == 1)
            return $"{languageName} ({normalizedLocale})";

        string regionCode = localeParts[1].ToUpperInvariant();
        string regionName = RegionDisplayNames.GetValueOrDefault(regionCode, regionCode);
        string localeName = BuildLocalizedLocaleName(languageName, regionName, localeParts.Skip(2));

        return $"{localeName} ({normalizedLocale})";
    }

    private static string[] SplitLocaleParts(string locale) =>
        locale.Split('-', StringSplitOptions.RemoveEmptyEntries);

    private static string BuildLocalizedLocaleName(
        string languageName,
        string regionName,
        IEnumerable<string> detailParts)
    {
        string detailName = BuildLocaleDetailName(detailParts);
        return string.IsNullOrWhiteSpace(detailName)
            ? $"{languageName} / {regionName}"
            : $"{languageName} / {regionName} / {detailName}";
    }

    private static string BuildLocaleDetailName(IEnumerable<string> detailParts) =>
        string.Join(" / ", detailParts
            .Select(part => LocaleDetailDisplayNames.GetValueOrDefault(part.ToLowerInvariant(), part))
            .Where(part => !string.IsNullOrWhiteSpace(part)));

    private static string NormalizeLanguageCode(string locale) => locale.Replace('_', '-').Trim();
}
