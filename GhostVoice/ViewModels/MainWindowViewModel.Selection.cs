using GhostVoice.Models;
using GhostVoice.Utils;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    partial void OnSelectedLanguageChanged(TtsLanguageOption value)
    {
        if (value is null)
        {
            LogUtils.Info("Language selection was temporarily cleared.");
            return;
        }

        if (isRefreshingLanguageOptions)
            return;

        RefreshVoiceOptions(value);
        LogUtils.UserAction($"Language selected. Code={value.Code}, DisplayName={value.DisplayName}");
    }

    partial void OnSelectedProfileChanged(ProfileListItem? value)
    {
        LogUtils.UserAction($"Profile selected. Id={value?.Id}, Name={LogUtils.TrimForLog(value?.Name)}");
        EndPresentation();
        LoadProfileEditor(value);
        ReloadSteps();
    }

    partial void OnSelectedStepChanged(VoiceScriptStep? value)
    {
        LogUtils.UserAction($"Step selected. Id={value?.Id}, Title={LogUtils.TrimForLog(value?.Title)}");
        if (value?.Id == DraftStepId)
        {
            StepTitle = string.Empty;
            StepScript = string.Empty;
            StepAutoPlayNext = false;
            return;
        }

        StepTitle = value?.Title ?? string.Empty;
        StepScript = value?.ScriptText ?? string.Empty;
        StepAutoPlayNext = value?.AutoPlayNext ?? false;
        CurrentStepAudioStatusText = value?.AudioStatusText ?? "음성 확인 필요";

        if (!IsPresentationActive || value is null)
            return;

        int index = presentationSteps.FindIndex(step => step.Id == value.Id);
        if (index < 0 || index == presentationIndex)
            return;

        presentationIndex = index;
        ShowCurrentStep();
    }
}
