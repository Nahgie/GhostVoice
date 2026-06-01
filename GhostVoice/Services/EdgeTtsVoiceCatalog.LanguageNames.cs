using GhostVoice.Models;
using System.Globalization;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static IReadOnlyList<TtsLanguageOption> SortLanguages(IEnumerable<TtsLanguageOption> source)
    {
        List<TtsLanguageOption> languagesToSort = EnsureUniqueLanguageDisplayNames(source
            .Where(language => language.Voices.Count > 0)
            .ToList());

        return [.. languagesToSort
            .OrderBy(LanguageSortGroup)
            .ThenBy(LanguageFamilySortName, StringComparer.CurrentCultureIgnoreCase)
            .ThenBy(LanguagePriorityIndex)
            .ThenBy(language => language.DisplayName, StringComparer.CurrentCultureIgnoreCase)];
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

    private static string LanguageFamilySortName(TtsLanguageOption language) =>
        LanguageNames.GetValueOrDefault(LanguageFamilyCode(language.Code), LanguageFamilyCode(language.Code));

    private static string LanguageFamilyCode(string locale)
    {
        string languageCode = locale
            .Replace('_', '-')
            .Split('-', StringSplitOptions.RemoveEmptyEntries)
            .FirstOrDefault()?
            .ToLowerInvariant() ?? locale.ToLowerInvariant();

        return languageCode is "yue" or "wuu" ? "zh" : languageCode;
    }

    private static List<TtsLanguageOption> EnsureUniqueLanguageDisplayNames(List<TtsLanguageOption> source)
    {
        Dictionary<string, int> duplicateCounts = source
            .GroupBy(language => language.DisplayName, StringComparer.CurrentCultureIgnoreCase)
            .Where(group => group.Select(language => language.Code).Distinct(StringComparer.OrdinalIgnoreCase).Count() > 1)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.CurrentCultureIgnoreCase);

        if (duplicateCounts.Count == 0)
            return source;

        return [.. source.Select(language =>
        {
            if (!duplicateCounts.ContainsKey(language.DisplayName))
                return language;

            return new TtsLanguageOption(
                language.Code,
                $"{language.DisplayName} [{language.Code}]",
                language.Voices);
        })];
    }

    private static string BuildLanguageDisplayName(string locale)
    {
        string normalizedLocale = locale.Replace('_', '-');
        if (LocaleDisplayNames.TryGetValue(normalizedLocale, out string? displayName))
            return displayName;

        string[] parts = normalizedLocale.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length == 0)
            return locale;

        string languageCode = parts[0].ToLowerInvariant();
        string languageName = LanguageNames.GetValueOrDefault(languageCode, GetCultureDisplayName(normalizedLocale, locale));
        string? regionCode = parts.Length > 1 ? parts[1] : null;
        if (string.IsNullOrWhiteSpace(regionCode))
            return languageName;

        string regionName = RegionNames.GetValueOrDefault(regionCode.ToUpperInvariant(), regionCode);
        string? detailName = BuildLocaleDetailName(parts.Skip(2));

        if (!string.IsNullOrWhiteSpace(detailName))
            return $"{languageName}({detailName})";

        return $"{languageName}({regionName})";
    }

    private static string? BuildLocaleDetailName(IEnumerable<string> detailParts)
    {
        List<string> details = [.. detailParts
            .Select(part => LocaleDetailNames.GetValueOrDefault(part.ToLowerInvariant(), part))
            .Where(part => !string.IsNullOrWhiteSpace(part))];

        return details.Count == 0 ? null : string.Join(", ", details);
    }

    private static string GetCultureDisplayName(string locale, string fallback)
    {
        try
        {
            return CultureInfo.GetCultureInfo(locale).DisplayName;
        }
        catch (CultureNotFoundException)
        {
            return fallback;
        }
    }
}
