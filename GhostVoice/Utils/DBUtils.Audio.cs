using GhostVoice.Models;
using LinqToDB;
using LinqToDB.Data;
using System.Security.Cryptography;
using System.Text;

namespace GhostVoice.Utils;

public static partial class DBUtils
{
    private const string IncrementalVacuumSql = "PRAGMA incremental_vacuum(256);";
    private const string TruncateWalSql = "PRAGMA wal_checkpoint(TRUNCATE);";

    public static byte[]? GetAudioBlob(string cacheKey)
    {
        using DataConnection db = CreateConnection();
        byte[]? audioBytes = db.GetTable<AudioCacheEntry>()
            .Where(audio => audio.CacheKey == cacheKey)
            .Select(audio => audio.AudioBlob)
            .FirstOrDefault() is { Length: > 0 } bytes
                ? bytes
                : null;

        LogUtils.Info($"Audio loaded from storage. Hit={audioBytes is not null}, CacheKey={cacheKey}");
        return audioBytes;
    }

    public static bool HasAudioBlobForScript(string languageCode, string voiceName, string text)
    {
        if (string.IsNullOrWhiteSpace(text))
            return false;

        string cacheKey = CreateAudioCacheKey(languageCode, voiceName, text);
        bool exists = HasAudioBlob(cacheKey);
        LogUtils.Info($"Audio readiness checked. Ready={exists}, CacheKey={cacheKey}");
        return exists;
    }

    public static bool HasAudioBlob(string cacheKey)
    {
        using DataConnection db = CreateConnection();
        return db.GetTable<AudioCacheEntry>()
            .Any(audio => audio.CacheKey == cacheKey);
    }

    public static HashSet<string> GetPreparedAudioCacheKeys(
        string languageCode,
        string voiceName,
        IEnumerable<string> scriptTexts)
    {
        List<string> cacheKeys = CreateAudioCacheKeys(languageCode, voiceName, scriptTexts);

        if (cacheKeys.Count == 0)
            return [];

        using DataConnection db = CreateConnection();
        HashSet<string> preparedCacheKeys = db.GetTable<AudioCacheEntry>()
            .Where(audio => cacheKeys.Contains(audio.CacheKey))
            .Select(audio => audio.CacheKey)
            .ToHashSet(StringComparer.Ordinal);

        LogUtils.Info(
            $"Prepared audio keys loaded. RequestedCount={cacheKeys.Count}, PreparedCount={preparedCacheKeys.Count}");
        return preparedCacheKeys;
    }

    public static void SaveAudioBlob(
        string cacheKey,
        string languageCode,
        string voiceName,
        string textHash,
        string audioFormat,
        byte[] audioBytes)
    {
        if (audioBytes.Length == 0)
            throw new InvalidOperationException("Audio blob is empty.");

        lock (WriteLock)
        {
            DateTime now = DateTime.Now;
            using DataConnection db = CreateConnection();
            db.GetTable<AudioCacheEntry>().Delete(audio => audio.CacheKey == cacheKey);
            db.Insert(new AudioCacheEntry
            {
                CacheKey = cacheKey,
                LanguageCode = languageCode,
                VoiceName = voiceName,
                TextHash = textHash,
                AudioFormat = audioFormat,
                AudioBlob = audioBytes,
                CreatedAt = now,
                UpdatedAt = now,
            });
            LogUtils.Info(
                $"Audio saved to storage. CacheKey={cacheKey}, Language={languageCode}, Voice={voiceName}, Format={audioFormat}, Bytes={audioBytes.Length}");
        }
    }

    private static HashSet<string> GetProfileAudioCacheKeys(DataConnection db, int profileId) =>
        ReadAudioCacheKeys(
            from profile in db.GetTable<VoiceProfile>()
            join step in db.GetTable<VoiceScriptStep>() on profile.Id equals step.ProfileId
            where profile.Id == profileId
            select new CacheSeed(profile.LanguageCode, profile.VoiceName, step.ScriptText));

    private static HashSet<string> GetStepAudioCacheKeys(DataConnection db, int stepId) =>
        ReadAudioCacheKeys(
            from profile in db.GetTable<VoiceProfile>()
            join step in db.GetTable<VoiceScriptStep>() on profile.Id equals step.ProfileId
            where step.Id == stepId
            select new CacheSeed(profile.LanguageCode, profile.VoiceName, step.ScriptText));

    private static HashSet<string> GetAudioCacheKeysExceptProfile(DataConnection db, int profileId) =>
        ReadAudioCacheKeys(
            from profile in db.GetTable<VoiceProfile>()
            join step in db.GetTable<VoiceScriptStep>() on profile.Id equals step.ProfileId
            where profile.Id != profileId
            select new CacheSeed(profile.LanguageCode, profile.VoiceName, step.ScriptText));

    private static HashSet<string> GetAudioCacheKeysExceptStep(DataConnection db, int stepId) =>
        ReadAudioCacheKeys(
            from profile in db.GetTable<VoiceProfile>()
            join step in db.GetTable<VoiceScriptStep>() on profile.Id equals step.ProfileId
            where step.Id != stepId
            select new CacheSeed(profile.LanguageCode, profile.VoiceName, step.ScriptText));

    private static HashSet<string> ReadAudioCacheKeys(IQueryable<CacheSeed> query) =>
        query.AsEnumerable()
            .Select(seed => CreateAudioCacheKey(seed.LanguageCode, seed.VoiceName, seed.ScriptText))
            .ToHashSet(StringComparer.Ordinal);

    private static List<string> CreateAudioCacheKeys(
        string languageCode,
        string voiceName,
        IEnumerable<string> scriptTexts) =>
        scriptTexts
            .Where(text => !string.IsNullOrWhiteSpace(text))
            .Select(text => CreateAudioCacheKey(languageCode, voiceName, text))
            .Distinct(StringComparer.Ordinal)
            .ToList();

    private static int DeleteUnusedAudioCacheKeys(
        DataConnection db,
        HashSet<string> targetCacheKeys,
        HashSet<string> otherCacheKeys)
    {
        int removedCount = 0;
        foreach (string cacheKey in targetCacheKeys.Except(otherCacheKeys))
        {
            db.GetTable<AudioCacheEntry>().Delete(audio => audio.CacheKey == cacheKey);
            LogUtils.Info($"Unused audio removed. CacheKey={cacheKey}");
            removedCount++;
        }

        return removedCount;
    }

    private static void ReclaimUnusedAudioStorage(DataConnection db, int removedAudioCount)
    {
        if (removedAudioCount <= 0)
            return;

        try
        {
            db.Execute(IncrementalVacuumSql);
            db.Execute(TruncateWalSql);
            LogUtils.Info($"Audio storage cleanup requested. RemovedAudioCount={removedAudioCount}");
        }
        catch (Exception exception)
        {
            LogUtils.Error("Audio storage cleanup failed.", exception);
        }
    }

    public static string CreateAudioCacheKey(string languageCode, string voiceName, string text)
    {
        string hashInput = string.Join('\n', languageCode, voiceName, text);
        string textHash = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(hashInput))).ToLowerInvariant();
        return string.Join('|', languageCode, voiceName, textHash);
    }

    private sealed record CacheSeed(string LanguageCode, string VoiceName, string ScriptText);
}
