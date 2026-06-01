using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    public static List<VoiceProfile> GetProfiles()
    {
        using DataConnection db = CreateConnection();
        List<VoiceProfile> profiles = db.GetTable<VoiceProfile>()
            .OrderBy(profile => profile.Name)
            .ThenBy(profile => profile.Id)
            .ToList();
        LogUtils.Info($"Profiles loaded. Count={profiles.Count}");
        return profiles;
    }

    public static List<(VoiceProfile Profile, int StepCount)> GetProfilesWithStepCounts()
    {
        using DataConnection db = CreateConnection();
        List<VoiceProfile> profiles = db.GetTable<VoiceProfile>()
            .OrderBy(profile => profile.Name)
            .ThenBy(profile => profile.Id)
            .ToList();

        Dictionary<int, int> stepCounts = db.GetTable<VoiceScriptStep>()
            .GroupBy(step => step.ProfileId)
            .Select(group => new
            {
                ProfileId = group.Key,
                StepCount = group.Count(),
            })
            .ToDictionary(row => row.ProfileId, row => row.StepCount);

        List<(VoiceProfile Profile, int StepCount)> result = profiles
            .Select(profile => (
                profile,
                stepCounts.GetValueOrDefault(profile.Id)))
            .ToList();

        LogUtils.Info($"Profiles with step counts loaded. Count={result.Count}");
        return result;
    }

    public static VoiceProfile CreateProfile(string name, string languageCode, string languageName, string voiceName)
    {
        lock (WriteLock)
        {
            DateTime now = DateTime.Now;
            VoiceProfile profile = new()
            {
                Name = name.Trim(),
                LanguageCode = languageCode,
                LanguageName = languageName,
                VoiceName = voiceName,
                CreatedAt = now,
                UpdatedAt = now,
            };

            using DataConnection db = CreateConnection();
            profile.Id = db.InsertWithInt32Identity(profile);
            LogUtils.UserAction(
                $"Profile created. Id={profile.Id}, Name={LogUtils.TrimForLog(profile.Name)}, Language={languageCode}, Voice={voiceName}");
            return profile;
        }
    }

    public static void DeleteProfile(int profileId)
    {
        lock (WriteLock)
        {
            using DataConnection db = CreateConnection();
            HashSet<string> targetCacheKeys = GetProfileAudioCacheKeys(db, profileId);
            HashSet<string> otherCacheKeys = GetAudioCacheKeysExceptProfile(db, profileId);

            using DataConnectionTransaction transaction = db.BeginTransaction();
            int removedStepCount = db.GetTable<VoiceScriptStep>().Delete(step => step.ProfileId == profileId);
            db.GetTable<VoiceProfile>().Delete(profile => profile.Id == profileId);
            int removedAudioCount = DeleteUnusedAudioCacheKeys(db, targetCacheKeys, otherCacheKeys);
            transaction.Commit();
            ReclaimUnusedAudioStorage(db, removedAudioCount);
            LogUtils.UserAction(
                $"Profile deleted. Id={profileId}, RemovedStepCount={removedStepCount}, RemovedAudioCount={removedAudioCount}");
        }
    }

}
