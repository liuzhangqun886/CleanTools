using System;
using System.IO;

namespace CleanTools.UI;

public static class DebugHelper
{
    private static readonly string LogFile = Path.Combine(
        AppDomain.CurrentDomain.BaseDirectory, 
        "startup_debug.log");

    public static void Log(string message)
    {
        try
        {
            var timestamp = DateTime.Now.ToString("HH:mm:ss.fff");
            File.AppendAllText(LogFile, $"[{timestamp}] {message}\n");
        }
        catch
        {
            // Ignore logging errors
        }
    }

    public static void ClearLog()
    {
        try
        {
            if (File.Exists(LogFile))
                File.Delete(LogFile);
        }
        catch
        {
            // Ignore
        }
    }
}
