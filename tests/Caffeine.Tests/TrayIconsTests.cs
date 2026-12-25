using System.Drawing;
using System.Drawing.Imaging;

namespace Caffeine.Tests;

internal static class TrayIconsTests
{
    public static void LoadsDistinctActiveAndInactiveIcons()
    {
        using Icon active = TrayIcons.LoadActiveIcon();
        using Icon inactive = TrayIcons.LoadInactiveIcon();

        byte[] activeBytes = ToPngBytes(active);
        byte[] inactiveBytes = ToPngBytes(inactive);

        Assert.True(activeBytes.Length > 0);
        Assert.True(inactiveBytes.Length > 0);
        Assert.False(activeBytes.SequenceEqual(inactiveBytes));
    }

    public static void IconsUseTheSystemSmallIconSize()
    {
        int expected = Math.Max(16, SystemInformation.SmallIconSize.Width);

        using Icon active = TrayIcons.LoadActiveIcon();
        using Icon inactive = TrayIcons.LoadInactiveIcon();

        Assert.Equal(expected, active.Width);
        Assert.Equal(expected, active.Height);
        Assert.Equal(expected, inactive.Width);
        Assert.Equal(expected, inactive.Height);
    }

    private static byte[] ToPngBytes(Icon icon)
    {
        using Bitmap bitmap = icon.ToBitmap();
        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);
        return stream.ToArray();
    }
}
