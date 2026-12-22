using System.Diagnostics;
using System.IO;

namespace Oneko.Windows.Services;

internal static class AppLogger
{
    private static readonly object Sync = new();
    private static readonly string LogPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Oneko",
        "oneko.log");

    public static void Info(string message) => Write("INFO", message);

    public static void Error(string message, Exception? ex = null)
    {
        string detail = ex is null ? message : $"{message}: {ex}";
        Write("ERROR", detail);
    }

    private static void Write(string level, string message)
    {
        string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss.fff}] [{level}] {message}";
        Debug.WriteLine(line);

        lock (Sync)
        {
            try
            {
                string? dir = Path.GetDirectoryName(LogPath);
                if (!string.IsNullOrEmpty(dir))
                {
                    Directory.CreateDirectory(dir);
                }

                File.AppendAllText(LogPath, line + Environment.NewLine);
            }
            catch
            {
                // Avoid crashing the app if log file cannot be written.
            }
        }
    }
}
