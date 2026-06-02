using GhostVoice.Models;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    partial void OnStepScriptChanged(string value)
    {
        if (!IsEditingOriginalScript)
            SetStepEditingText(value);
    }

    partial void OnStepOriginalScriptChanged(string value)
    {
        if (IsEditingOriginalScript)
            SetStepEditingText(value);

        RefreshCurrentStepDisplayText();
    }

    partial void OnIsEditingOriginalScriptChanged(bool value)
    {
        RefreshEditorScriptMode();
        SetStepEditingText(value ? StepOriginalScript : StepScript);
    }

    partial void OnIsGuideOriginalVisibleChanged(bool value) => RefreshCurrentStepDisplayText();

    private void LoadStepTextFields(VoiceScriptStep? step)
    {
        StepTitle = step?.Title ?? string.Empty;
        StepScript = step?.ScriptText ?? string.Empty;
        StepOriginalScript = step?.OriginalScriptText ?? string.Empty;
        StepAutoPlayNext = step?.AutoPlayNext ?? false;
        SetStepEditingText(IsEditingOriginalScript ? StepOriginalScript : StepScript);
    }

    private void ClearStepTextFields()
    {
        StepTitle = string.Empty;
        StepScript = string.Empty;
        StepOriginalScript = string.Empty;
        StepAutoPlayNext = false;
        SetStepEditingText(string.Empty);
    }

    private void RefreshEditorScriptMode()
    {
        EditorScriptLabel = IsEditingOriginalScript ? "원문" : "안내문";
        EditorScriptModeText = IsEditingOriginalScript ? "원문 작성" : "안내문 작성";
        EditorScriptPlaceholder = IsEditingOriginalScript
            ? "기준이 되는 한국어 원문을 입력하세요"
            : "실제로 재생할 안내문을 입력하세요";
    }

    private void SetStepEditingText(string value) =>
        SetProperty(ref stepEditingText, value, nameof(StepEditingText));

    private void RefreshCurrentStepDisplayText()
    {
        if (presentationIndex < 0 || presentationIndex >= presentationSteps.Count)
        {
            CurrentStepText = string.Empty;
            CurrentStepPlaybackText = string.Empty;
            CurrentStepTextKind = "안내문";
            HasCurrentStepOriginalScript = false;
            return;
        }

        VoiceScriptStep step = presentationSteps[presentationIndex];
        bool hasOriginal = !string.IsNullOrWhiteSpace(step.OriginalScriptText);

        CurrentStepPlaybackText = step.ScriptText;
        HasCurrentStepOriginalScript = hasOriginal;

        if (!hasOriginal)
        {
            CurrentStepText = step.ScriptText;
            CurrentStepTextKind = "안내문";
            if (IsGuideOriginalVisible)
                IsGuideOriginalVisible = false;
            return;
        }

        if (IsGuideOriginalVisible && hasOriginal)
        {
            CurrentStepText = step.OriginalScriptText;
            CurrentStepTextKind = "원문";
            return;
        }

        CurrentStepText = step.ScriptText;
        CurrentStepTextKind = "안내문";
    }
}
