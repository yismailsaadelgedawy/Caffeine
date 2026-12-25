namespace Caffeine;

/// <summary>Builds the short status and tooltip strings shown in the tray.</summary>
internal static class TrayText
{
    public const int MaxTooltipLength = 127;
    private const string Ellipsis = "...";

    public static string BuildStatus(bool isActive, string? targetFileName, string? error)
    {
        return "Status: " + Describe(isActive, targetFileName, error);
    }

    public static string BuildTooltip(bool isActive, string? targetFileName, string? error)
    {
        return Truncate("Caffeine: " + Describe(isActive, targetFileName, error), MaxTooltipLength);
    }

    private static string Describe(bool isActive, string? targetFileName, string? error)
    {
        if (error is not null)
        {
            return "Inactive - " + error;
        }

        if (string.IsNullOrEmpty(targetFileName))
        {
            return "Inactive - no target configured";
        }

        return isActive
            ? $"Active - {targetFileName} is running"
            : $"Inactive - {targetFileName} is not running";
    }

    private static string Truncate(string text, int maxLength)
    {
        if (text.Length <= maxLength)
        {
            return text;
        }

        int length = maxLength - Ellipsis.Length;
        if (length > 0 && char.IsHighSurrogate(text[length - 1]))
        {
            length--;
        }

        return text[..length] + Ellipsis;
    }
}
