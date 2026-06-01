global using HcMessageBox = HandyControl.Controls.MessageBox;
using GhostVoice.Utils;
using System.Windows;

namespace GhostVoice;

public sealed partial class App : Application
{
    private const string SingleInstanceMutexName = @"Global\GhostVoice";

    private Mutex? singleInstanceMutex;
    private bool ownsSingleInstanceMutex;
    private bool isLoggerInitialized;

    protected override void OnStartup(StartupEventArgs e)
    {
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        InitializeLogger();

        if (!AcquireSingleInstance())
            return;

        base.OnStartup(e);
        ShowMainWindow();
        LogUtils.Info("Application startup completed.");
    }

    protected override void OnExit(ExitEventArgs e)
    {
        if (isLoggerInitialized)
        {
            LogUtils.UserAction($"Application exit requested. ExitCode={e.ApplicationExitCode}");
            LogUtils.Shutdown();
        }

        ReleaseSingleInstance();
        base.OnExit(e);
    }

    private void InitializeLogger()
    {
        LogUtils.Initialize();
        isLoggerInitialized = true;
        ConfigureExceptionLogging();
        LogUtils.UserAction("Application startup requested.");
    }

    private bool AcquireSingleInstance()
    {
        singleInstanceMutex = new Mutex(true, SingleInstanceMutexName, out ownsSingleInstanceMutex);
        if (ownsSingleInstanceMutex)
            return true;

        LogUtils.Warning("Application startup blocked. Another instance is already running.");
        HcMessageBox.Show(
            "GhostVoice가 이미 실행 중입니다.",
            "이미 실행 중",
            MessageBoxButton.OK,
            MessageBoxImage.Information);

        singleInstanceMutex.Dispose();
        singleInstanceMutex = null;
        Shutdown();
        return false;
    }

    private void ShowMainWindow()
    {
        MainWindow = new MainWindow();
        MainWindow.Show();
        ShutdownMode = ShutdownMode.OnMainWindowClose;
    }

    private void ReleaseSingleInstance()
    {
        if (ownsSingleInstanceMutex)
            singleInstanceMutex?.ReleaseMutex();

        singleInstanceMutex?.Dispose();
    }
}
