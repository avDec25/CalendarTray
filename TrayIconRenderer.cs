using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace CalendarTray;

public static class TrayIconRenderer
{
    public static Icon Render(DateTime date)
    {
        using var bitmap = new Bitmap(64, 64);
        using var graphics = Graphics.FromImage(bitmap);

        graphics.SmoothingMode = SmoothingMode.AntiAlias;
        graphics.TextRenderingHint = TextRenderingHint.ClearTypeGridFit;
        graphics.Clear(Color.Transparent);

        using var background = new SolidBrush(Color.White);
        using var border = new Pen(Color.FromArgb(185, 28, 28), 3);
        using var textBrush = new SolidBrush(Color.FromArgb(17, 24, 39));
        using var font = new Font("Segoe UI", date.Day < 10 ? 44 : 38, FontStyle.Bold, GraphicsUnit.Pixel);
        var bounds = new Rectangle(2, 8, 60, 48);

        graphics.FillRoundedRectangle(background, bounds, 10);
        graphics.DrawRoundedRectangle(border, bounds, 10);

        var text = date.Day.ToString();
        var size = graphics.MeasureString(text, font);
        graphics.DrawString(
            text,
            font,
            textBrush,
            (64 - size.Width) / 2,
            (64 - size.Height) / 2 - 2);

        var handle = bitmap.GetHicon();

        try
        {
            using var icon = Icon.FromHandle(handle);
            return (Icon)icon.Clone();
        }
        finally
        {
            DestroyIcon(handle);
        }
    }

    private static GraphicsPath CreateRoundedRectangle(Rectangle bounds, int radius)
    {
        var path = new GraphicsPath();
        var diameter = radius * 2;

        path.AddArc(bounds.Left, bounds.Top, diameter, diameter, 180, 90);
        path.AddArc(bounds.Right - diameter, bounds.Top, diameter, diameter, 270, 90);
        path.AddArc(bounds.Right - diameter, bounds.Bottom - diameter, diameter, diameter, 0, 90);
        path.AddArc(bounds.Left, bounds.Bottom - diameter, diameter, diameter, 90, 90);
        path.CloseFigure();

        return path;
    }

    private static void FillRoundedRectangle(this Graphics graphics, Brush brush, Rectangle bounds, int radius)
    {
        using var path = CreateRoundedRectangle(bounds, radius);
        graphics.FillPath(brush, path);
    }

    private static void DrawRoundedRectangle(this Graphics graphics, Pen pen, Rectangle bounds, int radius)
    {
        using var path = CreateRoundedRectangle(bounds, radius);
        graphics.DrawPath(pen, path);
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
