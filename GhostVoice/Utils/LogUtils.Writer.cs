using System.IO;
using System.Text;

namespace GhostVoice.Utils;

public static partial class LogUtils
{
    private static string GetLogFilePath(DateTime? dateTime = null) =>
        Path.Combine(LogDirectoryPath, $"{dateTime ?? DateTime.Now:yyyy-MM-dd}.log");

    private static async Task WriteLoopAsync()
    {
        try
        {
            await foreach (string line in LogChannel.Reader.ReadAllAsync())
                await AppendLineAsync(line);
        }
        catch
        {
            // Logging must never interrupt the main program flow.
        }
    }

    private static async Task AppendLineAsync(string line)
    {
        try
        {
            TryCreateLogDirectory();
            await File.AppendAllTextAsync(GetLogFilePath(), line, Encoding.UTF8);
        }
        catch
        {
            // Keep the writer loop alive even if one log write fails.
        }
    }

    private static void TryCreateLogDirectory()
    {
        try
        {
            Directory.CreateDirectory(LogDirectoryPath);
        }
        catch
        {
            // Logging must never interrupt the main program flow.
        }
    }
}
