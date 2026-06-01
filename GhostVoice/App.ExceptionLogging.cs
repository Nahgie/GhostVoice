using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice;

public partial class App
{
    private void ConfigureExceptionLogging()
    {
        DispatcherUnhandledException += (_, args) =>
        {
            LogUtils.Error("Unhandled dispatcher exception.", args.Exception);
            ShowFatalErrorMessage(args.Exception);
            args.Handled = true;
            Shutdown(1);
        };

        AppDomain.CurrentDomain.UnhandledException += (_, args) =>
            LogUtils.Error("Unhandled application domain exception.", args.ExceptionObject as Exception);

        TaskScheduler.UnobservedTaskException += (_, args) =>
        {
            LogUtils.Error("Unobserved task exception.", args.Exception);
            args.SetObserved();
        };
    }

    private static void ShowFatalErrorMessage(Exception exception)
    {
        try
        {
            HcMessageBox.Show(
                $"처리 중 문제가 발생해 앱을 종료합니다.\n\n{exception.Message}",
                "오류",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
        }
        catch (Exception messageException)
        {
            LogUtils.Error("Fatal error message display failed.", messageException);
        }
    }
}
