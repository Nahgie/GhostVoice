using GhostVoice.Models;
using GhostVoice.Services;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    private async Task PrepareSavedStepAudioAsync(VoiceProfile profile, VoiceScriptStep step, string completedStatusText)
    {
        if (IsAudioPrepared(step.ScriptText, profile.LanguageCode, profile.VoiceName))
        {
            StatusText = "순서를 저장했습니다. 음성도 이미 준비되어 있습니다.";
            RefreshStepAudioStatuses();
            LogUtils.Info($"Saved step audio already prepared. StepId={step.Id}, ProfileId={profile.Id}");
            return;
        }

        if (!await EnsureNetworkAvailableAsync())
        {
            StatusText = "순서는 저장했습니다. 인터넷 연결 후 재생할 때 음성을 준비합니다.";
            RefreshStepAudioStatuses();
            LogUtils.Warning($"Saved step audio preparation skipped. Network unavailable. StepId={step.Id}");
            return;
        }

        CancellationToken cancellationToken = BeginEdgeTtsRequest();

        try
        {
            StatusText = "순서를 저장하고 음성을 준비하는 중...";
            LogUtils.Info($"Saved step audio preparation started. StepId={step.Id}, ProfileId={profile.Id}");
            await edgeTtsAudioService.GenerateAsync(
                step.ScriptText,
                profile.LanguageCode,
                profile.VoiceName,
                cancellationToken);

            StatusText = completedStatusText;
            LogUtils.Info($"Saved step audio preparation completed. StepId={step.Id}, ProfileId={profile.Id}");
        }
        catch (OperationCanceledException)
        {
            StatusText = "순서는 저장했습니다. 음성 준비는 취소되었습니다.";
            LogUtils.Warning($"Saved step audio preparation canceled. StepId={step.Id}, ProfileId={profile.Id}");
        }
        catch (TimeoutException exception)
        {
            StatusText = "순서는 저장했습니다. 음성은 아직 준비되지 않았습니다.";
            LogUtils.Error($"Saved step audio preparation timed out. StepId={step.Id}, ProfileId={profile.Id}", exception);
            HcMessageBox.Show(
                "안내문은 저장했습니다.\n다만 음성 준비에 시간이 오래 걸리고 있습니다. 인터넷 연결을 확인한 뒤 다시 저장하거나 재생해 주세요.",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            StatusText = "순서는 저장했습니다. 음성은 아직 준비되지 않았습니다.";
            LogUtils.Error($"Saved step audio preparation failed. StepId={step.Id}, ProfileId={profile.Id}", exception);
            HcMessageBox.Show(
                $"안내문은 저장했습니다.\n다만 음성을 준비하는 중 문제가 발생했습니다.\n\n{exception.Message}",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        finally
        {
            ResetPlaybackTime();
            RefreshStepAudioStatuses();
        }
    }

    private async Task<bool> PrepareMissingAudioAsync(VoiceProfile profile, IReadOnlyList<VoiceScriptStep> steps)
    {
        List<VoiceScriptStep> missingSteps = GetMissingAudioSteps(profile, steps);

        if (missingSteps.Count == 0)
        {
            StatusText = "모든 안내 음성이 이미 준비되어 있습니다.";
            RefreshStepAudioStatuses();
            return true;
        }

        if (!await EnsureNetworkAvailableAsync())
            return false;

        CancellationToken cancellationToken = BeginEdgeTtsRequest();

        try
        {
            for (int i = 0; i < missingSteps.Count; i++)
            {
                VoiceScriptStep step = missingSteps[i];
                StatusText = $"{step.SortOrder:N0}번 안내 음성을 준비하는 중...";
                LogUtils.Info(
                    $"Bulk audio preparation started. ProfileId={profile.Id}, StepId={step.Id}, Index={i + 1}, Count={missingSteps.Count}");

                await edgeTtsAudioService.GenerateAsync(
                    step.ScriptText,
                    profile.LanguageCode,
                    profile.VoiceName,
                    cancellationToken);
            }

            StatusText = "안내 음성 준비가 끝났습니다.";
            RefreshStepAudioStatuses();

            LogUtils.Info($"Bulk audio preparation completed. ProfileId={profile.Id}, PreparedCount={missingSteps.Count}");
            return true;
        }
        catch (OperationCanceledException)
        {
            StatusText = "음성 준비를 취소했습니다.";
            LogUtils.Warning($"Bulk audio preparation canceled. ProfileId={profile.Id}");
            return false;
        }
        catch (TimeoutException exception)
        {
            StatusText = "음성을 준비하지 못했습니다.";
            LogUtils.Error($"Bulk audio preparation timed out. ProfileId={profile.Id}", exception);
            HcMessageBox.Show(
                "음성을 준비하는 데 시간이 오래 걸리고 있습니다. 인터넷 연결을 확인한 뒤 다시 시도하세요.",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return false;
        }
        catch (Exception exception)
        {
            StatusText = "음성을 준비하지 못했습니다.";
            LogUtils.Error($"Bulk audio preparation failed. ProfileId={profile.Id}", exception);
            HcMessageBox.Show(
                $"음성을 준비하는 중 문제가 발생했습니다.\n\n{exception.Message}",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            return false;
        }
        finally
        {
            ResetPlaybackTime();
            RefreshStepAudioStatuses();
        }
    }

    private async Task<bool> EnsureNetworkAvailableAsync()
    {
        if (await NetworkStatusService.IsInternetAvailableAsync())
            return true;

        StatusText = "인터넷 연결을 확인하세요.";
        HcMessageBox.Show(
            "새 음성을 준비하려면 인터넷 연결이 필요합니다.\n연결 상태를 확인한 뒤 다시 시도하세요.",
            "인터넷 연결 필요",
            MessageBoxButton.OK,
            MessageBoxImage.Warning);
        LogUtils.Warning("Network unavailable for audio preparation.");
        return false;
    }

    private static bool IsAudioPrepared(string text, string languageCode, string voiceName) =>
        DBUtils.HasAudioBlobForScript(languageCode, voiceName, text);

    private static List<VoiceScriptStep> GetMissingAudioSteps(
        VoiceProfile profile,
        IEnumerable<VoiceScriptStep> steps)
    {
        List<VoiceScriptStep> scriptSteps = steps
            .Where(step => !string.IsNullOrWhiteSpace(step.ScriptText))
            .ToList();

        HashSet<string> preparedCacheKeys = LoadPreparedAudioCacheKeys(profile, scriptSteps);
        return scriptSteps
            .Where(step => !preparedCacheKeys.Contains(
                DBUtils.CreateAudioCacheKey(profile.LanguageCode, profile.VoiceName, step.ScriptText)))
            .ToList();
    }
}
