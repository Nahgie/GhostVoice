using GhostVoice.Models;
using GhostVoice.Utils;

namespace GhostVoice.Services;

public static partial class EdgeTtsVoiceCatalog
{
    private static readonly object CatalogLock = new();
    private static IReadOnlyList<TtsLanguageOption> languages = [];

    static EdgeTtsVoiceCatalog()
    {
        languages = FallbackLanguages;
    }

    public static IReadOnlyList<TtsLanguageOption> Languages
    {
        get
        {
            lock (CatalogLock)
                return languages;
        }
    }

    public static TtsLanguageOption DefaultLanguage =>
        Languages.Count > 0 ? Languages[0] : FallbackLanguages[0];

    public static TtsVoiceOption DefaultVoice =>
        DefaultLanguage.Voices.Count > 0 ? DefaultLanguage.Voices[0] : FallbackLanguages[0].Voices[0];

    public static void InitializeFromStorage()
    {
        LogUtils.Info("Voice catalog initialization started.");
        IReadOnlyList<TtsLanguageOption> cachedLanguages = DBUtils.LoadVoiceCatalog();
        if (cachedLanguages.Count > 0)
        {
            SetLanguages(cachedLanguages);
            LogUtils.Info($"Voice catalog loaded from storage. LanguageCount={cachedLanguages.Count}");
            return;
        }

        SetLanguages(FallbackLanguages);
        LogUtils.Info($"Fallback voice catalog loaded. LanguageCount={Languages.Count}");
    }

    public static async Task<bool> RefreshOnlineAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            IReadOnlyList<TtsLanguageOption> onlineLanguages = await LoadOnlineLanguagesAsync(cancellationToken);
            if (onlineLanguages.Count == 0)
            {
                LogUtils.Warning("Online voice catalog returned no languages.");
                return false;
            }

            SetLanguages(onlineLanguages);
            DBUtils.SaveVoiceCatalog(Languages);
            LogUtils.Info($"Online voice catalog updated. LanguageCount={Languages.Count}");
            return true;
        }
        catch (OperationCanceledException)
        {
            LogUtils.Warning("Online voice catalog update canceled.");
            return false;
        }
        catch (Exception exception)
        {
            LogUtils.Error("Online voice catalog update failed.", exception);
            if (Languages.Count == 0)
                SetLanguages(FallbackLanguages);
            return false;
        }
    }

    public static TtsLanguageOption FindLanguage(string code) =>
        Languages.FirstOrDefault(language => language.Code == code) ?? DefaultLanguage;

    public static TtsVoiceOption FindVoice(string languageCode, string voiceName)
    {
        TtsLanguageOption language = FindLanguage(languageCode);
        TtsVoiceOption fallbackVoice = language.Voices.Count > 0
            ? language.Voices[0]
            : DefaultVoice;

        if (string.Equals(voiceName, "auto", StringComparison.OrdinalIgnoreCase))
            return fallbackVoice;

        return language.Voices.FirstOrDefault(voice => voice.Name == voiceName) ?? fallbackVoice;
    }
}
