namespace Caffeine.Tests;

internal static class TrayTextTests
{
    public static void UnconfiguredMessage()
    {
        Assert.Equal("Caffeine: Inactive - no target configured", TrayText.BuildTooltip(false, null, null));
        Assert.Equal("Status: Inactive - no target configured", TrayText.BuildStatus(false, null, null));
        Assert.Equal("Caffeine: Inactive - no target configured", TrayText.BuildTooltip(false, "", null));
    }

    public static void ActiveAndInactiveMessagesNameTheTarget()
    {
        Assert.Equal("Caffeine: Active - example.exe is running", TrayText.BuildTooltip(true, "example.exe", null));
        Assert.Equal("Status: Active - example.exe is running", TrayText.BuildStatus(true, "example.exe", null));
        Assert.Equal("Caffeine: Inactive - example.exe is not running", TrayText.BuildTooltip(false, "example.exe", null));
        Assert.Equal("Status: Inactive - example.exe is not running", TrayText.BuildStatus(false, "example.exe", null));
    }

    public static void ErrorTakesPrecedence()
    {
        Assert.Equal(
            "Caffeine: Inactive - " + ActivityController.AcquireError,
            TrayText.BuildTooltip(false, "example.exe", ActivityController.AcquireError));
        Assert.Equal(
            "Status: Inactive - " + ActivityController.ReleaseError,
            TrayText.BuildStatus(true, "example.exe", ActivityController.ReleaseError));
    }

    public static void TooltipIsTruncatedToNotifyIconLimit()
    {
        string longName = new string('a', 300) + ".exe";
        string tooltip = TrayText.BuildTooltip(false, longName, null);

        Assert.Equal(TrayText.MaxTooltipLength, tooltip.Length);
        Assert.Equal(127, TrayText.MaxTooltipLength);
        Assert.True(tooltip.EndsWith("...", StringComparison.Ordinal));
    }

    public static void ShortTooltipIsNotTruncated()
    {
        string tooltip = TrayText.BuildTooltip(true, "example.exe", null);
        Assert.Equal("Caffeine: Active - example.exe is running", tooltip);
    }

    public static void MessagesContainNoEmDash()
    {
        string[] messages =
        {
            TrayText.BuildTooltip(false, null, null),
            TrayText.BuildStatus(false, null, null),
            TrayText.BuildTooltip(true, "example.exe", null),
            TrayText.BuildStatus(true, "example.exe", null),
            TrayText.BuildTooltip(false, "example.exe", null),
            TrayText.BuildStatus(false, "example.exe", null),
            TrayText.BuildTooltip(false, "example.exe", ActivityController.AcquireError),
            TrayText.BuildStatus(true, "example.exe", ActivityController.ReleaseError),
            ActivityController.AcquireError,
            ActivityController.ReleaseError,
        };

        foreach (string message in messages)
        {
            Assert.DoesNotContain("\u2014", message);
        }
    }
}
