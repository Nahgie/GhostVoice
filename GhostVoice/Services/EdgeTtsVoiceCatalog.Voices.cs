using GhostVoice.Models;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{

    private static IReadOnlyList<TtsLanguageOption> NormalizeLanguages(IEnumerable<TtsLanguageOption> source)
    {
        List<TtsLanguageOption> normalizedLanguages = source
            .Where(language => !string.IsNullOrWhiteSpace(language.Code))
            .Select(language =>
            {
                List<TtsVoiceOption> voices = language.Voices
                    .Where(voice => !string.IsNullOrWhiteSpace(voice.Name))
                    .Select(voice => new TtsVoiceOption(voice.Name, BuildVoiceDisplayName(voice.Name)))
                    .ToList();

                return new TtsLanguageOption(
                    language.Code,
                    BuildLanguageDisplayName(language.Code),
                    voices);
            })
            .Where(language => language.Voices.Count > 0)
            .ToList();

        return normalizedLanguages.Count > 0 ? SortLanguages(normalizedLanguages) : FallbackLanguages;
    }

    private static string BuildVoiceDisplayName(string shortName)
    {
        string namePart = ExtractVoiceName(shortName);
        return VoiceDisplayNames.TryGetValue(namePart, out string? displayName)
            ? displayName
            : TransliterateName(namePart);
    }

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

    private static string TransliterateName(string name)
    {
        if (string.IsNullOrWhiteSpace(name))
            return name;

        string cleanedName = name
            .Replace("DragonHDOmniLatest", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("DragonHDLatest", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Replace("Latest", string.Empty, StringComparison.OrdinalIgnoreCase)
            .Trim();

        if (VoiceDisplayNames.TryGetValue(cleanedName, out string? displayName))
            return displayName;

        return cleanedName switch
        {
            _ when cleanedName.Any(IsHangul) => cleanedName,
            _ when cleanedName.Any(IsCjk) => cleanedName,
            _ when cleanedName.Any(IsKana) => cleanedName,
            _ when cleanedName.All(character => character <= sbyte.MaxValue) => TransliterateLatinName(cleanedName),
            _ => cleanedName,
        };
    }

    private static string TransliterateLatinName(string name)
    {
        string normalizedName = name.ToLowerInvariant();
        List<string> syllables = [];

        for (int index = 0; index < normalizedName.Length;)
        {
            if (!char.IsLetter(normalizedName[index]))
            {
                index++;
                continue;
            }

            syllables.Add(ReadLatinChunk(normalizedName, ref index));
        }

        return string.Concat(syllables);
    }

    private static string ReadLatinChunk(string value, ref int index)
    {
        foreach ((string Source, string Target) in LatinNameChunks)
        {
            if (!value.AsSpan(index).StartsWith(Source, StringComparison.Ordinal))
                continue;

            index += Source.Length;
            return Target;
        }

        char character = value[index++];
        return LatinNameLetters.GetValueOrDefault(character, character.ToString());
    }

    private static bool IsHangul(char character) => character is >= '\uAC00' and <= '\uD7AF';

    private static bool IsCjk(char character) => character is >= '\u4E00' and <= '\u9FFF';

    private static bool IsKana(char character) =>
        character is (>= '\u3040' and <= '\u30FF') or (>= '\u31F0' and <= '\u31FF');

    private static IReadOnlyList<TtsVoiceOption> VoiceOptions(params (string Name, string DisplayName)[] voices) =>
        [.. voices.Select(voice => new TtsVoiceOption(voice.Name, voice.DisplayName))];
}
