using GhostVoice.Utils;
using System.Diagnostics;
using System.Windows;

namespace GhostVoice;

public sealed partial class MainWindow
{

    private void ThemeButton_Click(object sender, RoutedEventArgs e)
    {
        LogUtils.UserAction("Theme toggle button clicked.");
        viewModel.IsDarkMode = !viewModel.IsDarkMode;
    }

    private void DeveloperGitHubButton_Click(object sender, RoutedEventArgs e)
    {
        LogUtils.UserAction("Developer GitHub button clicked.");
        try
        {
            OpenUrl(DeveloperGitHubUrl);
            LogUtils.Info($"Developer GitHub opened. Url={DeveloperGitHubUrl}");
        }
        catch (Exception exception)
        {
            LogUtils.Error("Developer GitHub open failed.", exception);
            HcMessageBox.Warning(exception.Message, "GitHub 열기 실패");
        }
    }

    private void VersionButton_Click(object sender, RoutedEventArgs e)
    {
        LogUtils.UserAction("Version button clicked.");
        LogUtils.Info($"Application version shown. Version={AppVersionText}");
        HcMessageBox.Info($"GhostVoice {AppVersionText}", "앱 버전");
    }

    private static void OpenUrl(string url) =>
        Process.Start(new ProcessStartInfo
        {
            FileName = url,
            UseShellExecute = true,
        });
}
