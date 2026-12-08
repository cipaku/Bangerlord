using System;
using System.IO;
using TaleWorlds.Library;

namespace Bangerlord.Diagnostics;

internal static class ModLog
{
    private static readonly object FileLock = new object();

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
                File.AppendAllText(LogPath, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
            }
        }
        catch (Exception)
        {
        }
    }
}
