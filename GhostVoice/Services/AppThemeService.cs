using HandyControl.Themes;
using GhostVoice.Utils;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Media;

namespace GhostVoice.Services;

public static class AppThemeService
{
    private static readonly (string Key, string Color)[] DarkPalette =
    [
        ("PageBackgroundBrush", "#202124"),
        ("SurfaceBrush", "#2A2B2F"),
        ("SurfaceAltBrush", "#25262A"),
        ("SurfaceBorderBrush", "#3A3B40"),
        ("TextPrimaryBrush", "#F2F3F5"),
        ("TextMutedBrush", "#B7BAC3"),
        ("TextSubtleBrush", "#8D9098"),
        ("ButtonBackgroundBrush", "#6F93B8"),
        ("ButtonHoverBrush", "#7EA2C7"),
        ("ButtonPressedBrush", "#55799F"),
        ("ButtonForegroundBrush", "#FFFFFF"),
        ("EditActionBrush", "#6D8FB8"),
        ("EditActionHoverBrush", "#7EA0C8"),
        ("PlayActionBrush", "#6FA982"),
        ("PlayActionHoverBrush", "#81BA94"),
        ("DeleteActionBrush", "#C86963"),
        ("DeleteActionHoverBrush", "#D97872"),
        ("MutedButtonBackgroundBrush", "#36373C"),
        ("SelectionBrush", "#344457"),
        ("DangerBrush", "#D85A52"),
        ("DangerHoverBrush", "#E06A63"),
        ("PlayerBackgroundBrush", "#18191D"),
        ("PlayerSurfaceBrush", "#303137"),
        ("PlayerTextBrush", "#F2F3F5"),
        ("PlayerMutedBrush", "#B7BAC3"),
    ];

    private static readonly (string Key, string Color)[] LightPalette =
    [
        ("PageBackgroundBrush", "#F3F3F5"),
        ("SurfaceBrush", "#FAFAFB"),
        ("SurfaceAltBrush", "#EEEFF2"),
        ("SurfaceBorderBrush", "#DCDDE2"),
        ("TextPrimaryBrush", "#1D1D1F"),
        ("TextMutedBrush", "#6E6E73"),
        ("TextSubtleBrush", "#A1A1A6"),
        ("ButtonBackgroundBrush", "#4F7FA8"),
        ("ButtonHoverBrush", "#416F96"),
        ("ButtonPressedBrush", "#345D80"),
        ("ButtonForegroundBrush", "#FFFFFF"),
        ("EditActionBrush", "#5F7FA6"),
        ("EditActionHoverBrush", "#4D6E94"),
        ("PlayActionBrush", "#5E8F72"),
        ("PlayActionHoverBrush", "#4D7D61"),
        ("DeleteActionBrush", "#B85D58"),
        ("DeleteActionHoverBrush", "#A34D49"),
        ("MutedButtonBackgroundBrush", "#ECEEF2"),
        ("SelectionBrush", "#E8EEF4"),
        ("DangerBrush", "#D85A52"),
        ("DangerHoverBrush", "#BF4943"),
        ("PlayerBackgroundBrush", "#2B2C31"),
        ("PlayerSurfaceBrush", "#383A40"),
        ("PlayerTextBrush", "#F2F3F5"),
        ("PlayerMutedBrush", "#B7BAC3"),
    ];

    public static void Apply(Window window, bool isDarkMode)
    {
        ApplyHandyControlTheme(window, isDarkMode);

        foreach ((string key, string color) in isDarkMode ? DarkPalette : LightPalette)
            window.Resources[key] = CreateFrozenBrush(color);

        LogUtils.Info($"Theme applied. IsDarkMode={isDarkMode}");
    }

    public static bool IsWindowsAppDarkMode()
    {
        try
        {
            const string personalizeKey = @"Software\Microsoft\Windows\CurrentVersion\Themes\Personalize";
            using RegistryKey? key = Registry.CurrentUser.OpenSubKey(personalizeKey);
            object? value = key?.GetValue("AppsUseLightTheme");
            bool isDarkMode = value is int appsUseLightTheme && appsUseLightTheme == 0;
            LogUtils.Info($"Windows app theme detected. IsDarkMode={isDarkMode}");
            return isDarkMode;
        }
        catch (Exception exception)
        {
            LogUtils.Error("Windows app theme detection failed.", exception);
            return false;
        }
    }

    private static SolidColorBrush CreateFrozenBrush(string color)
    {
        SolidColorBrush brush = new((Color)ColorConverter.ConvertFromString(color));
        brush.Freeze();
        return brush;
    }

    private static void ApplyHandyControlTheme(Window window, bool isDarkMode)
    {
        ApplicationTheme applicationTheme = isDarkMode ? ApplicationTheme.Dark : ApplicationTheme.Light;
        ElementTheme elementTheme = isDarkMode ? ElementTheme.Dark : ElementTheme.Light;

        foreach (ThemeResources themeResources in Application.Current.Resources.MergedDictionaries.OfType<ThemeResources>())
            themeResources.RequestedTheme = applicationTheme;

        ThemeManager.SetRequestedTheme(window, elementTheme);
    }
}
