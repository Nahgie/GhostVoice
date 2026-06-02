using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    public static List<VoiceScriptStep> GetSteps(int profileId)
    {
        using DataConnection db = CreateConnection();
        List<VoiceScriptStep> steps = GetStepRows(db, profileId);
        LogUtils.Info($"Steps loaded. ProfileId={profileId}, Count={steps.Count}");
        return steps;
    }

    public static VoiceScriptStep CreateStep(
        int profileId,
        string title,
        string scriptText,
        string originalScriptText,
        bool autoPlayNext)
    {
        lock (WriteLock)
        {
            DateTime now = DateTime.Now;
            using DataConnection db = CreateConnection();

            VoiceScriptStep step = new()
            {
                ProfileId = profileId,
                SortOrder = GetNextSortOrder(db, profileId),
                Title = title.Trim(),
                ScriptText = scriptText.Trim(),
                OriginalScriptText = originalScriptText.Trim(),
                AutoPlayNext = autoPlayNext,
                CreatedAt = now,
                UpdatedAt = now,
            };

            step.Id = db.InsertWithInt32Identity(step);
            LogUtils.UserAction(
                $"Step created. Id={step.Id}, ProfileId={profileId}, SortOrder={step.SortOrder}, AutoPlayNext={step.AutoPlayNext}, Title={LogUtils.TrimForLog(step.Title)}, ScriptLength={step.ScriptText.Length}, OriginalLength={step.OriginalScriptText.Length}");
            return step;
        }
    }

    public static void UpdateStep(VoiceScriptStep step)
    {
        lock (WriteLock)
        {
            step.Title = step.Title.Trim();
            step.ScriptText = step.ScriptText.Trim();
            step.OriginalScriptText = step.OriginalScriptText.Trim();
            step.UpdatedAt = DateTime.Now;

            using DataConnection db = CreateConnection();
            db.Update(step);
            LogUtils.UserAction(
                $"Step updated. Id={step.Id}, ProfileId={step.ProfileId}, SortOrder={step.SortOrder}, AutoPlayNext={step.AutoPlayNext}, Title={LogUtils.TrimForLog(step.Title)}, ScriptLength={step.ScriptText.Length}, OriginalLength={step.OriginalScriptText.Length}");
        }
    }

    public static void DeleteStep(int stepId)
    {
        lock (WriteLock)
        {
            using DataConnection db = CreateConnection();
            int? profileId = db.GetTable<VoiceScriptStep>()
                .Where(step => step.Id == stepId)
                .Select(step => (int?)step.ProfileId)
                .FirstOrDefault();

            if (profileId is null)
                return;

            HashSet<string> targetCacheKeys = GetStepAudioCacheKeys(db, stepId);
            HashSet<string> otherCacheKeys = GetAudioCacheKeysExceptStep(db, stepId);

            using DataConnectionTransaction transaction = db.BeginTransaction();
            db.GetTable<VoiceScriptStep>().Delete(step => step.Id == stepId);
            int removedAudioCount = DeleteUnusedAudioCacheKeys(db, targetCacheKeys, otherCacheKeys);
            NormalizeStepOrders(db, profileId.Value);
            transaction.Commit();
            ReclaimUnusedAudioStorage(db, removedAudioCount);
            LogUtils.UserAction(
                $"Step deleted. Id={stepId}, ProfileId={profileId}, RemovedAudioCount={removedAudioCount}");
        }
    }

    public static void MoveStep(int profileId, int stepId, int direction)
    {
        if (direction == 0)
            return;

        lock (WriteLock)
        {
            using DataConnection db = CreateConnection();
            List<VoiceScriptStep> steps = GetStepRows(db, profileId);
            int index = steps.FindIndex(step => step.Id == stepId);
            int targetIndex = index + direction;

            if (index < 0 || targetIndex < 0 || targetIndex >= steps.Count)
                return;

            (steps[index], steps[targetIndex]) = (steps[targetIndex], steps[index]);

            using DataConnectionTransaction transaction = db.BeginTransaction();
            for (int i = 0; i < steps.Count; i++)
                UpdateStepOrder(db, steps[i].Id, i + 1);

            transaction.Commit();
            LogUtils.UserAction(
                $"Step moved. ProfileId={profileId}, StepId={stepId}, Direction={direction}, NewSortOrder={steps.FindIndex(step => step.Id == stepId) + 1}");
        }
    }

    private static int GetNextSortOrder(DataConnection db, int profileId) =>
        db.GetTable<VoiceScriptStep>()
            .Where(step => step.ProfileId == profileId)
            .Select(step => (int?)step.SortOrder)
            .Max() is int maxOrder
                ? maxOrder + 1
                : 1;

    private static List<VoiceScriptStep> GetStepRows(DataConnection db, int profileId) =>
        db.GetTable<VoiceScriptStep>()
            .Where(step => step.ProfileId == profileId)
            .OrderBy(step => step.SortOrder)
            .ThenBy(step => step.Id)
            .ToList();

    private static void NormalizeStepOrders(DataConnection db, int profileId)
    {
        List<VoiceScriptStep> steps = GetStepRows(db, profileId);
        for (int i = 0; i < steps.Count; i++)
            UpdateStepOrder(db, steps[i].Id, i + 1);
    }

    private static void UpdateStepOrder(DataConnection db, int stepId, int sortOrder) =>
        db.GetTable<VoiceScriptStep>()
            .Where(step => step.Id == stepId)
            .Set(step => step.SortOrder, sortOrder)
            .Set(step => step.UpdatedAt, DateTime.Now)
            .Update();
}
