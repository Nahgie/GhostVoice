using CommunityToolkit.Mvvm.Input;
using GhostVoice.Utils;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{

    [RelayCommand]
    private async Task PreviewEditingStep()
    {
        LogUtils.UserAction($"Editing step preview requested. ProfileId={SelectedProfile?.Id}, StepId={SelectedStep?.Id}");
        if (SelectedProfile is null)
        {
            LogUtils.Warning("Editing step preview blocked. No profile selected.");
            StatusText = "프로필을 선택하세요.";
            return;
        }

        if (string.IsNullOrWhiteSpace(StepScript))
        {
            LogUtils.Warning("Editing step preview blocked. Script text is empty.");
            StatusText = "미리듣기할 안내문을 입력하세요.";
            return;
        }

        await GenerateAndPlayEdgeTtsAsync(
            StepScript,
            SelectedProfile.Profile.LanguageCode,
            SelectedProfile.Profile.VoiceName,
            "미리듣기 생성 중...",
            "미리듣기 재생 중");
    }

    [RelayCommand]
    private async Task PlayGeneratedAudio()
    {
        LogUtils.UserAction($"Generated audio playback requested. ProfileId={SelectedProfile?.Id}, StepId={SelectedStep?.Id}");
        if (SelectedProfile is null || SelectedStep is null)
        {
            LogUtils.Warning("Generated audio playback blocked. Profile or step was not selected.");
            StatusText = "재생할 안내문이 필요합니다.";
            return;
        }

        await SpeakCurrentTextAsync("음성을 준비하는 중...", "음성을 재생하고 있습니다.");
    }

    [RelayCommand]
    private void PauseGeneratedAudio()
    {
        LogUtils.UserAction("Pause generated audio requested.");
        edgeTtsAudioService.Pause();
        RefreshPlaybackTime();
        ShowPlaybackPaused();
        StatusText = "음성 재생을 잠시 멈췄습니다.";
    }

    [RelayCommand]
    private void ResumeGeneratedAudio()
    {
        LogUtils.UserAction("Resume generated audio requested.");
        edgeTtsAudioService.Resume();
        playbackTimer.Start();
        RefreshPlaybackTime();
        ShowPlaybackPlaying();
        StatusText = "음성 재생을 다시 시작했습니다.";
    }

    [RelayCommand]
    private void StopGeneratedAudio()
    {
        LogUtils.UserAction("Stop generated audio requested.");
        StopEdgeTts();
        ResetPlaybackTime();
        ShowPlaybackIdle();
        StatusText = "음성 재생을 멈췄습니다.";
    }
}
