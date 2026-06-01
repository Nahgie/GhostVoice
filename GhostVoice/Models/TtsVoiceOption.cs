namespace GhostVoice.Models;

public sealed record TtsVoiceOption(string Name, string DisplayName);

public sealed record TtsLanguageOption(
    string Code,
    string DisplayName,
    IReadOnlyList<TtsVoiceOption> Voices);
