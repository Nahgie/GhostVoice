using CommunityToolkit.Mvvm.Input;
using GhostVoice.Models;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    [RelayCommand]
    private void AddStep()
    {
        LogUtils.UserAction($"Add step requested. ProfileId={SelectedProfile?.Id}");
        if (SelectedProfile is null)
        {
            LogUtils.Warning("Add step blocked. No profile selected.");
            StatusText = "프로필을 선택하세요.";
            return;
        }

        RemoveDraftStep();

        VoiceScriptStep draftStep = new()
        {
            Id = DraftStepId,
            ProfileId = SelectedProfile.Id,
            SortOrder = Steps.Count + 1,
            Title = "새 순서",
            ScriptText = string.Empty,
            OriginalScriptText = string.Empty,
            AutoPlayNext = false,
            CreatedAt = DateTime.Now,
            UpdatedAt = DateTime.Now,
            AudioStatusText = "작성 중",
        };

        Steps.Add(draftStep);
        SelectedStep = draftStep;
        StatusText = "새 순서를 작성하세요.";
        LogUtils.Info($"Draft step added. ProfileId={SelectedProfile.Id}, SortOrder={draftStep.SortOrder}");
    }

    [RelayCommand]
    private async Task SaveStep()
    {
        LogUtils.UserAction(
            $"Step save requested. ProfileId={SelectedProfile?.Id}, StepId={SelectedStep?.Id}, AutoPlayNext={StepAutoPlayNext}, Title={LogUtils.TrimForLog(StepTitle)}, ScriptLength={StepScript.Length}, OriginalLength={StepOriginalScript.Length}");
        if (SelectedProfile is null || !ValidateStepInput())
            return;

        VoiceProfile profile = SelectedProfile.Profile;

        if (SelectedStep is null || SelectedStep.Id == DraftStepId)
        {
            VoiceScriptStep createdStep = DBUtils.CreateStep(
                SelectedProfile.Id,
                StepTitle,
                StepScript,
                StepOriginalScript,
                StepAutoPlayNext);
            ReloadProfiles(SelectedProfile.Id);
            ReloadSteps(createdStep.Id);
            await PrepareSavedStepAudioAsync(profile, createdStep, "새 순서를 저장했고 음성도 준비했습니다.");
            LogUtils.Info($"New step save completed. StepId={createdStep.Id}, ProfileId={SelectedProfile.Id}");
            return;
        }

        SelectedStep.Title = StepTitle;
        SelectedStep.ScriptText = StepScript;
        SelectedStep.OriginalScriptText = StepOriginalScript;
        SelectedStep.AutoPlayNext = StepAutoPlayNext;
        DBUtils.UpdateStep(SelectedStep);
        VoiceScriptStep savedStep = SelectedStep;
        await PrepareSavedStepAudioAsync(profile, savedStep, "순서를 저장했고 음성도 준비했습니다.");
        ReloadSteps(savedStep.Id);
        LogUtils.Info($"Step save completed. StepId={savedStep.Id}, ProfileId={savedStep.ProfileId}");
    }

    [RelayCommand]
    private void DeleteStep()
    {
        LogUtils.UserAction($"Step delete requested. StepId={SelectedStep?.Id}, Title={LogUtils.TrimForLog(SelectedStep?.Title)}");
        if (SelectedStep is null)
            return;

        if (SelectedStep.Id == DraftStepId)
        {
            RemoveDraftStep();
            ClearStepTextFields();
            StatusText = "새 순서 작성을 취소했습니다.";
            LogUtils.UserAction("Draft step canceled.");
            return;
        }

        MessageBoxResult result = HcMessageBox.Show(
            $"'{SelectedStep.Title}' 순서를 삭제할까요?",
            "순서 삭제",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            StatusText = "순서 삭제를 취소했습니다.";
            LogUtils.UserAction($"Step delete canceled. StepId={SelectedStep.Id}");
            return;
        }

        int deletedStepId = SelectedStep.Id;
        DBUtils.DeleteStep(SelectedStep.Id);
        ReloadSteps();
        ReloadProfiles(SelectedProfile?.Id);
        StatusText = "순서를 삭제했습니다.";
        LogUtils.Info($"Step delete completed. StepId={deletedStepId}");
    }

    [RelayCommand]
    private void MoveStepUp()
    {
        LogUtils.UserAction($"Move step up requested. StepId={SelectedStep?.Id}");
        MoveSelectedStep(-1);
    }

    [RelayCommand]
    private void MoveStepDown()
    {
        LogUtils.UserAction($"Move step down requested. StepId={SelectedStep?.Id}");
        MoveSelectedStep(1);
    }

    private void MoveSelectedStep(int direction)
    {
        if (SelectedProfile is null || SelectedStep is null)
        {
            LogUtils.Warning($"Step move blocked. Direction={direction}, ProfileId={SelectedProfile?.Id}, StepId={SelectedStep?.Id}");
            return;
        }

        if (SelectedStep.Id == DraftStepId)
        {
            StatusText = "저장 전 순서는 이동할 수 없습니다.";
            LogUtils.Warning("Step move blocked. Draft step cannot be moved.");
            return;
        }

        int stepId = SelectedStep.Id;
        DBUtils.MoveStep(SelectedProfile.Id, stepId, direction);
        ReloadSteps(stepId);
        LogUtils.Info($"Step move completed. ProfileId={SelectedProfile.Id}, StepId={stepId}, Direction={direction}");
    }

    private void RefreshStepAudioStatuses()
    {
        if (SelectedProfile is null)
            return;

        HashSet<string> preparedCacheKeys = LoadPreparedAudioCacheKeys(SelectedProfile.Profile, Steps);
        foreach (VoiceScriptStep step in Steps)
            ApplyAudioStatus(step, SelectedProfile.Profile, preparedCacheKeys);

        if (SelectedStep is not null)
            CurrentStepAudioStatusText = SelectedStep.AudioStatusText;
    }

    private static void ApplyAudioStatus(
        VoiceScriptStep step,
        VoiceProfile profile,
        IReadOnlySet<string> preparedCacheKeys)
    {
        if (step.Id == DraftStepId)
        {
            step.AudioStatusText = "작성 중";
            return;
        }

        if (string.IsNullOrWhiteSpace(step.ScriptText))
        {
            step.AudioStatusText = "안내문 없음";
            return;
        }

        string cacheKey = DBUtils.CreateAudioCacheKey(profile.LanguageCode, profile.VoiceName, step.ScriptText);
        bool isReady = preparedCacheKeys.Contains(cacheKey);
        step.AudioStatusText = isReady ? "음성 준비됨" : "준비 필요";
    }

    private static HashSet<string> LoadPreparedAudioCacheKeys(
        VoiceProfile profile,
        IEnumerable<VoiceScriptStep> steps) =>
        DBUtils.GetPreparedAudioCacheKeys(
            profile.LanguageCode,
            profile.VoiceName,
            steps.Select(step => step.ScriptText));

    private void RemoveDraftStep()
    {
        VoiceScriptStep? draftStep = Steps.FirstOrDefault(step => step.Id == DraftStepId);
        if (draftStep is null)
            return;

        bool wasSelected = SelectedStep?.Id == DraftStepId;
        Steps.Remove(draftStep);

        if (wasSelected)
            SelectedStep = Steps.FirstOrDefault();

        LogUtils.Info("Draft step removed.");
    }

    private bool ValidateStepInput()
    {
        if (!string.IsNullOrWhiteSpace(StepTitle) &&
            !string.IsNullOrWhiteSpace(StepScript))
            return true;

        StatusText = "순서 제목과 안내문을 입력하세요.";
        LogUtils.Warning(
            $"Step validation failed. TitleEmpty={string.IsNullOrWhiteSpace(StepTitle)}, ScriptEmpty={string.IsNullOrWhiteSpace(StepScript)}");
        return false;
    }

    private void ReloadSteps(int? selectStepId = null)
    {
        Steps.Clear();

        if (SelectedProfile is null)
        {
            SelectedStep = null;
            return;
        }

        List<VoiceScriptStep> steps = DBUtils.GetSteps(SelectedProfile.Id);
        HashSet<string> preparedCacheKeys = LoadPreparedAudioCacheKeys(SelectedProfile.Profile, steps);
        foreach (VoiceScriptStep step in steps)
        {
            ApplyAudioStatus(step, SelectedProfile.Profile, preparedCacheKeys);
            Steps.Add(step);
        }

        SelectedStep = selectStepId is null
            ? Steps.FirstOrDefault()
            : Steps.FirstOrDefault(step => step.Id == selectStepId) ?? Steps.FirstOrDefault();
        LogUtils.Info($"Steps reloaded. ProfileId={SelectedProfile.Id}, Count={Steps.Count}, SelectedStepId={SelectedStep?.Id}");
    }
}
