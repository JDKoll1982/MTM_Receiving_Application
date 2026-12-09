using System;
using System.Collections.Concurrent;
using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Measures where a shape glyph's ink actually sits, so a marking can be sized and placed by the shape a
/// reader sees rather than by the box the font reserves for it.
/// </summary>
/// <remarks>
/// A glyph's em box carries leading above and below the shape, and its width depends on side bearings, so
/// asking the font for the box and centring that leaves the shape small and off the middle of the circle.
/// The old overlay pass rendered each glyph once and measured its dark pixels; that measurement is what made
/// the shape fill six tenths of the circle. It is cached because the palette is fixed and the answer depends
/// only on the face, so a run probes each shape at most once.
/// </remarks>
public static class Helper_LabelGlyphInk
{
    /// <summary>The face the palette's shapes are drawn in; it carries every glyph the palette offers.</summary>
    private const string GlyphFontFamily = "Segoe UI Symbol";

    /// <summary>The probe's em in points; every measurement scales linearly from it.</summary>
    private const float ProbeEmPoints = 96f;

    /// <summary>
    /// The resolution the probe renders at. High enough that grid fitting is a small fraction of the glyph,
    /// so the ink measured here matches the ink a much larger printed shape lays down.
    /// </summary>
    private const int ProbeDotsPerInch = 300;

    private const int ProbePixels = 800;

    private const float ProbeOrigin = 120f;

    /// <summary>One probe pixel in millimetres on a page, at the em the probe was rendered with.</summary>
    private static readonly float s_probeMillimetersPerPixel = ProbeEmPoints * 25.4f / 72f
        / (ProbeEmPoints / 72f * ProbeDotsPerInch);

    private static readonly ConcurrentDictionary<string, RectangleF?> s_glyphInks =
        new(StringComparer.Ordinal);

    /// <summary>
    /// The ink of a glyph, in probe pixels, measured from the point the glyph is drawn from.
    /// </summary>
    /// <param name="glyph">The shape's character.</param>
    /// <returns>The ink box, or <c>null</c> when the glyph draws nothing at all.</returns>
    public static RectangleF? Measure(string glyph)
    {
        if (string.IsNullOrEmpty(glyph))
        {
            return null;
        }

        return s_glyphInks.GetOrAdd(glyph, Render);
    }

    /// <summary>
    /// How the glyph is placed in a circle of the given diameter: the face to draw it with and the point to
    /// draw it from, so its ink is centred and takes <paramref name="inkFraction"/> of the diameter.
    /// </summary>
    /// <param name="glyph">The shape's character.</param>
    /// <param name="diameterMillimeters">The circle it goes in.</param>
    /// <param name="inkFraction">How much of the diameter the shape's own ink may take.</param>
    /// <returns>The fit, or <c>null</c> when the glyph draws nothing.</returns>
    public static Model_LabelGlyphFit? Fit(
        string glyph,
        float diameterMillimeters,
        float inkFraction
    )
    {
        var ink = Measure(glyph);

        if (ink is not { } box || diameterMillimeters <= 0f || inkFraction <= 0f)
        {
            return null;
        }

        var longestEdge = Math.Max(box.Width, box.Height);

        if (longestEdge <= 0f)
        {
            return null;
        }

        // Every measurement came from the same probe, so one factor converts probe pixels to millimetres on
        // this circle — for the face's size and for the ink's offset alike.
        var millimetersPerProbePixel = diameterMillimeters * inkFraction / longestEdge;

        return new Model_LabelGlyphFit(
            ProbeEmPoints * 25.4f / 72f * (millimetersPerProbePixel / s_probeMillimetersPerPixel),
            millimetersPerProbePixel,
            box
        );
    }

    /// <summary>
    /// Draws the shape into its circle, sized and centred by the ink the probe measured.
    /// </summary>
    /// <param name="graphics">The device context, already in millimetres.</param>
    /// <param name="glyph">The shape's character.</param>
    /// <param name="circle">The circle to fill, in millimetres.</param>
    /// <param name="inkFraction">How much of the circle the shape's ink may take.</param>
    /// <param name="ink">The colour the shape is drawn in.</param>
    public static void Draw(
        Graphics graphics,
        string glyph,
        RectangleF circle,
        float inkFraction,
        Color ink
    )
    {
        ArgumentNullException.ThrowIfNull(graphics);

        if (Fit(glyph, circle.Height, inkFraction) is not { } fit)
        {
            return;
        }

        using var font = new Font(GlyphFontFamily, fit.EmMillimeters, FontStyle.Regular, GraphicsUnit.Millimeter);
        using var brush = new SolidBrush(ink);
        using var format = (StringFormat)StringFormat.GenericTypographic.Clone();

        format.FormatFlags |= StringFormatFlags.NoClip;
        format.Alignment = StringAlignment.Near;
        format.LineAlignment = StringAlignment.Near;

        // The probe drew from a known origin, so the ink sits at that origin plus the offset it measured.
        // The origin that centres the ink is the circle's centre moved back by the offset and half the ink.
        var originX =
            circle.X
            + (circle.Width / 2f)
            - ((fit.Ink.Left + (fit.Ink.Width / 2f)) * fit.MillimetersPerProbePixel);
        var originY =
            circle.Y
            + (circle.Height / 2f)
            - ((fit.Ink.Top + (fit.Ink.Height / 2f)) * fit.MillimetersPerProbePixel);

        graphics.DrawString(glyph, font, brush, new PointF(originX, originY), format);
    }

    /// <summary>
    /// Renders one glyph and measures the dark pixels it laid down.
    /// </summary>
    /// <param name="glyph">The shape's character.</param>
    /// <returns>The ink box relative to the drawing origin, or <c>null</c> when there is no ink.</returns>
    private static RectangleF? Render(string glyph)
    {
        try
        {
            using var bitmap = new Bitmap(ProbePixels, ProbePixels);
            bitmap.SetResolution(ProbeDotsPerInch, ProbeDotsPerInch);

            // The graphics is released before the pixels are read, because GDI+ does not guarantee that its
            // drawing has reached the bitmap while the graphics is still open.
            using (var graphics = Graphics.FromImage(bitmap))
            {
                graphics.Clear(Color.White);
                graphics.TextRenderingHint = TextRenderingHint.AntiAlias;

                using var font = new Font(GlyphFontFamily, ProbeEmPoints, FontStyle.Regular, GraphicsUnit.Point);
                using var brush = new SolidBrush(Color.Black);
                using var format = (StringFormat)StringFormat.GenericTypographic.Clone();

                format.FormatFlags |= StringFormatFlags.NoClip;
                format.Alignment = StringAlignment.Near;
                format.LineAlignment = StringAlignment.Near;

                graphics.DrawString(glyph, font, brush, new PointF(ProbeOrigin, ProbeOrigin), format);
            }

            return FindInk(bitmap);
        }
        catch (Exception exception) when (exception is ArgumentException or ExternalException)
        {
            // A glyph that cannot be measured is left off rather than stopping the print; the words under the
            // circle still say which marking the lot carries.
            return null;
        }
    }

    /// <summary>
    /// The box the dark pixels of the probe occupy, relative to the point the glyph was drawn from.
    /// </summary>
    private static RectangleF? FindInk(Bitmap bitmap)
    {
        var bounds = new Rectangle(0, 0, bitmap.Width, bitmap.Height);
        var data = bitmap.LockBits(bounds, ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
        var pixels = new byte[Math.Abs(data.Stride) * bitmap.Height];

        var minX = int.MaxValue;
        var maxX = int.MinValue;
        var minY = int.MaxValue;
        var maxY = int.MinValue;

        try
        {
            Marshal.Copy(data.Scan0, pixels, 0, pixels.Length);

            for (var y = 0; y < bitmap.Height; y++)
            {
                var row = y * data.Stride;

                for (var x = 0; x < bitmap.Width; x++)
                {
                    // Blue, green and red; alpha is ignored because the probe is drawn on opaque white.
                    var offset = row + (x * 4);

                    if (pixels[offset + 2] > 127 || pixels[offset + 1] > 127 || pixels[offset] > 127)
                    {
                        continue;
                    }

                    minX = Math.Min(minX, x);
                    maxX = Math.Max(maxX, x);
                    minY = Math.Min(minY, y);
                    maxY = Math.Max(maxY, y);
                }
            }
        }
        finally
        {
            bitmap.UnlockBits(data);
        }

        return maxX >= minX && maxY >= minY
            ? new RectangleF(minX - ProbeOrigin, minY - ProbeOrigin, maxX - minX + 1, maxY - minY + 1)
            : null;
    }
}
