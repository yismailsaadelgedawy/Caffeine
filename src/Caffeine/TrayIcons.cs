using System.Drawing;

namespace Caffeine;

/// <summary>Loads the SVG-derived active and inactive tray icons embedded in the executable.</summary>
internal static class TrayIcons
{
    internal const string ActiveResourceName = "Caffeine.Assets.logo_active.ico";
    internal const string InactiveResourceName = "Caffeine.Assets.logo_inactive.ico";

    public static Icon LoadActiveIcon()
    {
        return LoadIcon(ActiveResourceName);
    }

    public static Icon LoadInactiveIcon()
    {
        return LoadIcon(InactiveResourceName);
    }

    private static Icon LoadIcon(string resourceName)
    {
        using Stream? stream = typeof(TrayIcons).Assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException($"Embedded icon resource '{resourceName}' was not found.");
        }

        int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
        return new Icon(stream, new Size(size, size));
    }
}
