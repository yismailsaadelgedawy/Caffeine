using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace Caffeine;

/// <summary>Draws the green (active) and red (inactive) tray icons at runtime.</summary>
internal static class TrayIcons
{
    private static readonly Color ActiveFill = Color.FromArgb(34, 197, 94);
    private static readonly Color ActiveOutline = Color.FromArgb(21, 128, 61);
    private static readonly Color InactiveFill = Color.FromArgb(239, 68, 68);
    private static readonly Color InactiveOutline = Color.FromArgb(153, 27, 27);

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    public static Icon CreateActiveIcon()
    {
        return CreateCircle(ActiveFill, ActiveOutline);
    }

    public static Icon CreateInactiveIcon()
    {
        return CreateCircle(InactiveFill, InactiveOutline);
    }

    private static Icon CreateCircle(Color fill, Color outline)
    {
        int size = Math.Max(16, SystemInformation.SmallIconSize.Width);
        using var bitmap = new Bitmap(size, size, PixelFormat.Format32bppArgb);
        using (Graphics graphics = Graphics.FromImage(bitmap))
        {
            graphics.SmoothingMode = SmoothingMode.AntiAlias;
            graphics.Clear(Color.Transparent);

            float stroke = Math.Max(1f, size / 16f);
            float inset = stroke / 2f + 0.5f;
            float diameter = size - 2f * inset;

            using var fillBrush = new SolidBrush(fill);
            using var outlinePen = new Pen(outline, stroke);
            graphics.FillEllipse(fillBrush, inset, inset, diameter, diameter);
            graphics.DrawEllipse(outlinePen, inset, inset, diameter, diameter);
        }

        IntPtr handle = bitmap.GetHicon();
        try
        {
            using Icon temporary = Icon.FromHandle(handle);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }
}
