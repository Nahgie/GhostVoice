using GhostVoice.Utils;
using NAudio.Wave;
using System.IO;

namespace GhostVoice.Services;

public sealed partial class EdgeTtsAudioService
{
    public async Task<string> GenerateAsync(
        string text,
        string languageCode,
        string voiceName,
        CancellationToken cancellationToken = default)
    {
        LogUtils.UserAction(
            $"Audio generation requested. Language={languageCode}, Voice={voiceName}, TextLength={text.Length}");
        EdgeTtsAudioData audioData = await GetAudioDataAsync(text, languageCode, voiceName, cancellationToken);
        return audioData.DisplayName;
    }

    public async Task<string> GenerateAndPlayAsync(
        string text,
        string languageCode,
        string voiceName,
        CancellationToken cancellationToken = default)
    {
        LogUtils.UserAction(
            $"Audio generation and playback requested. Language={languageCode}, Voice={voiceName}, TextLength={text.Length}");
        EdgeTtsAudioData audioData = await GetAudioDataAsync(text, languageCode, voiceName, cancellationToken);
        Play(audioData.AudioBytes);
        return audioData.DisplayName;
    }

    public void Pause()
    {
        lock (playbackLock)
        {
            outputDevice?.Pause();
            LogUtils.UserAction("Audio playback paused.");
        }
    }

    public void Resume()
    {
        lock (playbackLock)
        {
            outputDevice?.Play();
            LogUtils.UserAction("Audio playback resumed.");
        }
    }

    public void Stop()
    {
        lock (playbackLock)
        {
            StopCore();
            LogUtils.UserAction("Audio playback stopped.");
        }
    }

    private void Play(byte[] audioBytes)
    {
        if (audioBytes.Length == 0)
            throw new InvalidOperationException("재생할 음성이 비어 있습니다.");

        lock (playbackLock)
        {
            StopCore();

            playbackStream = new MemoryStream(audioBytes, writable: false);
            mp3Reader = new Mp3FileReader(playbackStream);
            outputDevice = new WaveOutEvent();
            outputDevice.Init(mp3Reader);
            outputDevice.Play();
            LogUtils.Info($"Audio playback started. Bytes={audioBytes.Length}, Duration={mp3Reader.TotalTime}");
        }
    }

    private void StopCore()
    {
        outputDevice?.Stop();
        outputDevice?.Dispose();
        outputDevice = null;

        mp3Reader?.Dispose();
        mp3Reader = null;

        playbackStream?.Dispose();
        playbackStream = null;
    }
}
