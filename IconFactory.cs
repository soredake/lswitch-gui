using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;

namespace LswitchGui;

/// <summary>
/// Tray/form icons from the embedded app artwork (installer\app.ico, embedded
/// as "lswitch-gui.ico"): full colour when enabled, greyscale and dimmed when
/// disabled. Falls back to drawn EN/OFF squares if the resource is missing.
/// </summary>
public static class IconFactory
{
    private static Icon? _enabledIcon;
    private static Icon? _disabledIcon;

    /// <summary>Cached full-colour logo icon (tray enabled state, form icons).</summary>
    public static Icon EnabledIcon => _enabledIcon ??= Create(enabled: true);

    /// <summary>Cached greyscale/dimmed logo icon (tray disabled state).</summary>
    public static Icon DisabledIcon => _disabledIcon ??= Create(enabled: false);

    public static Icon Create(bool enabled, int size = 32)
    {
        var bitmap = TryLoadLogoBitmap(size, enabled) ?? DrawFallback(enabled, size);
        var hIcon = bitmap.GetHicon();
        try
        {
            using var temporary = Icon.FromHandle(hIcon);
            return (Icon)temporary.Clone();
        }
        finally
        {
            DestroyIcon(hIcon);
            bitmap.Dispose();
        }
    }

    /// <summary>Decodes the smallest ICO PNG entry that covers <paramref name="size"/> (or the largest available) and scales it.</summary>
    private static Bitmap? TryLoadLogoBitmap(int size, bool enabled)
    {
        using var stream = typeof(IconFactory).Assembly.GetManifestResourceStream("lswitch-gui.ico");
        if (stream is null)
        {
            return null;
        }

        using var all = new MemoryStream();
        stream.CopyTo(all);
        var bytes = all.ToArray();
        if (bytes.Length < 6)
        {
            return null;
        }

        var count = BitConverter.ToUInt16(bytes, 4);
        var bestOffset = -1;
        var bestLength = 0;
        var bestWidth = 0;
        for (var i = 0; i < count; i++)
        {
            var entry = 6 + i * 16;
            if (entry + 16 > bytes.Length)
            {
                break;
            }

            var width = bytes[entry] == 0 ? 256 : bytes[entry];
            var length = BitConverter.ToUInt32(bytes, entry + 8);
            var offset = BitConverter.ToUInt32(bytes, entry + 12);
            // PNG entries start with the PNG signature; BMP/DIB entries are skipped.
            if (offset + 4 > bytes.Length || bytes[offset] != 0x89 || bytes[offset + 1] != 0x50
                || bytes[offset + 2] != 0x4E || bytes[offset + 3] != 0x47)
            {
                continue;
            }

            var better = bestOffset < 0
                || (bestWidth < size && width >= size)
                || (width > bestWidth && width < size)
                || (bestWidth >= size && width >= size && width < bestWidth);
            if (better)
            {
                bestOffset = (int)offset;
                bestLength = (int)length;
                bestWidth = width;
            }
        }

        if (bestOffset < 0 || bestOffset + bestLength > bytes.Length)
        {
            return null;
        }

        using var png = new MemoryStream(bytes, bestOffset, bestLength);
        using var source = new Bitmap(Image.FromStream(png));
        var target = new Bitmap(size, size);
        using (var graphics = Graphics.FromImage(target))
        {
            graphics.Clear(Color.Transparent);
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;
            graphics.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var destination = new Rectangle(0, 0, size, size);
            if (enabled)
            {
                graphics.DrawImage(source, destination);
            }
            else
            {
                using var attributes = new ImageAttributes();
                attributes.SetColorMatrix(new ColorMatrix(new float[][]
                {
                    new[] { 0.299f, 0.299f, 0.299f, 0, 0 },
                    new[] { 0.587f, 0.587f, 0.587f, 0, 0 },
                    new[] { 0.114f, 0.114f, 0.114f, 0, 0 },
                    new[] { 0f, 0f, 0f, 0.55f, 0 },
                    new[] { 0f, 0f, 0f, 0, 1 },
                }));
                graphics.DrawImage(source, destination, 0, 0, source.Width, source.Height,
                    GraphicsUnit.Pixel, attributes);
            }
        }

        return target;
    }

    /// <summary>Original drawn squares, used only when the embedded artwork cannot be loaded.</summary>
    private static Bitmap DrawFallback(bool enabled, int size)
    {
        var bitmap = new Bitmap(size, size);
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

        return bitmap;
    }

    [DllImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool DestroyIcon(IntPtr hIcon);
}
