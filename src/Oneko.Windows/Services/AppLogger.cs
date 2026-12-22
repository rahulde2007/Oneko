using System.Diagnostics;
using System.IO;

namespace Oneko.Windows.Services;

public static class AppLogger
{
    private static readonly object Sync = new();
    public static readonly string LogDirectory = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "Oneko",
        "Logs");
    public static readonly string LogFilePath = Path.Combine(LogDirectory, "oneko.log");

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
                Directory.CreateDirectory(LogDirectory);
                File.AppendAllText(LogFilePath, line + Environment.NewLine);
            }
            catch
            {
                // Avoid crashing the app if log file cannot be written.
            }
        }
    }
}
