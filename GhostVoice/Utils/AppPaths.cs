using System.IO;

namespace GhostVoice.Utils;

public static class AppPaths
{
    public static string FromExe(string relativePath)
    {
        string basePath = AppContext.BaseDirectory;
        return Path.Combine(basePath, relativePath);
    }
}
