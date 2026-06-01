using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice.ViewModels;

public sealed partial class MainWindowViewModel
{
    private void ShowHome()
    {
        StopEdgeTts();
        HomeVisibility = Visibility.Visible;
        ProfileSetupVisibility = Visibility.Collapsed;
        ScriptEditorVisibility = Visibility.Collapsed;
        GuideVisibility = Visibility.Collapsed;
        SetTitleBarNavigation(isBackVisible: false);
        LogUtils.Info("Home view shown.");
    }

    private void ShowProfileSetup()
    {
        StopEdgeTts();
        HomeVisibility = Visibility.Collapsed;
        ProfileSetupVisibility = Visibility.Visible;
        ScriptEditorVisibility = Visibility.Collapsed;
        GuideVisibility = Visibility.Collapsed;
        SetTitleBarNavigation(isBackVisible: true);
        LogUtils.Info("Profile setup view shown.");
    }

    private void ShowScriptEditor()
    {
        StopEdgeTts();
        HomeVisibility = Visibility.Collapsed;
        ProfileSetupVisibility = Visibility.Collapsed;
        ScriptEditorVisibility = Visibility.Visible;
        GuideVisibility = Visibility.Collapsed;
        SetTitleBarNavigation(isBackVisible: true);
        LogUtils.Info($"Script editor view shown. ProfileId={SelectedProfile?.Id}");
    }

    private void ShowGuide()
    {
        StopEdgeTts();
        HomeVisibility = Visibility.Collapsed;
        ProfileSetupVisibility = Visibility.Collapsed;
        ScriptEditorVisibility = Visibility.Collapsed;
        GuideVisibility = Visibility.Visible;
        SetTitleBarNavigation(isBackVisible: true);
        LogUtils.Info($"Guide view shown. ProfileId={SelectedProfile?.Id}");
    }

    private void SetTitleBarNavigation(bool isBackVisible)
    {
        TitleBarBackVisibility = isBackVisible ? Visibility.Visible : Visibility.Collapsed;
        TitleBarBrandVisibility = isBackVisible ? Visibility.Collapsed : Visibility.Visible;
        LogUtils.Info($"Title bar navigation updated. IsBackVisible={isBackVisible}");
    }
}
