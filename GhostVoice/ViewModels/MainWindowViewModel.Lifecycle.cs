using GhostVoice.Utils;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    public void Initialize()
    {
        LogUtils.Info("ViewModel initialization started.");
        DBUtils.Initialize();
        ReloadProfiles();
        StatusText = "사용할 준비가 끝났습니다.";
        LogUtils.Info($"ViewModel initialization completed. ProfileCount={Profiles.Count}");
    }

    public void Shutdown()
    {
        LogUtils.Info("ViewModel shutdown requested.");
        voiceCatalogRefreshCancellationTokenSource?.Cancel();
        voiceCatalogRefreshCancellationTokenSource?.Dispose();
        voiceCatalogRefreshCancellationTokenSource = null;
        playbackTimer.Stop();
        StopEdgeTts();
    }
}
