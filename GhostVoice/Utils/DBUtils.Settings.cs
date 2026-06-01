using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;
using System.Globalization;
using System.Text.Json;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    private const string DarkModeSettingKey = "IsDarkMode";
    private const string VoiceCatalogSettingKey = "EdgeTtsVoiceCatalog";

    public static bool? LoadDarkMode()
    {
        using DataConnection db = CreateConnection();
        string? value = db.GetTable<AppSetting>()
            .Where(setting => setting.Key == DarkModeSettingKey)
            .Select(setting => setting.Value)
            .FirstOrDefault();

        bool? result = bool.TryParse(value, out bool isDarkMode) ? isDarkMode : null;
        LogUtils.Info($"Dark mode setting loaded. HasValue={result is not null}, IsDarkMode={result}");
        return result;
    }

    public static void SaveDarkMode(bool isDarkMode)
    {
        lock (WriteLock)
        {
            using DataConnection db = CreateConnection();
            db.GetTable<AppSetting>().Delete(setting => setting.Key == DarkModeSettingKey);
            db.Insert(new AppSetting
            {
                Key = DarkModeSettingKey,
                Value = isDarkMode.ToString(CultureInfo.InvariantCulture),
                UpdatedAt = DateTime.Now,
            });
            LogUtils.Info($"Dark mode setting saved. IsDarkMode={isDarkMode}");
        }
    }

    public static IReadOnlyList<TtsLanguageOption> LoadVoiceCatalog()
    {
        using DataConnection db = CreateConnection();
        string? value = db.GetTable<AppSetting>()
            .Where(setting => setting.Key == VoiceCatalogSettingKey)
            .Select(setting => setting.Value)
            .FirstOrDefault();

        if (string.IsNullOrWhiteSpace(value))
            return [];

        try
        {
            List<TtsLanguageOption> languages = JsonSerializer.Deserialize<List<TtsLanguageOption>>(value, JsonOptions) ?? [];
            LogUtils.Info($"Voice catalog loaded from settings. Count={languages.Count}");
            return languages;
        }
        catch (JsonException)
        {
            LogUtils.Warning("Voice catalog setting was invalid and will be ignored.");
            return [];
        }
    }

    public static void SaveVoiceCatalog(IReadOnlyList<TtsLanguageOption> languages)
    {
        if (languages.Count == 0)
            return;

        string value = JsonSerializer.Serialize(languages, JsonOptions);

        lock (WriteLock)
        {
            using DataConnection db = CreateConnection();
            db.GetTable<AppSetting>().Delete(setting => setting.Key == VoiceCatalogSettingKey);
            db.Insert(new AppSetting
            {
                Key = VoiceCatalogSettingKey,
                Value = value,
                UpdatedAt = DateTime.Now,
            });
            LogUtils.Info($"Voice catalog saved to settings. Count={languages.Count}");
        }
    }
}
