using EdgeTTS.DotNet;
using GhostVoice.Models;
using GhostVoice.Utils;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace GhostVoice.Services;

public sealed partial class EdgeTtsAudioService
{
    private async Task<EdgeTtsAudioData> GetAudioDataAsync(string text, string languageCode, string voiceName, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new InvalidOperationException("재생할 안내문이 비어 있습니다.");

        Directory.CreateDirectory(TempDirectoryPath);
        string resolvedVoiceName = ResolveVoiceName(languageCode, voiceName);
        string textHash = CreateTextHash(text, languageCode, resolvedVoiceName);
        string cacheKey = CreateCacheKey(languageCode, resolvedVoiceName, textHash);

        EdgeTtsAudioData? cachedAudio = TryGetStoredAudioData(cacheKey, languageCode, resolvedVoiceName);
        if (cachedAudio is not null)
            return cachedAudio;

        await generationLock.WaitAsync(cancellationToken);
        string downloadPath = CreateDownloadPath(textHash);

        try
        {
            cachedAudio = TryGetStoredAudioData(cacheKey, languageCode, resolvedVoiceName, " after wait");
            if (cachedAudio is not null)
                return cachedAudio;

            LogUtils.Info(
                $"Audio storage miss. CacheKey={cacheKey}, Language={languageCode}, Voice={resolvedVoiceName}, TextLength={text.Length}");

            byte[] audioBytes = await DownloadAudioBytesAsync(
                downloadPath,
                text,
                languageCode,
                resolvedVoiceName,
                cacheKey,
                cancellationToken);

            return SaveAndVerifyAudio(cacheKey, languageCode, resolvedVoiceName, textHash, audioBytes);
        }
        finally
        {
            DeleteIfExists(downloadPath);
            generationLock.Release();
        }
    }

    private static EdgeTtsAudioData? TryGetStoredAudioData(
        string cacheKey,
        string languageCode,
        string voiceName,
        string logSuffix = "")
    {
        byte[]? cachedBytes = DBUtils.GetAudioBlob(cacheKey);
        if (cachedBytes is null)
            return null;

        LogUtils.Info(
            $"Audio storage hit{logSuffix}. CacheKey={cacheKey}, Language={languageCode}, Voice={voiceName}, Bytes={cachedBytes.Length}");
        return new EdgeTtsAudioData(cachedBytes, "저장된 음성을 사용합니다.");
    }

    private static async Task<byte[]> DownloadAudioBytesAsync(
        string downloadPath,
        string text,
        string languageCode,
        string voiceName,
        string cacheKey,
        CancellationToken cancellationToken)
    {
        DeleteIfExists(downloadPath);
        Communicate request = CreateAudioRequest(text, voiceName);

        try
        {
            await request.SaveAsync(downloadPath).WaitAsync(GenerateTimeout, cancellationToken);
        }
        catch
        {
            DeleteIfExists(downloadPath);
            LogUtils.Warning(
                $"Audio generation request failed or timed out. Language={languageCode}, Voice={voiceName}, CacheKey={cacheKey}");
            throw;
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (!IsValidAudioFile(downloadPath))
        {
            DeleteIfExists(downloadPath);
            LogUtils.Warning(
                $"Audio generation returned no valid file. Language={languageCode}, Voice={voiceName}, CacheKey={cacheKey}");
            throw new InvalidOperationException("음성을 만들지 못했습니다. 인터넷 연결 또는 선택한 목소리를 확인하세요.");
        }

        byte[] audioBytes = await File.ReadAllBytesAsync(downloadPath, cancellationToken);
        LogUtils.Info(
            $"Audio downloaded. Language={languageCode}, Voice={voiceName}, Bytes={audioBytes.Length}, CacheKey={cacheKey}");
        return audioBytes;
    }

    private static Communicate CreateAudioRequest(string text, string voiceName) =>
        new(
            text,
            voice: voiceName,
            rate: "+0%",
            volume: "+0%",
            pitch: "+0Hz");

    private static EdgeTtsAudioData SaveAndVerifyAudio(
        string cacheKey,
        string languageCode,
        string voiceName,
        string textHash,
        byte[] audioBytes)
    {
        DBUtils.SaveAudioBlob(
            cacheKey,
            languageCode,
            voiceName,
            textHash,
            "mp3",
            audioBytes);

        if (!DBUtils.HasAudioBlob(cacheKey))
            throw new InvalidOperationException("음성을 저장했지만 다시 확인하지 못했습니다.");

        LogUtils.Info(
            $"Audio storage verified. Language={languageCode}, Voice={voiceName}, Bytes={audioBytes.Length}, CacheKey={cacheKey}");
        return new EdgeTtsAudioData(audioBytes, "새 음성을 준비했습니다.");
    }

    private static string ResolveVoiceName(string languageCode, string voiceName)
    {
        if (!string.IsNullOrWhiteSpace(voiceName) &&
            !string.Equals(voiceName, "auto", StringComparison.OrdinalIgnoreCase))
            return voiceName;

        TtsLanguageOption language = EdgeTtsVoiceCatalog.FindLanguage(languageCode);
        return EdgeTtsVoiceCatalog.FindVoice(language.Code, "auto").Name;
    }

    private static string CreateTextHash(string text, string languageCode, string voiceName)
    {
        string hashInput = string.Join('\n', languageCode, voiceName, text);
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(hashInput));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }

    private static string CreateCacheKey(string languageCode, string voiceName, string textHash)
    {
        return string.Join('|', languageCode, voiceName, textHash);
    }

    private static string CreateDownloadPath(string textHash) =>
        Path.Combine(TempDirectoryPath, $"{textHash}-{Guid.NewGuid():N}.mp3");

    private static bool IsValidAudioFile(string path)
    {
        FileInfo file = new(path);
        return file.Exists && file.Length > 0;
    }

    private static void DeleteIfExists(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            LogUtils.Warning($"Temporary audio file cleanup failed. Path={path}, Message={exception.Message}");
        }
    }

    private sealed record EdgeTtsAudioData(byte[] AudioBytes, string DisplayName);
}
