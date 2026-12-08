using System.Runtime.InteropServices;
using System.Runtime.Versioning;

namespace LabelViewParser.Render;

/// <summary>
/// Draws text with the real Windows font instead of the fallback bitmap font, so a mock preview
/// uses the same face the label does. LABELVIEW records "Arial" in its shared CsFont prototype, and
/// GDI is available on every Windows machine, so no font package is needed.
/// </summary>
[SupportedOSPlatform("windows")]
internal static class GdiText
{
    private const uint DibRgbColors = 0;
    private const uint BiRgb = 0;
    private const int Transparent = 1;
    private const uint DefaultQuality = 0;
    private const uint AntiAliasedQuality = 4;
    private const uint DefaultPitch = 0;
    private const uint VariablePitch = 1;
    private const uint FwNormal = 400;
    private const uint FwBold = 700;

    // Arial's cap height is 1467/2048 of the em size; the measured cap height is converted back.
    private const double ArialCapHeightRatio = 1467.0 / 2048.0;

    public static bool IsAvailable { get; private set; } = OperatingSystem.IsWindows();

    /// <summary>Renders the label's text into a page-sized layer; null when GDI is unavailable.</summary>
    public static byte[]? RenderLayer(
        int width,
        int height,
        string fontFamily,
        IReadOnlyList<TextDraw> drawings)
    {
        if (!IsAvailable)
        {
            return null;
        }

        var layer = new byte[width * height * 3];
        Array.Fill(layer, (byte)255);

        var screen = GetDC(IntPtr.Zero);
        if (screen == IntPtr.Zero)
        {
            IsAvailable = false;
            return null;
        }

        var memory = CreateCompatibleDC(screen);
        var dib = IntPtr.Zero;
        var font = IntPtr.Zero;
        var previousBitmap = IntPtr.Zero;
        var previousFont = IntPtr.Zero;

        try
        {
            var info = new BitmapInfo
            {
                Header = new BitmapInfoHeader
                {
                    Size = (uint)Marshal.SizeOf<BitmapInfoHeader>(),
                    Width = width,
                    Height = -height,
                    Planes = 1,
                    BitCount = 32,
                    Compression = BiRgb,
                },
            };

            dib = CreateDIBSection(memory, ref info, DibRgbColors, out var bits, IntPtr.Zero, 0);
            if (dib == IntPtr.Zero || bits == IntPtr.Zero)
            {
                IsAvailable = false;
                return null;
            }

            previousBitmap = SelectObject(memory, dib);
            SetBkMode(memory, Transparent);

            var white = new byte[width * height * 4];
            Array.Fill(white, (byte)255);
            Marshal.Copy(white, 0, bits, white.Length);

            foreach (var drawing in drawings)
            {
                // Measure once at a reference size, then scale linearly: the label's own preview
                // proves how tall this object's text was, so the mock value must match that height
                // and still fit the object's width.
                var reference = (int)Math.Max(8, drawing.InkHeight);
                var measured = MeasureText(memory, ref font, fontFamily, drawing, reference);
                if (measured.CapHeight <= 0)
                {
                    continue;
                }

                // The preview's ink height is a cap height, so scale the reference size by it. This is
                // LABELVIEW's "fit to frame": the design size is the ceiling and the frame only
                // shrinks text that would overflow.
                var desiredCap = Math.Max(2, drawing.InkHeight);
                var target = reference * (desiredCap / (double)measured.CapHeight);
                if (measured.Width > 0 && measured.Width * (target / reference) > drawing.MaxWidth)
                {
                    target *= drawing.MaxWidth / (measured.Width * (target / reference));
                }

                var emHeight = Math.Clamp((int)Math.Round(target), 6, 4000);
                font = CreateFontW(
                    -emHeight,
                    0,
                    0,
                    0,
                    (int)(drawing.Bold ? FwBold : FwNormal),
                    drawing.Italic ? 1u : 0u,
                    drawing.Underlined ? 1u : 0u,
                    0,
                    0,
                    DefaultQuality,
                    0,
                    AntiAliasedQuality,
                    DefaultPitch | VariablePitch,
                    fontFamily);

                if (font == IntPtr.Zero)
                {
                    continue;
                }

                previousFont = SelectObject(memory, font);

                // TA_LEFT=0, TA_RIGHT=2, TA_CENTER=6. TA_UPDATECP=1 would ignore x/y and draw at
                // the pen position, which parks the text in the top-left corner.
                var align = drawing.Alignment switch
                {
                    "center" => 6u,
                    "right" => 2u,
                    _ => 0u,
                };

                SetTextAlign(memory, align);
                SetTextColor(memory, (uint)(drawing.Red | (drawing.Green << 8) | (drawing.Blue << 16)));

                var extent = MeasureText(memory, ref font, fontFamily, drawing, emHeight, keepFont: true);

                var x = drawing.Alignment switch
                {
                    "center" => (drawing.BoxLeft + drawing.BoxRight) / 2,
                    "right" => drawing.BoxRight,
                    _ => drawing.BoxLeft,
                };

                var y = drawing.CenterY - (extent.Height / 2);
                TextOutW(memory, x, y, drawing.Text, drawing.Text.Length);

                SelectObject(memory, previousFont);
                DeleteObject(font);
                font = IntPtr.Zero;
                previousFont = IntPtr.Zero;
            }

            var bytes = new byte[width * height * 4];
            Marshal.Copy(bits, bytes, 0, bytes.Length);

            for (var i = 0; i < width * height; i++)
            {
                layer[i * 3] = bytes[i * 4 + 2];
                layer[(i * 3) + 1] = bytes[i * 4 + 1];
                layer[(i * 3) + 2] = bytes[i * 4];
            }

            return layer;
        }
        finally
        {
            if (previousFont != IntPtr.Zero)
            {
                SelectObject(memory, previousFont);
            }

            if (font != IntPtr.Zero)
            {
                DeleteObject(font);
            }

            if (previousBitmap != IntPtr.Zero)
            {
                SelectObject(memory, previousBitmap);
            }

            if (dib != IntPtr.Zero)
            {
                DeleteObject(dib);
            }

            DeleteDC(memory);
            ReleaseDC(IntPtr.Zero, screen);
        }
    }

    private static (int Width, int Height, int CapHeight) MeasureText(
        IntPtr memory,
        ref IntPtr font,
        string fontFamily,
        TextDraw drawing,
        int emHeight,
        bool keepFont = false)
    {
        if (!keepFont)
        {
            font = CreateFontW(
                -emHeight,
                0,
                0,
                0,
                (int)(drawing.Bold ? FwBold : FwNormal),
                drawing.Italic ? 1u : 0u,
                drawing.Underlined ? 1u : 0u,
                0,
                0,
                DefaultQuality,
                0,
                AntiAliasedQuality,
                DefaultPitch | VariablePitch,
                fontFamily);

            if (font == IntPtr.Zero)
            {
                return (0, 0, 0);
            }

            var previous = SelectObject(memory, font);
            GetTextExtentPoint32W(memory, drawing.Text, drawing.Text.Length, out var size);
            var capHeight = CapHeight(memory);
            SelectObject(memory, previous);
            DeleteObject(font);
            font = IntPtr.Zero;
            return ((int)size.Width, (int)size.Height, capHeight);
        }

        GetTextExtentPoint32W(memory, drawing.Text, drawing.Text.Length, out var current);
        return ((int)current.Width, (int)current.Height, CapHeight(memory));
    }

    /// <summary>The height of a capital letter, which is what the preview's ink measurement gives.</summary>
    private static int CapHeight(IntPtr memory)
    {
        if (!GetTextMetricsW(memory, out var metric))
        {
            return 0;
        }

        return Math.Max(1, metric.Ascent - metric.InternalLeading);
    }

    internal readonly record struct TextDraw(
        string Text,
        int BoxLeft,
        int BoxRight,
        int CenterY,
        int InkHeight,
        int MaxWidth,
        int MaxHeight,
        string Alignment,
        int RotationDegrees,
        bool Bold,
        bool Italic,
        bool Underlined,
        byte Red,
        byte Green,
        byte Blue);

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfoHeader
    {
        public uint Size;
        public int Width;
        public int Height;
        public ushort Planes;
        public ushort BitCount;
        public uint Compression;
        public uint SizeImage;
        public int XPelsPerMeter;
        public int YPelsPerMeter;
        public uint ClrUsed;
        public uint ClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BitmapInfo
    {
        public BitmapInfoHeader Header;
        public uint Colors;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetDC(IntPtr window);

    [DllImport("user32.dll")]
    private static extern int ReleaseDC(IntPtr window, IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateCompatibleDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteDC(IntPtr dc);

    [DllImport("gdi32.dll")]
    private static extern IntPtr CreateDIBSection(
        IntPtr dc,
        ref BitmapInfo info,
        uint usage,
        out IntPtr bits,
        IntPtr section,
        uint offset);

    [DllImport("gdi32.dll")]
    private static extern IntPtr SelectObject(IntPtr dc, IntPtr obj);

    [DllImport("gdi32.dll")]
    private static extern bool DeleteObject(IntPtr obj);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr CreateFontW(
        int height,
        int width,
        int escapement,
        int orientation,
        int weight,
        uint italic,
        uint underline,
        uint strikeOut,
        uint charSet,
        uint outPrecision,
        uint clipPrecision,
        uint quality,
        uint pitchAndFamily,
        string faceName);

    [DllImport("gdi32.dll")]
    private static extern bool SetTextColor(IntPtr dc, uint color);

    [DllImport("gdi32.dll")]
    private static extern bool SetBkMode(IntPtr dc, int mode);

    [DllImport("gdi32.dll")]
    private static extern uint SetTextAlign(IntPtr dc, uint align);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool TextOutW(IntPtr dc, int x, int y, string text, int count);

    [DllImport("gdi32.dll", CharSet = CharSet.Unicode)]
    private static extern bool GetTextExtentPoint32W(IntPtr dc, string text, int count, out Size size);

    [DllImport("gdi32.dll")]
    private static extern bool GetTextMetricsW(IntPtr dc, out TextMetric metric);

    [StructLayout(LayoutKind.Sequential)]
    private struct Size
    {
        public int Width;
        public int Height;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private struct TextMetric
    {
        public int Height;
        public int Ascent;
        public int Descent;
        public int InternalLeading;
        public int ExternalLeading;
        public int AverageCharWidth;
        public int MaxCharWidth;
        public int Weight;
        public int Overhang;
        public int DigitizedAspectX;
        public int DigitizedAspectY;
        public char FirstChar;
        public char LastChar;
        public char DefaultChar;
        public char BreakChar;
        public byte Italic;
        public byte Underlined;
        public byte StruckOut;
        public byte PitchAndFamily;
        public byte CharSet;
    }
}
