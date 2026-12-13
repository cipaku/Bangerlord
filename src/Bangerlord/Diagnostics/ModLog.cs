using System;
using System.IO;
using TaleWorlds.Library;

namespace Bangerlord.Diagnostics;

internal static class ModLog
{
    private static readonly object FileLock = new object();

    private const long MaxLogBytes = 5L * 1024 * 1024;

    private static readonly string LogPath = InitLogPath();

    private static string InitLogPath()
    {
        try
        {
            string path = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Mount and Blade II Bannerlord",
                "Bangerlord.log");
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            return path;
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void Info(string message)
    {
        Debug.Print(message);
        if (LogPath == null)
        {
            return;
        }
        try
        {
            lock (FileLock)
            {
                // One-generation rotation so the log cannot grow without bound
                // over a long campaign (verbose diagnostics especially).
                var info = new FileInfo(LogPath);
                if (info.Exists && info.Length > MaxLogBytes)
                {
                    string rotated = LogPath + ".old";
                    if (File.Exists(rotated))
                    {
                        File.Delete(rotated);
                    }
                    File.Move(LogPath, rotated);
                }
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
            }
        }
        catch (Exception)
        {
        }
    }
}
