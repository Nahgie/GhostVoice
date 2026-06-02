using GhostVoice.Models;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static readonly string[] VoiceNameNoiseParts =
    [
        "DragonHDOmniLatest",
        "DragonHDLatest",
        "Latest",
    ];

    private static IReadOnlyList<TtsLanguageOption> NormalizeLanguages(IEnumerable<TtsLanguageOption> source)
    {
        List<TtsLanguageOption> normalizedLanguages = source
            .Where(IsValidLanguage)
            .GroupBy(language => NormalizeLanguageCode(language.Code), StringComparer.OrdinalIgnoreCase)
            .Select(CreateLanguageOption)
            .ToList();

        return normalizedLanguages.Count > 0 ? SortLanguages(normalizedLanguages) : FallbackLanguages;
    }

    private static bool IsValidLanguage(TtsLanguageOption language) =>
        !string.IsNullOrWhiteSpace(language.Code);

    private static IReadOnlyList<TtsVoiceOption> NormalizeVoices(IEnumerable<TtsVoiceOption> voices) =>
        [.. voices
            .Where(voice => !string.IsNullOrWhiteSpace(voice.Name))
            .Select(voice => CreateVoiceOption(voice.Name))
            .GroupBy(voice => voice.Name, StringComparer.OrdinalIgnoreCase)
            .Select(group => group.First())
            .OrderBy(voice => voice.DisplayName, StringComparer.OrdinalIgnoreCase)];

    private static TtsLanguageOption CreateLanguageOption(IGrouping<string, TtsLanguageOption> group)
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

    private static string BuildVoiceDisplayName(string shortName)
    {
        string normalizedName = NormalizeVoiceName(shortName);
        string voiceName = ExtractVoiceName(normalizedName);
        return TryGetKnownVoiceDisplayName(voiceName) ?? BuildFallbackVoiceDisplayName(voiceName);
    }

    private static string? TryGetKnownVoiceDisplayName(string voiceName) =>
        VoiceDisplayNames.TryGetValue(voiceName, out string? displayName) ? displayName : null;

    private static string ExtractVoiceName(string shortName)
    {
        string voiceName = shortName.Split(':')[0];
        string[] parts = voiceName.Split('-', StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length >= 3)
            voiceName = parts[^1];

        return voiceName
            .Replace("MultilingualNeural", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Neural", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();
    }

    private static string NormalizeVoiceName(string shortName) => shortName.Trim();

    private static IReadOnlyList<TtsVoiceOption> VoiceOptions(params string[] voiceNames) =>
        [.. voiceNames.Select(CreateVoiceOption)];

    private static string BuildFallbackVoiceDisplayName(string voiceName)
    {
        string cleanedName = CleanVoiceName(voiceName);
        if (string.IsNullOrWhiteSpace(cleanedName))
            return voiceName;

        if (ContainsReadableNativeText(cleanedName))
            return cleanedName;

        return IsAscii(cleanedName)
            ? TransliterateLatinVoiceName(cleanedName)
            : cleanedName;
    }

    private static string CleanVoiceName(string voiceName)
    {
        string cleanedName = voiceName;
        foreach (string noisePart in VoiceNameNoiseParts)
            cleanedName = cleanedName.Replace(noisePart, string.Empty, StringComparison.OrdinalIgnoreCase);

        return cleanedName.Trim();
    }

    private static bool ContainsReadableNativeText(string value) => value.Any(IsReadableNativeCharacter);

    private static bool IsReadableNativeCharacter(char character) =>
        IsHangul(character) ||
        IsCjk(character) ||
        IsKana(character);

    private static bool IsHangul(char character) => character is >= '\uAC00' and <= '\uD7AF';

    private static bool IsCjk(char character) => character is >= '\u4E00' and <= '\u9FFF';

    private static bool IsKana(char character) =>
        character is (>= '\u3040' and <= '\u30FF') or
        (>= '\u31F0' and <= '\u31FF');

    private static bool IsAscii(string value) => value.All(character => character <= sbyte.MaxValue);

    private static string TransliterateLatinVoiceName(string voiceName)
    {
        List<string> syllables = [];
        string normalizedName = voiceName.ToLowerInvariant();

        for (int index = 0; index < normalizedName.Length;)
        {
            if (!char.IsLetter(normalizedName[index]))
            {
                index++;
                continue;
            }

            syllables.Add(ReadLatinVoiceNameChunk(normalizedName, ref index));
        }

        return syllables.Count == 0 ? voiceName : string.Concat(syllables);
    }

    private static string ReadLatinVoiceNameChunk(string value, ref int index)
    {
        foreach ((string Source, string Target) in VoiceNameChunks)
        {
            if (!value.AsSpan(index).StartsWith(Source, StringComparison.Ordinal))
                continue;

            index += Source.Length;
            return Target;
        }

        char character = value[index++];
        return VoiceNameLetters.GetValueOrDefault(character, character.ToString());
    }
}
