using EdgeTTS.DotNet;
using GhostVoice.Models;
using GhostVoice.Utils;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static async Task<IReadOnlyList<TtsLanguageOption>> LoadOnlineLanguagesAsync(CancellationToken cancellationToken)
    {
        var voiceList = await Voices.ListVoicesAsync().WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
        LogUtils.Info($"Online voice list loaded. VoiceCount={voiceList.Count}");

        return SortLanguages(BuildLanguageOptions(
            BuildOnlineVoiceOptions(
                voiceList,
                voice => voice.ShortName,
                voice => voice.Locale)));
    }

    private static IEnumerable<OnlineVoiceOption> BuildOnlineVoiceOptions<TVoice>(
        IEnumerable<TVoice> voiceList,
        Func<TVoice, string> shortNameSelector,
        Func<TVoice, string> localeSelector) =>
        voiceList
            .Select(voice =>
            {
                string shortName = shortNameSelector(voice);
                return new OnlineVoiceOption(
                    shortName,
                    localeSelector(voice),
                    BuildVoiceDisplayName(shortName));
            })
            .Where(voice => !string.IsNullOrWhiteSpace(voice.Locale) &&
                            !string.IsNullOrWhiteSpace(voice.ShortName));

    private static IEnumerable<TtsLanguageOption> BuildLanguageOptions(IEnumerable<OnlineVoiceOption> voices) =>
        voices
            .GroupBy(voice => voice.Locale)
            .Select(BuildLanguageOption);

    private static TtsLanguageOption BuildLanguageOption(IGrouping<string, OnlineVoiceOption> group) =>
        new(
            group.Key,
            BuildLanguageDisplayName(group.Key),
            [.. group
                .OrderBy(voice => voice.DisplayName, StringComparer.CurrentCultureIgnoreCase)
                .Select(voice => new TtsVoiceOption(voice.ShortName, voice.DisplayName))]);

    private static void SetLanguages(IReadOnlyList<TtsLanguageOption> nextLanguages)
    {
        lock (CatalogLock)
            languages = nextLanguages.Count > 0 ? NormalizeLanguages(nextLanguages) : FallbackLanguages;
    }
}
