using GhostVoice.Models;
using GhostVoice.Services;
using GhostVoice.Utils;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    public void InitializeTts()
    {
        TtsLanguageOption currentLanguage = CurrentSelectedLanguage;
        TtsVoiceOption currentVoice = CurrentSelectedVoice;
        string selectedLanguageCode = currentLanguage.Code;
        string selectedVoiceName = currentVoice.Name;

        LogUtils.Info($"TTS storage initialization started. SelectedLanguage={selectedLanguageCode}, SelectedVoice={selectedVoiceName}");
        StatusText = "저장된 목소리를 불러오는 중...";
        EdgeTtsVoiceCatalog.InitializeFromStorage();
        RefreshLanguageOptions(selectedLanguageCode, selectedVoiceName);

        IsTtsReady = true;
        StatusText = "음성 재생을 사용할 수 있습니다.";
        LogUtils.Info($"TTS storage initialization completed. LanguageCount={LanguageOptions.Count}, VoiceCount={VoiceOptions.Count}");

        StartOnlineVoiceCatalogRefresh();
    }

    private void StartOnlineVoiceCatalogRefresh()
    {
        voiceCatalogRefreshCancellationTokenSource?.Cancel();
        voiceCatalogRefreshCancellationTokenSource?.Dispose();
        voiceCatalogRefreshCancellationTokenSource = new CancellationTokenSource();

        _ = RefreshOnlineVoiceCatalogAsync(voiceCatalogRefreshCancellationTokenSource.Token);
    }

    private async Task RefreshOnlineVoiceCatalogAsync(CancellationToken cancellationToken)
    {
        try
        {
            StatusText = VoiceCatalogRefreshStatusText;
            bool refreshed = await EdgeTtsVoiceCatalog.RefreshOnlineAsync(cancellationToken);
            if (cancellationToken.IsCancellationRequested)
                return;

            if (!refreshed)
            {
                SetVoiceCatalogRefreshStatus("저장된 목소리 목록을 사용합니다.");
                return;
            }

            string selectedLanguageCode = SelectedLanguage?.Code ?? EdgeTtsVoiceCatalog.DefaultLanguage.Code;
            string selectedVoiceName = SelectedVoice?.Name ?? "auto";
            RefreshLanguageOptions(selectedLanguageCode, selectedVoiceName);
            SetVoiceCatalogRefreshStatus("목소리 목록을 업데이트했습니다.");
            LogUtils.Info($"Online voice catalog refresh completed. LanguageCount={LanguageOptions.Count}, VoiceCount={VoiceOptions.Count}");
        }
        catch (OperationCanceledException)
        {
            LogUtils.Warning("Online voice catalog refresh canceled.");
        }
        catch (Exception exception)
        {
            SetVoiceCatalogRefreshStatus("저장된 목소리 목록을 사용합니다.");
            LogUtils.Error("Online voice catalog refresh failed.", exception);
        }
    }

    private void SetVoiceCatalogRefreshStatus(string nextStatusText)
    {
        if (StatusText == VoiceCatalogRefreshStatusText)
            StatusText = nextStatusText;
    }
}
