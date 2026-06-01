using GhostVoice.Models;
using GhostVoice.Services;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    private void ReloadProfiles(int? selectProfileId = null)
    {
        int? currentId = selectProfileId ?? SelectedProfile?.Id;
        Profiles.Clear();

        foreach ((VoiceProfile profile, int stepCount) in DBUtils.GetProfilesWithStepCounts())
            Profiles.Add(new ProfileListItem(profile, stepCount));

        ProfileListVisibility = Profiles.Count > 0 ? Visibility.Visible : Visibility.Collapsed;
        EmptyProfileVisibility = Profiles.Count == 0 ? Visibility.Visible : Visibility.Collapsed;

        SelectedProfile = currentId is null
            ? Profiles.FirstOrDefault()
            : Profiles.FirstOrDefault(item => item.Id == currentId) ?? Profiles.FirstOrDefault();
        LogUtils.Info($"Profiles reloaded. Count={Profiles.Count}, SelectedProfileId={SelectedProfile?.Id}");
    }

    private void LoadProfileEditor(ProfileListItem? item)
    {
        if (item is null)
        {
            ProfileName = string.Empty;
            SelectedLanguage = EdgeTtsVoiceCatalog.DefaultLanguage;
            SelectedVoice = EdgeTtsVoiceCatalog.FindVoice(CurrentSelectedLanguage.Code, "auto");
            return;
        }

        VoiceProfile profile = item.Profile;
        ProfileName = profile.Name;
        SelectedLanguage = EdgeTtsVoiceCatalog.FindLanguage(profile.LanguageCode);
        SelectedVoice = EdgeTtsVoiceCatalog.FindVoice(profile.LanguageCode, profile.VoiceName);
        LogUtils.Info($"Profile editor loaded. ProfileId={profile.Id}, Language={profile.LanguageCode}, Voice={profile.VoiceName}");
    }

    private void RefreshLanguageOptions(string? selectedLanguageCode = null, string? selectedVoiceName = null)
    {
        LanguageOptions.Clear();
        foreach (TtsLanguageOption language in EdgeTtsVoiceCatalog.Languages)
            LanguageOptions.Add(language);

        string languageCode = selectedLanguageCode ?? EdgeTtsVoiceCatalog.DefaultLanguage.Code;
        isRefreshingLanguageOptions = true;
        try
        {
            SelectedLanguage = EdgeTtsVoiceCatalog.FindLanguage(languageCode);
        }
        finally
        {
            isRefreshingLanguageOptions = false;
        }

        RefreshVoiceOptions(SelectedLanguage, selectedVoiceName);
        LogUtils.Info(
            $"Language options refreshed. LanguageCount={LanguageOptions.Count}, SelectedLanguage={SelectedLanguage?.Code}, SelectedVoice={SelectedVoice?.Name}");
    }

    private void RefreshVoiceOptions(TtsLanguageOption? language, string? selectedVoiceName = null)
    {
        VoiceOptions.Clear();
        if (language is null)
            return;

        foreach (TtsVoiceOption voice in language.Voices)
            VoiceOptions.Add(voice);

        if (!string.IsNullOrWhiteSpace(selectedVoiceName))
        {
            SelectedVoice = EdgeTtsVoiceCatalog.FindVoice(language.Code, selectedVoiceName);
            LogUtils.Info($"Voice options refreshed. Language={language.Code}, VoiceCount={VoiceOptions.Count}, SelectedVoice={SelectedVoice?.Name}");
            return;
        }

        SelectedVoice = VoiceOptions.Count > 0
            ? VoiceOptions[0]
            : new TtsVoiceOption(string.Empty, string.Empty);
        LogUtils.Info($"Voice options refreshed. Language={language.Code}, VoiceCount={VoiceOptions.Count}, SelectedVoice={SelectedVoice?.Name}");
    }
}
