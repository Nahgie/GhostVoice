using GhostVoice.Models;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static readonly string[] PriorityLocales =
    [
        "ko-KR",
        "ja-JP",
        "zh-CN",
        "zh-TW",
        "zh-HK",
        "en-US",
        "en-GB",
        "en-CA",
        "en-AU",
        "en-NZ",
        "en-SG",
        "en-PH",
        "en-IN",
        "ru-RU",
    ];

    private static readonly IReadOnlyList<TtsLanguageOption> FallbackLanguages =
    [
        new("ko-KR", "ko-KR", VoiceOptions(
            "ko-KR-SunHiNeural",
            "ko-KR-InJoonNeural")),
        new("ja-JP", "ja-JP", VoiceOptions(
            "ja-JP-NanamiNeural",
            "ja-JP-KeitaNeural")),
        new("zh-CN", "zh-CN", VoiceOptions(
            "zh-CN-XiaoxiaoNeural",
            "zh-CN-YunxiNeural")),
        new("en-US", "en-US", VoiceOptions(
            "en-US-JennyNeural",
            "en-US-GuyNeural")),
        new("ru-RU", "ru-RU", VoiceOptions(
            "ru-RU-SvetlanaNeural",
            "ru-RU-DmitryNeural")),
    ];

    private sealed record OnlineVoiceOption(string ShortName, string Locale);
}
