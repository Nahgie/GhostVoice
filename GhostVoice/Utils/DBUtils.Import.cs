using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;
using System.IO;
using System.Text.Json;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    private static void ImportJsonProfilesIfNeeded(DataConnection db)
    {
        if (db.GetTable<VoiceProfile>().Any())
        {
            LogUtils.Info("JSON profile import skipped. Profiles already exist.");
            return;
        }

        List<ProfileDocument> documents = Directory.EnumerateFiles(DbDirectoryPath, "*.json")
            .Select(LoadJsonDocument)
            .OfType<ProfileDocument>()
            .Where(document => document.Profile.Id > 0)
            .ToList();

        if (documents.Count == 0)
        {
            LogUtils.Info("JSON profile import skipped. No profile documents found.");
            return;
        }

        using DataConnectionTransaction transaction = db.BeginTransaction();
        foreach (ProfileDocument document in documents)
        {
            db.InsertOrReplace(PrepareProfileForInsert(document.Profile));
            foreach (VoiceScriptStep step in document.Steps.OrderBy(step => step.SortOrder).ThenBy(step => step.Id))
                db.InsertOrReplace(PrepareStepForInsert(step));
        }

        transaction.Commit();
        LogUtils.Info($"JSON profile import completed. Count={documents.Count}");
    }

    private static ProfileDocument? LoadJsonDocument(string path)
    {
        try
        {
            return JsonSerializer.Deserialize<ProfileDocument>(File.ReadAllText(path), JsonOptions);
        }
        catch (Exception exception)
        {
            LogUtils.Error($"JSON profile import file read failed. Path={path}", exception);
            return null;
        }
    }

    private static VoiceProfile PrepareProfileForInsert(VoiceProfile profile)
    {
        if (profile.CreatedAt == default)
            profile.CreatedAt = DateTime.Now;
        if (profile.UpdatedAt == default)
            profile.UpdatedAt = DateTime.Now;

        return profile;
    }

    private static VoiceScriptStep PrepareStepForInsert(VoiceScriptStep step)
    {
        step.OriginalScriptText ??= string.Empty;

        if (step.CreatedAt == default)
            step.CreatedAt = DateTime.Now;
        if (step.UpdatedAt == default)
            step.UpdatedAt = DateTime.Now;

        return step;
    }

    private sealed class ProfileDocument
    {
        public VoiceProfile Profile { get; set; } = new();
        public List<VoiceScriptStep> Steps { get; set; } = [];
    }
}
