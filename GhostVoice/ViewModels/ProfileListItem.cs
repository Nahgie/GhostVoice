using GhostVoice.Models;
using GhostVoice.Services;

namespace GhostVoice.ViewModels;

public sealed class ProfileListItem(VoiceProfile profile, int stepCount)
{
    public VoiceProfile Profile { get; } = profile;
    public int Id => Profile.Id;
    public string Name => Profile.Name;
    public string LanguageName => EdgeTtsVoiceCatalog.FindLanguage(Profile.LanguageCode).DisplayName;
    public string VoiceName => EdgeTtsVoiceCatalog.FindVoice(Profile.LanguageCode, Profile.VoiceName).DisplayName;
    public int StepCount => stepCount;
    public string StepCountText => $"{stepCount:N0}개 순서";
}
