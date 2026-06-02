using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    private Task SpeakCurrentTextAsync(string workingStatusText, string completedStatusText)
    {
        string languageCode = SelectedProfile?.Profile.LanguageCode ?? CurrentSelectedLanguage.Code;
        string voiceName = SelectedProfile?.Profile.VoiceName ?? CurrentSelectedVoice.Name;
        LogUtils.Info(
            $"Speak current text requested. Language={languageCode}, Voice={voiceName}, TextLength={CurrentStepPlaybackText.Length}");
        return GenerateAndPlayEdgeTtsAsync(CurrentStepPlaybackText, languageCode, voiceName, workingStatusText, completedStatusText);
    }

    private async Task GenerateAndPlayEdgeTtsAsync(
        string text,
        string languageCode,
        string voiceName,
        string workingStatusText,
        string completedStatusText)
    {
        if (!IsAudioPrepared(text, languageCode, voiceName) && !await EnsureNetworkAvailableAsync())
            return;

        CancellationToken cancellationToken = BeginEdgeTtsRequest();

        try
        {
            LogUtils.Info(
                $"Generate and play started. Language={languageCode}, Voice={voiceName}, TextLength={text.Length}");
            StatusText = workingStatusText;
            _ = await edgeTtsAudioService.GenerateAndPlayAsync(text, languageCode, voiceName, cancellationToken);
            RefreshPlaybackTime();
            playbackTimer.Start();
            ShowPlaybackPlaying();
            StatusText = completedStatusText;
            RefreshStepAudioStatuses();
            LogUtils.Info($"Generate and play completed. Language={languageCode}, Voice={voiceName}");
        }
        catch (OperationCanceledException)
        {
            LogUtils.Warning($"Generate and play canceled. Language={languageCode}, Voice={voiceName}");
        }
        catch (TimeoutException)
        {
            ShowPlaybackIdle();
            StatusText = "음성을 준비하지 못했습니다.";
            LogUtils.Warning($"Generate and play timed out. Language={languageCode}, Voice={voiceName}");
            HcMessageBox.Show(
                "음성을 준비하는 데 시간이 오래 걸리고 있습니다. 인터넷 연결을 확인한 뒤 다시 시도하세요.",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
        }
        catch (Exception exception)
        {
            ShowPlaybackIdle();
            StatusText = "음성을 준비하지 못했습니다.";
            LogUtils.Error($"Generate and play failed. Language={languageCode}, Voice={voiceName}", exception);
            HcMessageBox.Show(
                $"음성을 준비하는 중 문제가 발생했습니다.\n\n{exception.Message}",
                "음성 준비 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
    }

    private CancellationToken BeginEdgeTtsRequest()
    {
        ttsCancellationTokenSource?.Cancel();
        ttsCancellationTokenSource?.Dispose();
        ttsCancellationTokenSource = new CancellationTokenSource();
        isHandlingPlaybackCompletion = false;
        edgeTtsAudioService.Stop();
        ResetPlaybackTime();
        LogUtils.Info("TTS request token created.");
        return ttsCancellationTokenSource.Token;
    }

    private void StopEdgeTts()
    {
        ttsCancellationTokenSource?.Cancel();
        edgeTtsAudioService.Stop();
        playbackTimer.Stop();
        isHandlingPlaybackCompletion = false;
        ShowPlaybackIdle();
        LogUtils.Info("TTS playback stopped and timer reset.");
    }

    private void RefreshPlaybackTime()
    {
        TimeSpan position = edgeTtsAudioService.CurrentTime;
        TimeSpan duration = edgeTtsAudioService.TotalTime;

        AudioPositionText = FormatPlaybackTime(position);
        AudioDurationText = FormatPlaybackTime(duration);
        AudioProgressValue = edgeTtsAudioService.PlaybackProgressValue;

        if (duration > TimeSpan.Zero && position >= duration)
        {
            playbackTimer.Stop();
            ShowPlaybackIdle();
            LogUtils.Info($"Playback reached end. Position={position}, Duration={duration}");
            if (!isHandlingPlaybackCompletion)
            {
                isHandlingPlaybackCompletion = true;
                _ = ContinueAfterPlaybackCompletedAsync();
            }
        }
    }

    private void ResetPlaybackTime()
    {
        playbackTimer.Stop();
        AudioPositionText = "0:00";
        AudioDurationText = "0:00";
        AudioProgressValue = 0;
        ShowPlaybackIdle();
    }

    private void ShowPlaybackIdle()
    {
        PlaybackPlayVisibility = Visibility.Visible;
        PlaybackPauseVisibility = Visibility.Collapsed;
        PlaybackResumeVisibility = Visibility.Collapsed;
    }

    private void ShowPlaybackPlaying()
    {
        PlaybackPlayVisibility = Visibility.Collapsed;
        PlaybackPauseVisibility = Visibility.Visible;
        PlaybackResumeVisibility = Visibility.Collapsed;
    }

    private void ShowPlaybackPaused()
    {
        PlaybackPlayVisibility = Visibility.Collapsed;
        PlaybackPauseVisibility = Visibility.Collapsed;
        PlaybackResumeVisibility = Visibility.Visible;
    }

    private static string FormatPlaybackTime(TimeSpan value)
    {
        return value.TotalHours >= 1
            ? value.ToString(@"h\:mm\:ss")
            : value.ToString(@"m\:ss");
    }
}
