using GhostVoice.Models;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static IReadOnlyList<TtsLanguageOption> NormalizeLanguages(IEnumerable<TtsLanguageOption> source)
    {
        List<TtsLanguageOption> normalizedLanguages = source
            .Where(language => !string.IsNullOrWhiteSpace(language.Code))
            .Select(CreateNormalizedLanguage)
            .Where(language => language.Voices.Count > 0)
            .GroupBy(language => language.Code, StringComparer.OrdinalIgnoreCase)
            .Select(MergeLanguageGroup)
            .ToList();

        return normalizedLanguages.Count > 0 ? SortLanguages(normalizedLanguages) : FallbackLanguages;
    }

    private static TtsLanguageOption CreateNormalizedLanguage(TtsLanguageOption language)
    {
        string languageCode = NormalizeLanguageCode(language.Code);
        return new TtsLanguageOption(
            languageCode,
            BuildLanguageDisplayName(languageCode),
            NormalizeVoices(language.Voices));
    }

    private static IReadOnlyList<TtsVoiceOption> NormalizeVoices(IEnumerable<TtsVoiceOption> voices) =>
        [.. voices
            .Where(voice => !string.IsNullOrWhiteSpace(voice.Name))
            .Select(voice => CreateVoiceOption(voice.Name))
            .GroupBy(voice => voice.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(voice => voice.DisplayName, StringComparer.OrdinalIgnoreCase)];

    private static TtsLanguageOption MergeLanguageGroup(IGrouping<string, TtsLanguageOption> group)
    {
        string languageCode = NormalizeLanguageCode(group.Key);
        return new TtsLanguageOption(
            languageCode,
            BuildLanguageDisplayName(languageCode),
            NormalizeVoices(group.SelectMany(language => language.Voices)));
    }

    private static TtsVoiceOption CreateVoiceOption(string voiceName)
    {
        string normalizedName = NormalizeVoiceName(voiceName);
        return new TtsVoiceOption(normalizedName, BuildVoiceDisplayName(normalizedName));
    }

    private static string BuildVoiceDisplayName(string shortName) => NormalizeVoiceName(shortName);

    private static string NormalizeVoiceName(string shortName) => shortName.Trim();

    private static IReadOnlyList<TtsVoiceOption> VoiceOptions(params string[] voiceNames) =>
        [.. voiceNames.Select(CreateVoiceOption)];
}
