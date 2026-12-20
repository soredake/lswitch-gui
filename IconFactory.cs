using System.Runtime.InteropServices;

namespace LswitchGui;

/// <summary>Creates the tray/form icons at runtime so no .ico asset has to be shipped: blue "EN" when enabled, grey "OFF" when disabled.</summary>
public static class IconFactory
{
    public static Icon Create(bool enabled, int size = 32)
    {
        using var bitmap = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(bitmap))
        {
            graphics.Clear(Color.Transparent);
            using var background = new SolidBrush(enabled
                ? Color.FromArgb(37, 99, 235)
                : Color.FromArgb(107, 114, 128));
            graphics.FillRectangle(background, 0, 0, size, size);

            using var font = new Font(
                "Segoe UI",
                enabled ? size * 0.42f : size * 0.30f,
                FontStyle.Bold,
                GraphicsUnit.Pixel);
            using var textBrush = new SolidBrush(Color.White);
            using var format = new StringFormat
            {
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center,
            };
            graphics.DrawString(
                enabled ? "EN" : "OFF",
                font,
                textBrush,
                new RectangleF(0, 0, size, size),
                format);
        }

        var hIcon = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(hIcon);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
        }
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
