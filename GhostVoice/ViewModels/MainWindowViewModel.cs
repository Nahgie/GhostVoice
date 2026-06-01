using CommunityToolkit.Mvvm.ComponentModel;
using GhostVoice.Models;
using GhostVoice.Services;
using System.Collections.ObjectModel;
using System.Windows;
using System.Windows.Threading;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel : ObservableObject
{
    private const int DraftStepId = -1000;
    private const string VoiceCatalogRefreshStatusText = "새 목소리 목록을 확인하는 중...";
    private readonly EdgeTtsAudioService edgeTtsAudioService = new();
    private readonly DispatcherTimer playbackTimer = new()
    {
        Interval = TimeSpan.FromMilliseconds(250),
    };
    private List<VoiceScriptStep> presentationSteps = [];
    private int presentationIndex = -1;
    private bool isHandlingPlaybackCompletion;
    private bool isRefreshingLanguageOptions;
    private CancellationTokenSource? ttsCancellationTokenSource;
    private CancellationTokenSource? voiceCatalogRefreshCancellationTokenSource;

    public MainWindowViewModel()
    {
        RefreshLanguageOptions(EdgeTtsVoiceCatalog.DefaultLanguage.Code);
        playbackTimer.Tick += (_, _) => RefreshPlaybackTime();
    }

    public ObservableCollection<ProfileListItem> Profiles { get; } = [];
    public ObservableCollection<VoiceScriptStep> Steps { get; } = [];
    public ObservableCollection<TtsVoiceOption> VoiceOptions { get; } = [];
    public ObservableCollection<TtsLanguageOption> LanguageOptions { get; } = [];

    private TtsLanguageOption CurrentSelectedLanguage =>
        SelectedLanguage is null ? EdgeTtsVoiceCatalog.DefaultLanguage : SelectedLanguage;

    private TtsVoiceOption CurrentSelectedVoice =>
        EdgeTtsVoiceCatalog.FindVoice(CurrentSelectedLanguage.Code, SelectedVoice?.Name ?? "auto");

    [ObservableProperty] private ProfileListItem? selectedProfile;
    [ObservableProperty] private VoiceScriptStep? selectedStep;
    [ObservableProperty] private TtsLanguageOption selectedLanguage = EdgeTtsVoiceCatalog.DefaultLanguage;
    [ObservableProperty] private TtsVoiceOption selectedVoice = EdgeTtsVoiceCatalog.DefaultVoice;
    [ObservableProperty] private string profileName = string.Empty;
    [ObservableProperty] private string stepTitle = string.Empty;
    [ObservableProperty] private string stepScript = string.Empty;
    [ObservableProperty] private bool stepAutoPlayNext;
    [ObservableProperty] private string statusText = "준비됨";
    [ObservableProperty] private bool isTtsReady;
    [ObservableProperty] private bool isPresentationActive;
    [ObservableProperty] private string currentStepTitle = "선택된 순서 없음";
    [ObservableProperty] private string currentStepText = string.Empty;
    [ObservableProperty] private string stepCounterText = "0 / 0";
    [ObservableProperty] private string audioPositionText = "0:00";
    [ObservableProperty] private string audioDurationText = "0:00";
    [ObservableProperty] private double audioProgressValue;
    [ObservableProperty] private Visibility playbackPlayVisibility = Visibility.Visible;
    [ObservableProperty] private Visibility playbackPauseVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility playbackResumeVisibility = Visibility.Collapsed;
    [ObservableProperty] private string nextStepButtonText = "다음";
    [ObservableProperty] private Visibility homeVisibility = Visibility.Visible;
    [ObservableProperty] private Visibility profileSetupVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility scriptEditorVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility guideVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility titleBarBrandVisibility = Visibility.Visible;
    [ObservableProperty] private Visibility titleBarBackVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility profileListVisibility = Visibility.Collapsed;
    [ObservableProperty] private Visibility emptyProfileVisibility = Visibility.Visible;
    [ObservableProperty] private bool isDarkMode;
    [ObservableProperty] private string currentStepAudioStatusText = "음성 확인 필요";

}
