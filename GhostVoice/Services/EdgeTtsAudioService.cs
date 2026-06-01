using GhostVoice.Utils;
using NAudio.Wave;
using System.IO;

namespace GhostVoice.Services;

public sealed partial class EdgeTtsAudioService
{
    private static readonly TimeSpan GenerateTimeout = TimeSpan.FromSeconds(30);
    private readonly SemaphoreSlim generationLock = new(1, 1);
    private readonly object playbackLock = new();
    private WaveOutEvent? outputDevice;
    private Mp3FileReader? mp3Reader;
    private MemoryStream? playbackStream;

    private static string TempDirectoryPath { get; } = Path.Combine(AppPaths.FromExe("DATA"), "temp");

    public TimeSpan CurrentTime
    {
        get
        {
            lock (playbackLock)
            {
                return mp3Reader?.CurrentTime ?? TimeSpan.Zero;
            }
        }
    }

    public TimeSpan TotalTime
    {
        get
        {
            lock (playbackLock)
            {
                return mp3Reader?.TotalTime ?? TimeSpan.Zero;
            }
        }
    }

    public double PlaybackProgressValue
    {
        get
        {
            lock (playbackLock)
            {
                if (mp3Reader is null || mp3Reader.TotalTime.TotalMilliseconds <= 0)
                    return 0;

                return Math.Clamp(
                    mp3Reader.CurrentTime.TotalMilliseconds / mp3Reader.TotalTime.TotalMilliseconds * 100,
                    0,
                    100);
            }
        }
    }
}
