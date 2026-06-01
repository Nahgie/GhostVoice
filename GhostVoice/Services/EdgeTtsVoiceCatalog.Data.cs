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

    private static readonly Dictionary<string, string> LocaleDetailNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["cantonese"] = "광둥어",
        ["mandarin"] = "표준어",
        ["simplified"] = "간체",
        ["traditional"] = "번체",
        ["shandong"] = "산둥",
        ["sichuan"] = "쓰촨",
        ["liaoning"] = "랴오닝",
        ["shaanxi"] = "산시",
        ["henan"] = "허난",
        ["hebei"] = "허베이",
        ["dongbei"] = "둥베이",
        ["northeastern"] = "동북",
    };

    private static readonly Dictionary<string, string> VoiceDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SunHi"] = "선희",
        ["InJoon"] = "인준",
        ["Nanami"] = "나나미",
        ["Keita"] = "케이타",
        ["Xiaoxiao"] = "샤오샤오",
        ["Yunxi"] = "윈시",
        ["Yunyang"] = "윈양",
        ["HsiaoChen"] = "샤오천",
        ["HsiaoYu"] = "샤오위",
        ["HiuMaan"] = "히우만",
        ["WanLung"] = "완룽",
        ["Jenny"] = "제니",
        ["Guy"] = "가이",
        ["Aria"] = "아리아",
        ["Ava"] = "에이바",
        ["Andrew"] = "앤드루",
        ["Emma"] = "엠마",
        ["Brian"] = "브라이언",
        ["Sonia"] = "소니아",
        ["Ryan"] = "라이언",
        ["Clara"] = "클라라",
        ["Liam"] = "리암",
        ["Natasha"] = "나타샤",
        ["William"] = "윌리엄",
        ["Svetlana"] = "스베틀라나",
        ["Dmitry"] = "드미트리",
    };

    private static readonly (string Source, string Target)[] LatinNameChunks = [];

    private static readonly Dictionary<char, string> LatinNameLetters = [];

    private static readonly Dictionary<string, string> LocaleDisplayNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ko-KR"] = "한국어",
        ["ja-JP"] = "일본어",
        ["zh-CN"] = "중국어(중국)",
        ["zh-TW"] = "중국어(대만)",
        ["zh-HK"] = "중국어(홍콩)",
        ["en-US"] = "영어(미국)",
        ["en-GB"] = "영어(영국)",
        ["en-CA"] = "영어(캐나다)",
        ["en-AU"] = "영어(호주)",
        ["en-NZ"] = "영어(뉴질랜드)",
        ["en-SG"] = "영어(싱가포르)",
        ["en-PH"] = "영어(필리핀)",
        ["en-IN"] = "영어(인도)",
        ["ru-RU"] = "러시아어",
    };

    private static readonly Dictionary<string, string> LanguageNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["ko"] = "한국어",
        ["ja"] = "일본어",
        ["zh"] = "중국어",
        ["en"] = "영어",
        ["ru"] = "러시아어",
        ["th"] = "태국어",
        ["vi"] = "베트남어",
        ["fil"] = "필리핀어",
        ["id"] = "인도네시아어",
        ["ms"] = "말레이어",
        ["es"] = "스페인어",
        ["fr"] = "프랑스어",
        ["de"] = "독일어",
        ["it"] = "이탈리아어",
        ["pt"] = "포르투갈어",
        ["hi"] = "힌디어",
        ["ar"] = "아랍어",
        ["tr"] = "튀르키예어",
    };

    private static readonly Dictionary<string, string> RegionNames = new(StringComparer.OrdinalIgnoreCase)
    {
        ["KR"] = "한국",
        ["JP"] = "일본",
        ["CN"] = "중국",
        ["TW"] = "대만",
        ["HK"] = "홍콩",
        ["US"] = "미국",
        ["GB"] = "영국",
        ["CA"] = "캐나다",
        ["AU"] = "호주",
        ["NZ"] = "뉴질랜드",
        ["SG"] = "싱가포르",
        ["PH"] = "필리핀",
        ["IN"] = "인도",
        ["RU"] = "러시아",
        ["TH"] = "태국",
        ["VN"] = "베트남",
        ["ID"] = "인도네시아",
        ["MY"] = "말레이시아",
        ["ES"] = "스페인",
        ["FR"] = "프랑스",
        ["DE"] = "독일",
        ["IT"] = "이탈리아",
        ["BR"] = "브라질",
    };

    private static readonly IReadOnlyList<TtsLanguageOption> FallbackLanguages =
    [
        new("ko-KR", "한국어", VoiceOptions(
            ("ko-KR-SunHiNeural", "선희"),
            ("ko-KR-InJoonNeural", "인준"))),
        new("ja-JP", "일본어", VoiceOptions(
            ("ja-JP-NanamiNeural", "나나미"),
            ("ja-JP-KeitaNeural", "케이타"))),
        new("zh-CN", "중국어(중국)", VoiceOptions(
            ("zh-CN-XiaoxiaoNeural", "샤오샤오"),
            ("zh-CN-YunxiNeural", "윈시"))),
        new("en-US", "영어(미국)", VoiceOptions(
            ("en-US-JennyNeural", "제니"),
            ("en-US-GuyNeural", "가이"))),
        new("ru-RU", "러시아어", VoiceOptions(
            ("ru-RU-SvetlanaNeural", "스베틀라나"),
            ("ru-RU-DmitryNeural", "드미트리"))),
    ];

    private sealed record OnlineVoiceOption(string ShortName, string Locale, string DisplayName);
}
