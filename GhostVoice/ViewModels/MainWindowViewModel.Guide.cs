using CommunityToolkit.Mvvm.Input;
using GhostVoice.Models;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{

    [RelayCommand]
    private async Task OpenGuide(ProfileListItem? profile)
    {
        LogUtils.UserAction($"Guide open requested. ProfileId={profile?.Id}, Name={LogUtils.TrimForLog(profile?.Name)}");
        if (profile is null)
            return;

        LoadGuideSteps(profile);
        if (presentationSteps.Count == 0)
        {
            StatusText = "이 프로필에는 아직 작성된 안내문이 없습니다.";
            LogUtils.Warning($"Guide open blocked. No steps. ProfileId={profile.Id}");
            return;
        }

        bool canOpenGuide = await CheckGuideReadinessAsync(profile.Profile, presentationSteps);
        if (!canOpenGuide)
            return;

        presentationIndex = 0;
        IsPresentationActive = true;
        ShowGuide();
        ShowCurrentStep();
        LogUtils.Info($"Guide opened. ProfileId={profile.Id}, StepCount={presentationSteps.Count}");
    }

    [RelayCommand]
    private void BackHome()
    {
        LogUtils.UserAction("Back home requested.");
        EndPresentationInternal("홈으로 돌아왔습니다.");
        ShowHome();
    }

    [RelayCommand]
    private void NavigateBack()
    {
        LogUtils.UserAction(
            $"Navigate back requested. ProfileSetup={ProfileSetupVisibility}, ScriptEditor={ScriptEditorVisibility}, Guide={GuideVisibility}");
        if (ProfileSetupVisibility == Visibility.Visible)
        {
            CancelProfileSetup();
            return;
        }

        if (ScriptEditorVisibility == Visibility.Visible)
        {
            BackHomeFromEditor();
            return;
        }

        if (GuideVisibility == Visibility.Visible)
        {
            BackHome();
            return;
        }

        ShowHome();
    }

    [RelayCommand]
    private void PreviousStep()
    {
        LogUtils.UserAction($"Previous step requested. CurrentIndex={presentationIndex}, StepCount={presentationSteps.Count}");
        if (!IsPresentationActive || presentationSteps.Count == 0)
            return;

        presentationIndex = Math.Max(0, presentationIndex - 1);
        ShowCurrentStep();
    }

    [RelayCommand]
    private void NextStep()
    {
        LogUtils.UserAction($"Next step requested. CurrentIndex={presentationIndex}, StepCount={presentationSteps.Count}");
        if (!IsPresentationActive || presentationSteps.Count == 0)
            return;

        if (presentationIndex >= presentationSteps.Count - 1)
        {
            CompleteGuide();
            return;
        }

        presentationIndex++;
        ShowCurrentStep();
    }

    private async Task<bool> CheckGuideReadinessAsync(VoiceProfile profile, List<VoiceScriptStep> steps)
    {
        List<VoiceScriptStep> missingSteps = GetMissingAudioSteps(profile, steps);

        if (missingSteps.Count == 0)
        {
            StatusText = "모든 안내 음성이 준비되어 있습니다.";
            LogUtils.Info($"Guide readiness check completed. All ready. ProfileId={profile.Id}, StepCount={steps.Count}");
            return true;
        }

        MessageBoxResult result = HcMessageBox.Show(
            $"아직 준비되지 않은 안내 음성이 {missingSteps.Count:N0}개 있습니다.\n지금 미리 준비할까요?",
            "안내 시작 전 확인",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (result != MessageBoxResult.Yes)
        {
            StatusText = "준비되지 않은 안내는 재생할 때 준비됩니다.";
            LogUtils.UserAction(
                $"Guide readiness preparation skipped. ProfileId={profile.Id}, MissingCount={missingSteps.Count}");
            return true;
        }

        return await PrepareMissingAudioAsync(profile, steps);
    }

    private void LoadGuideSteps(ProfileListItem profile)
    {
        if (SelectedProfile?.Id == profile.Id)
            ReloadSteps();
        else
            SelectedProfile = profile;

        presentationSteps = Steps
            .Where(step => step.Id != DraftStepId)
            .ToList();
    }

    private void ShowCurrentStep()
    {
        if (presentationIndex < 0 || presentationIndex >= presentationSteps.Count)
            return;

        VoiceScriptStep step = presentationSteps[presentationIndex];
        CurrentStepTitle = step.Title;
        RefreshCurrentStepDisplayText();
        StepCounterText = $"{presentationIndex + 1} / {presentationSteps.Count}";
        NextStepButtonText = presentationIndex >= presentationSteps.Count - 1 ? "종료" : "다음";
        SelectedStep = Steps.FirstOrDefault(item => item.Id == step.Id);
        StatusText = $"현재 순서 {StepCounterText}";
        LogUtils.Info(
            $"Current step shown. StepId={step.Id}, Index={presentationIndex + 1}, StepCount={presentationSteps.Count}");
    }

    private async Task ContinueAfterPlaybackCompletedAsync()
    {
        if (!IsPresentationActive || presentationIndex < 0 || presentationIndex >= presentationSteps.Count)
            return;

        VoiceScriptStep completedStep = presentationSteps[presentationIndex];
        if (!completedStep.AutoPlayNext)
        {
            LogUtils.Info($"Auto play stopped. StepId={completedStep.Id}, AutoPlayNext=False");
            return;
        }

        if (presentationIndex >= presentationSteps.Count - 1)
        {
            LogUtils.Info($"Auto play completed guide. StepId={completedStep.Id}");
            CompleteGuide();
            return;
        }

        presentationIndex++;
        ShowCurrentStep();
        StatusText = "다음 안내를 이어서 재생합니다.";
        LogUtils.Info($"Auto play moved to next step. PreviousStepId={completedStep.Id}, CurrentIndex={presentationIndex}");
        await PlayGeneratedAudio();
    }

    private void CompleteGuide()
    {
        EndPresentationInternal("재생이 완료되었습니다.");
        HcMessageBox.Show(
            "안내 재생이 끝났습니다.",
            "안내 완료",
            MessageBoxButton.OK,
            MessageBoxImage.Information);
        ShowHome();
        LogUtils.Info("Guide completed.");
    }

    private void EndPresentation()
    {
        if (!IsPresentationActive)
            return;

        EndPresentationInternal("재생 화면을 종료했습니다.");
        LogUtils.Info("Presentation ended.");
    }

    private void EndPresentationInternal(string statusText)
    {
        IsPresentationActive = false;
        presentationIndex = -1;
        presentationSteps = [];
        StopEdgeTts();
        ResetPlaybackTime();
        CurrentStepTitle = "선택된 순서 없음";
        CurrentStepText = string.Empty;
        CurrentStepPlaybackText = string.Empty;
        CurrentStepTextKind = "안내문";
        IsGuideOriginalVisible = false;
        HasCurrentStepOriginalScript = false;
        StepCounterText = "0 / 0";
        NextStepButtonText = "다음";
        StatusText = statusText;
        LogUtils.Info($"Presentation state reset. Status={statusText}");
    }
}
