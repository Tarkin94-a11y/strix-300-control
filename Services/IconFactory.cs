using System.Drawing;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace Strix300Control.Services;

public static class IconFactory
{
    public static Icon CreateTrayIcon(bool connected, bool micMuted)
    {
        using var bmp = RenderHeadsetBitmap(32, connected, micMuted);
        IntPtr hIcon = bmp.GetHicon();
        try
        {
            using var temp = Icon.FromHandle(hIcon);
            return (Icon)temp.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    public static ImageSource CreateWindowIcon()
    {
        using var bmp = RenderHeadsetBitmap(64, connected: true, micMuted: false);
        IntPtr hBitmap = bmp.GetHbitmap();
        try
        {
            return Imaging.CreateBitmapSourceFromHBitmap(
                hBitmap,
                IntPtr.Zero,
                Int32Rect.Empty,
                BitmapSizeOptions.FromEmptyOptions());
        }
        finally
        {
            DeleteObject(hBitmap);
        }
    }

    private static Bitmap RenderHeadsetBitmap(int size, bool connected, bool micMuted)
    {
        var bmp = new Bitmap(size, size);
        using var g = Graphics.FromImage(bmp);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.Clear(System.Drawing.Color.Transparent);

        float s = size / 32f;

        // Background rounded square
        using (var bgBrush = new SolidBrush(System.Drawing.Color.FromArgb(255, 22, 24, 30)))
        using (var bgPath = RoundedRect(new RectangleF(1 * s, 1 * s, 30 * s, 30 * s), 7 * s))
        {
            g.FillPath(bgBrush, bgPath);
            using var borderPen = new System.Drawing.Pen(
                connected
                    ? System.Drawing.Color.FromArgb(190, 232, 34, 62)
                    : System.Drawing.Color.FromArgb(120, 100, 106, 118),
                1.4f * s);
            g.DrawPath(borderPen, bgPath);
        }

        var accent = connected
            ? System.Drawing.Color.FromArgb(255, 240, 56, 82)
            : System.Drawing.Color.FromArgb(255, 115, 120, 130);

        // Headband arc
        using (var arcPen = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 236, 238, 244), 2.8f * s)
        {
            StartCap = LineCap.Round,
            EndCap = LineCap.Round
        })
        {
            g.DrawArc(arcPen, 7 * s, 6.5f * s, 18 * s, 18 * s, 180, 180);
        }

        // Earcups
        using (var cupBrush = new SolidBrush(accent))
        using (var leftCup = RoundedRect(new RectangleF(5.5f * s, 14.5f * s, 5.2f * s, 10.5f * s), 2.5f * s))
        using (var rightCup = RoundedRect(new RectangleF(21.3f * s, 14.5f * s, 5.2f * s, 10.5f * s), 2.5f * s))
        {
            g.FillPath(cupBrush, leftCup);
            g.FillPath(cupBrush, rightCup);
        }

        // Mic muted indicator dot
        if (connected && micMuted)
        {
            using var dotBrush = new SolidBrush(System.Drawing.Color.FromArgb(255, 255, 196, 36));
            using var dotRing = new System.Drawing.Pen(System.Drawing.Color.FromArgb(255, 22, 24, 30), 1.5f * s);
            g.FillEllipse(dotBrush, 20.5f * s, 20.5f * s, 9.5f * s, 9.5f * s);
            g.DrawEllipse(dotRing, 20.5f * s, 20.5f * s, 9.5f * s, 9.5f * s);
        }

        return bmp;
    }

    private static GraphicsPath RoundedRect(RectangleF bounds, float radius)
    {
        float d = radius * 2;
        var path = new GraphicsPath();
        path.AddArc(bounds.X, bounds.Y, d, d, 180, 90);
        path.AddArc(bounds.Right - d, bounds.Y, d, d, 270, 90);
        path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
        path.AddArc(bounds.X, bounds.Bottom - d, d, d, 90, 90);
        path.CloseFigure();
        return path;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr hObject);
}
