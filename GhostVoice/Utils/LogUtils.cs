using System.Globalization;
using System.Threading.Channels;

namespace GhostVoice.Utils;

public static partial class LogUtils
{
    private static string LogDirectoryPath { get; } = AppPaths.FromExe("Log");
    private static readonly Channel<string> LogChannel = Channel.CreateUnbounded<string>(
        new UnboundedChannelOptions { SingleReader = true });
    private static readonly Task WriterTask = Task.Run(WriteLoopAsync);

    public static void Initialize()
    {
        TryCreateLogDirectory();
        Info("Logger initialized.");
    }

    public static void Shutdown()
    {
        Info("Logger shutdown.");
        LogChannel.Writer.TryComplete();
        WriterTask.Wait(TimeSpan.FromSeconds(2));
    }

    public static void Info(string message) => Write("INFO", message);

    public static void UserAction(string message) => Write("ACTION", message);

    public static void Warning(string message) => Write("WARN", message);

    public static void Error(string message, Exception? exception = null) => Write("ERROR", message, exception);

    public static string TrimForLog(string? value, int maxLength = 80)
    {
        string normalized = (value ?? string.Empty)
            .ReplaceLineEndings(" ")
            .Trim();

        if (normalized.Length == 0)
            return "-";

        return normalized.Length <= maxLength
            ? normalized
            : $"{normalized[..maxLength]}...";
    }

    private static void Write(string level, string message, Exception? exception = null)
    {
        string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff", CultureInfo.InvariantCulture);
        string body = exception is null ? message : $"{message}{Environment.NewLine}{exception}";

        LogChannel.Writer.TryWrite($"{timestamp} [{level}] {body}{Environment.NewLine}");
    }
}
