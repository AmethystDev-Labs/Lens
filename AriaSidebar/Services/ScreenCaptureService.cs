using System.Drawing;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace AriaSidebar.Services;

/// <summary>
/// Captures the primary screen (excluding the sidebar area) as a Base64 PNG.
/// Designed to feed into GPT-5.4's vision / computer-use input.
/// </summary>
public static class ScreenCaptureService
{
    [DllImport("user32.dll")] static extern IntPtr GetDC(IntPtr hwnd);
    [DllImport("gdi32.dll")]  static extern int GetDeviceCaps(IntPtr hdc, int nIndex);
    [DllImport("user32.dll")] static extern int ReleaseDC(IntPtr hwnd, IntPtr hdc);
    private const int DESKTOPHORZRES = 118, DESKTOPVERTRES = 117;

    /// <summary>
    /// Captures the screen and returns a Base64-encoded PNG string.
    /// <param name="excludeRightPx">Pixels to exclude from the right (sidebar width).</param>
    /// </summary>
    public static string CaptureAsBase64(int excludeRightPx = 380)
    {
        // Get true physical resolution (DPI-aware)
        var hdc = GetDC(IntPtr.Zero);
        int physW = GetDeviceCaps(hdc, DESKTOPHORZRES);
        int physH = GetDeviceCaps(hdc, DESKTOPVERTRES);
        ReleaseDC(IntPtr.Zero, hdc);

        int captureWidth = Math.Max(100, physW - excludeRightPx);

        using var bmp = new Bitmap(captureWidth, physH, PixelFormat.Format32bppArgb);
        using var g = Graphics.FromImage(bmp);
        g.CopyFromScreen(0, 0, 0, 0, new Size(captureWidth, physH), CopyPixelOperation.SourceCopy);

        // Scale down to ~1280px wide to reduce token cost
        var scaled = ScaleDown(bmp, 1280);

        using var ms = new System.IO.MemoryStream();
        scaled.Save(ms, ImageFormat.Jpeg); // JPEG smaller than PNG for photos
        return Convert.ToBase64String(ms.ToArray());
    }

    private static Bitmap ScaleDown(Bitmap src, int maxWidth)
    {
        if (src.Width <= maxWidth) return src;
        float ratio = (float)maxWidth / src.Width;
        int newH = (int)(src.Height * ratio);
        var dst = new Bitmap(maxWidth, newH);
        using var g = Graphics.FromImage(dst);
        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
        g.DrawImage(src, 0, 0, maxWidth, newH);
        return dst;
    }
}
