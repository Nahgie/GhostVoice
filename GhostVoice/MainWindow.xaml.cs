using GhostVoice.Services;
using GhostVoice.Utils;
using GhostVoice.ViewModels;
using HandyControl.Controls;
using System.ComponentModel;
using System.Reflection;
using System.Windows;

namespace GhostVoice;

public sealed partial class MainWindow : BlurWindow
{
    private const string DeveloperGitHubUrl = "https://github.com/Nahgie";

    private readonly MainWindowViewModel viewModel = new();

    private static string AppVersionText =>
        Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";

    public MainWindow()
    {
        InitializeComponent();

        DataContext = viewModel;
        viewModel.PropertyChanged += OnViewModelPropertyChanged;
        Loaded += MainWindow_Loaded;
        KeyDown += MainWindow_KeyDown;
        Closed += MainWindow_Closed;

        LogUtils.Info("Main window initialized.");
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        try
        {
            LogUtils.Info("Main window loading started.");
            viewModel.Initialize();
            bool? savedDarkMode = DBUtils.LoadDarkMode();
            viewModel.IsDarkMode = savedDarkMode ?? AppThemeService.IsWindowsAppDarkMode();
            ApplyTheme(viewModel.IsDarkMode);
            if (savedDarkMode is null)
                DBUtils.SaveDarkMode(viewModel.IsDarkMode);

            viewModel.InitializeTts();
            LogUtils.Info($"Main window loading completed. IsDarkMode={viewModel.IsDarkMode}");
        }
        catch (Exception exception)
        {
            LogUtils.Error("Main window loading failed.", exception);
            HcMessageBox.Show(
                $"앱을 시작하는 중 문제가 발생했습니다.\n\n{exception.Message}",
                "시작 실패",
                MessageBoxButton.OK,
                MessageBoxImage.Error);
            Application.Current.Shutdown(1);
        }
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(MainWindowViewModel.IsDarkMode))
            return;

        ApplyTheme(viewModel.IsDarkMode);
        DBUtils.SaveDarkMode(viewModel.IsDarkMode);
        LogUtils.UserAction($"Theme changed. IsDarkMode={viewModel.IsDarkMode}");
    }

    private void ApplyTheme(bool isDarkMode) => AppThemeService.Apply(this, isDarkMode);

    private void MainWindow_Closed(object? sender, EventArgs e)
    {
        LogUtils.Info("Main window closed.");
        viewModel.Shutdown();
    }
}
