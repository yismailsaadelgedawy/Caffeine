using System.Diagnostics;

namespace Caffeine.Tests;

internal static class ProcessDetectorTests
{
    public static void FindsCurrentProcessByItsImageName()
    {
        string currentName = Process.GetCurrentProcess().ProcessName;
        Assert.False(string.IsNullOrWhiteSpace(currentName));
        Assert.True(ProcessDetector.IsRunning(currentName));
    }

    public static void ProcessNameMatchIsCaseInsensitive()
    {
        string currentName = Process.GetCurrentProcess().ProcessName;
        Assert.True(ProcessDetector.IsRunning(currentName.ToUpperInvariant()));
        Assert.True(ProcessDetector.IsRunning(currentName.ToLowerInvariant()));
    }

    public static void MissingProcessIsNotRunning()
    {
        Assert.False(ProcessDetector.IsRunning("caffeine-no-such-process-" + Guid.NewGuid().ToString("N")));
    }

    public static void EmptyOrInvalidNamesAreNotRunning()
    {
        Assert.False(ProcessDetector.IsRunning(null));
        Assert.False(ProcessDetector.IsRunning(""));
        Assert.False(ProcessDetector.IsRunning("   "));
        Assert.False(ProcessDetector.IsRunning("bad|name" + Guid.NewGuid().ToString("N")));
    }
}
