using CommunityToolkit.Mvvm.Input;
using GhostVoice.Models;
using GhostVoice.Services;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{

    [RelayCommand]
    private void NewProfile()
    {
        LogUtils.UserAction("New profile command executed.");
        SelectedProfile = null;
        ProfileName = string.Empty;
        SelectedLanguage = EdgeTtsVoiceCatalog.DefaultLanguage;
        SelectedVoice = EdgeTtsVoiceCatalog.FindVoice(CurrentSelectedLanguage.Code, "auto");
        Steps.Clear();
        StepTitle = string.Empty;
        StepScript = string.Empty;
        StepOriginalScript = string.Empty;
        SetStepEditingText(string.Empty);
        ShowProfileSetup();
        StatusText = "새 프로필에 필요한 정보를 입력하세요.";
    }

    [RelayCommand]
    private void CancelProfileSetup()
    {
        LogUtils.UserAction("Profile setup canceled.");
        ShowHome();
        StatusText = "프로필 추가를 취소했습니다.";
    }

    [RelayCommand]
    private async Task PreviewSelectedVoice()
    {
        TtsLanguageOption language = CurrentSelectedLanguage;
        TtsVoiceOption voice = CurrentSelectedVoice;
        LogUtils.UserAction(
            $"Profile voice preview requested. Language={language.Code}, Voice={voice.Name}");
        await GenerateAndPlayEdgeTtsAsync(
            SampleTextCatalog.GetForLanguage(language.Code),
            language.Code,
            voice.Name,
            "샘플 음성 생성 중...",
            "샘플 음성 재생 중");
    }

    [RelayCommand]
    private void SaveInitialProfile()
    {
        TtsLanguageOption language = CurrentSelectedLanguage;
        TtsVoiceOption voice = CurrentSelectedVoice;
        LogUtils.UserAction(
            $"Initial profile save requested. Name={LogUtils.TrimForLog(ProfileName)}, Language={language.Code}, Voice={voice.Name}");
        if (!ValidateProfileInput())
            return;

        VoiceProfile profile = DBUtils.CreateProfile(
            ProfileName,
            language.Code,
            language.DisplayName,
            voice.Name);

        ReloadProfiles(profile.Id);
        ShowHome();
        StatusText = "프로필을 저장했습니다. 홈에서 프로필을 열어 안내문을 작성하세요.";
        LogUtils.Info($"Initial profile save completed. Id={profile.Id}");
    }

    [RelayCommand]
    private void OpenScriptEditor(ProfileListItem? profile)
    {
        LogUtils.UserAction($"Script editor open requested. ProfileId={profile?.Id}, Name={LogUtils.TrimForLog(profile?.Name)}");
        if (profile is null)
            return;

        SelectedProfile = profile;
        ReloadSteps();
        ShowScriptEditor();
        StatusText = "안내문 작성 화면";
    }

    [RelayCommand]
    private void BackHomeFromEditor()
    {
        LogUtils.UserAction($"Back home from editor requested. ProfileId={SelectedProfile?.Id}");
        ReloadProfiles(SelectedProfile?.Id);
        ShowHome();
        StatusText = "홈으로 돌아왔습니다.";
    }

    [RelayCommand]
    private void DeleteProfile(ProfileListItem? profile)
    {
        ProfileListItem? targetProfile = profile ?? SelectedProfile;
        LogUtils.UserAction($"Profile delete requested. ProfileId={targetProfile?.Id}, Name={LogUtils.TrimForLog(targetProfile?.Name)}");
        if (targetProfile is null)
            return;

        MessageBoxResult result = HcMessageBox.Show(
            $"'{targetProfile.Name}' 프로필과 이 안에 저장된 안내문, 음성을 모두 삭제할까요?",
            "프로필 삭제",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning);

        if (result != MessageBoxResult.Yes)
        {
            LogUtils.UserAction($"Profile delete canceled. ProfileId={targetProfile.Id}");
            return;
        }

        StopEdgeTts();
        if (SelectedProfile?.Id == targetProfile.Id)
            EndPresentation();

        DBUtils.DeleteProfile(targetProfile.Id);
        ReloadProfiles();
        Steps.Clear();
        StatusText = "프로필을 삭제했습니다.";
        LogUtils.Info($"Profile delete completed. ProfileId={targetProfile.Id}");
    }

    private bool ValidateProfileInput()
    {
        TtsVoiceOption voice = CurrentSelectedVoice;
        if (!string.IsNullOrWhiteSpace(ProfileName) &&
            !string.IsNullOrWhiteSpace(voice.Name))
            return true;

        StatusText = "프로필 이름과 목소리를 선택하세요.";
        LogUtils.Warning(
            $"Profile validation failed. NameEmpty={string.IsNullOrWhiteSpace(ProfileName)}, VoiceEmpty={string.IsNullOrWhiteSpace(voice.Name)}");
        return false;
    }
}
