using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Paints a planned reference-book page from its measured primitives. It never measures, wraps or
/// paginates; those decisions were made once by the planner so preview and spool agree.
/// </summary>
public static class Helper_ReferenceBookPageRenderer
{
    /// <summary>Draws one planned page at its physical millimetre coordinates.</summary>
    /// <param name="graphics">The destination surface.</param>
    /// <param name="page">The planned page to paint.</param>
    public static void Draw(Graphics graphics, Model_PrintReferencePage page)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(page);

        var previousUnit = graphics.PageUnit;

        try
        {
            graphics.PageUnit = GraphicsUnit.Millimeter;

            var fonts = new Dictionary<(float Size, bool Bold), Font>();
            var brushes = new Dictionary<string, SolidBrush>(StringComparer.OrdinalIgnoreCase);
            var pens = new Dictionary<(string Color, int Width), Pen>();

            try
            {
                foreach (var element in page.Elements)
                {
                    switch (element.Kind)
                    {
                        case Enum_PrintReferenceElementKind.Rectangle:
                            DrawRectangle(graphics, element, brushes, pens);
                            break;

                        case Enum_PrintReferenceElementKind.Line:
                            DrawLine(graphics, element, pens);
                            break;

                        case Enum_PrintReferenceElementKind.Text:
                            DrawText(graphics, element, fonts, brushes);
                            break;

                        case Enum_PrintReferenceElementKind.Image:
                            DrawImage(graphics, element);
                            break;
                    }
                }
            }
            finally
            {
                foreach (var font in fonts.Values)
                {
                    font.Dispose();
                }

                foreach (var brush in brushes.Values)
                {
                    brush.Dispose();
                }

                foreach (var pen in pens.Values)
                {
                    pen.Dispose();
                }
            }
        }
        finally
        {
            graphics.PageUnit = previousUnit;
        }
    }

    /// <summary>
    /// Renders one planned page to a PNG at the requested resolution, used when the document is written
    /// through the PDF service so the saved copy keeps the same planner and painter.
    /// </summary>
    /// <param name="page">The planned page.</param>
    /// <param name="pageWidthMm">The sheet width in millimetres.</param>
    /// <param name="pageHeightMm">The sheet height in millimetres.</param>
    /// <param name="dpi">Output resolution.</param>
    /// <returns>The PNG bytes.</returns>
    public static byte[] RenderPageToPng(
        Model_PrintReferencePage page,
        float pageWidthMm,
        float pageHeightMm,
        int dpi = 200
    )
    {
        ArgumentNullException.ThrowIfNull(page);

        var widthPx = Math.Max(1, (int)Math.Ceiling(pageWidthMm * dpi / 25.4f));
        var heightPx = Math.Max(1, (int)Math.Ceiling(pageHeightMm * dpi / 25.4f));

        using var bitmap = new Bitmap(widthPx, heightPx, PixelFormat.Format24bppRgb);

        bitmap.SetResolution(dpi, dpi);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);

        Draw(graphics, page);

        using var stream = new MemoryStream();
        bitmap.Save(stream, ImageFormat.Png);

        return stream.ToArray();
    }

    internal static bool TryGetImageSize(byte[]? bytes, out Size size)
    {
        size = Size.Empty;

        if (bytes is not { Length: > 0 })
        {
            return false;
        }

        try
        {
            using var stream = new MemoryStream(bytes, writable: false);
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);

            if (image.Width <= 0 || image.Height <= 0)
            {
                return false;
            }

            size = image.Size;
            return true;
        }
        catch (Exception exception)
            when (exception is ArgumentException or IOException or ExternalException or NotSupportedException)
        {
            return false;
        }
    }

    private static void DrawRectangle(
        Graphics graphics,
        Model_PrintReferenceElement element,
        Dictionary<string, SolidBrush> brushes,
        Dictionary<(string Color, int Width), Pen> pens
    )
    {
        if (!string.IsNullOrWhiteSpace(element.FillHex))
        {
            var brush = BrushFor(brushes, element.FillHex);

            graphics.FillRectangle(brush, element.Bounds);
        }

        if (!string.IsNullOrWhiteSpace(element.StrokeHex) && element.StrokeWidthMm > 0f)
        {
            var pen = PenFor(pens, element.StrokeHex, element.StrokeWidthMm);

            graphics.DrawRectangle(
                pen,
                element.Bounds.Left,
                element.Bounds.Top,
                element.Bounds.Width,
                element.Bounds.Height
            );
        }
    }

    private static void DrawLine(
        Graphics graphics,
        Model_PrintReferenceElement element,
        Dictionary<(string Color, int Width), Pen> pens
    )
    {
        if (string.IsNullOrWhiteSpace(element.StrokeHex) || element.StrokeWidthMm <= 0f)
        {
            return;
        }

        var pen = PenFor(pens, element.StrokeHex, element.StrokeWidthMm);

        graphics.DrawLine(
            pen,
            element.Bounds.Left,
            element.Bounds.Top,
            element.Bounds.Right,
            element.Bounds.Bottom
        );
    }

    private static void DrawText(
        Graphics graphics,
        Model_PrintReferenceElement element,
        Dictionary<(float Size, bool Bold), Font> fonts,
        Dictionary<string, SolidBrush> brushes
    )
    {
        if (element.Lines is not { Count: > 0 } lines)
        {
            return;
        }

        var font = FontFor(fonts, element.FontSizePt, element.Bold);
        var brush = BrushFor(brushes, element.ColorHex ?? Helper_ReferenceBookStyle.Text);
        var lineHeight =
            element.LineHeightMm > 0f
                ? element.LineHeightMm
                : Math.Max(1f, font.GetHeight(graphics));

        using var format = new StringFormat(StringFormat.GenericTypographic)
        {
            Alignment = element.Align switch
            {
                Enum_PrintReferenceTextAlign.Center => StringAlignment.Center,
                Enum_PrintReferenceTextAlign.Right => StringAlignment.Far,
                _ => StringAlignment.Near,
            },
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.None,
            FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.NoClip,
        };

        for (var index = 0; index < lines.Count; index++)
        {
            var frame = new RectangleF(
                element.Bounds.Left,
                element.Bounds.Top + (index * lineHeight),
                element.Bounds.Width,
                lineHeight
            );

            graphics.DrawString(lines[index], font, brush, frame, format);
        }
    }

    private static void DrawImage(Graphics graphics, Model_PrintReferenceElement element)
    {
        if (element.Image is not { Length: > 0 })
        {
            return;
        }

        try
        {
            using var stream = new MemoryStream(element.Image, writable: false);
            using var image = Image.FromStream(stream, useEmbeddedColorManagement: false, validateImageData: true);

            if (image.Width <= 0 || image.Height <= 0)
            {
                return;
            }

            var scale = Math.Min(
                element.Bounds.Width / image.Width,
                element.Bounds.Height / image.Height
            );
            var width = image.Width * scale;
            var height = image.Height * scale;
            var frame = new RectangleF(
                element.Bounds.Left + ((element.Bounds.Width - width) / 2f),
                element.Bounds.Top + ((element.Bounds.Height - height) / 2f),
                width,
                height
            );

            var previousMode = graphics.InterpolationMode;
            graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

            try
            {
                graphics.DrawImage(image, frame);
            }
            finally
            {
                graphics.InterpolationMode = previousMode;
            }
        }
        catch (Exception exception)
            when (exception is ArgumentException or IOException or ExternalException or NotSupportedException)
        {
            // The planner already substituted the fallback; an undecodable byte array is simply omitted.
        }
    }

    private static Font FontFor(
        Dictionary<(float Size, bool Bold), Font> fonts,
        float sizePt,
        bool bold
    )
    {
        var key = (sizePt, bold);

        if (!fonts.TryGetValue(key, out var font))
        {
            font = new Font(
                "Segoe UI",
                sizePt,
                bold ? FontStyle.Bold : FontStyle.Regular,
                GraphicsUnit.Point
            );
            fonts[key] = font;
        }

        return font;
    }

    private static SolidBrush BrushFor(Dictionary<string, SolidBrush> brushes, string hex)
    {
        if (!brushes.TryGetValue(hex, out var brush))
        {
            brush = new SolidBrush(ColorTranslator.FromHtml(hex));
            brushes[hex] = brush;
        }

        return brush;
    }

    private static Pen PenFor(
        Dictionary<(string Color, int Width), Pen> pens,
        string hex,
        float widthMm
    )
    {
        var key = (hex, (int)Math.Round(widthMm * 1000f));

        if (!pens.TryGetValue(key, out var pen))
        {
            pen = new Pen(ColorTranslator.FromHtml(hex), widthMm);
            pens[key] = pen;
        }

        return pen;
    }
}
