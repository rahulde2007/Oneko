using System.IO;
using System.Text;

namespace Oneko.Windows.Services;

/// <summary>
/// Provides crash-safe atomic file writes using a temporary file and rename/replace.
/// </summary>
public static class AtomicFile
{
    public static void WriteAllText(string targetPath, string content)
    {
        string? dir = Path.GetDirectoryName(targetPath);
        if (!string.IsNullOrEmpty(dir))
        {
            Directory.CreateDirectory(dir);
        }

        string tempPath = Path.Combine(
            dir ?? Path.GetTempPath(),
            $"{Path.GetFileName(targetPath)}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.WriteAllText(tempPath, content, Encoding.UTF8);
            File.Move(tempPath, targetPath, overwrite: true);
        }
        finally
        {
            try
            {
                if (File.Exists(tempPath)) File.Delete(tempPath);
            }
            catch
            {
                // Best effort cleanup of temp file.
            }
        }
    }
}
