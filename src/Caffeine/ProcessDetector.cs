using System.ComponentModel;
using System.Diagnostics;

namespace Caffeine;

internal static class ProcessDetector
{
    /// <summary>
    /// True when at least one running process has the given image name (without .exe).
    /// Lookup failures such as an invalid name are treated as "not running".
    /// </summary>
    public static bool IsRunning(string? processName)
    {
        if (string.IsNullOrWhiteSpace(processName))
        {
            return false;
        }

        Process[] processes;
        try
        {
            processes = Process.GetProcessesByName(processName);
        }
        catch (Exception ex) when (ex is InvalidOperationException or Win32Exception or NotSupportedException or ArgumentException)
        {
            return false;
        }

        try
        {
            return processes.Length > 0;
        }
        finally
        {
            foreach (Process process in processes)
            {
                process.Dispose();
            }
        }
    }
}
