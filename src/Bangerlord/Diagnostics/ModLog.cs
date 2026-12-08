using System;
using System.IO;
using TaleWorlds.Library;

namespace Bangerlord.Diagnostics;

internal static class ModLog
{
    private static readonly object FileLock = new object();

    private static string GetLogPath()
    {
        try
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments),
                "Mount and Blade II Bannerlord",
                "Bangerlord.log");
        }
        catch (Exception)
        {
            return null;
        }
    }

    public static void Info(string message)
    {
        Debug.Print(message);
        string path = GetLogPath();
        if (path == null)
        {
            return;
        }
        try
        {
            lock (FileLock)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                File.AppendAllText(path, DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "  " + message + Environment.NewLine);
            }
        }
        catch (Exception)
        {
        }
    }
}
