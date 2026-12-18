using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Text;
using System.IO;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Draws a label onto a device context in millimetres, which is the unit the label's own geometry is
/// stored in. The same drawing is used for the printer and for a rendered preview, so a preview
/// proves what the printer will do.
/// </summary>
public static class Helper_LabelPageRenderer
{
    /// <summary>
    /// Arial's capital letters are 1467/2048 of the em, so a measured cap height converts to the em
    /// size the font is created with.
    /// </summary>
    private const double ArialCapHeightRatio = 1467.0 / 2048.0;

    /// <summary>How many times a value may shrink before it is accepted as fitting the frame.</summary>
    private const int FitToFramePasses = 4;

    /// <summary>The face the lot marking's shape is drawn in; it has every glyph the palette offers.</summary>
    private const string GlyphFontFamily = "Segoe UI Symbol";

    /// <summary>The face the marking's heading and caption are drawn in, matching the tag's own text.</summary>
    private const string WordsFontFamily = "Segoe UI";

    /// <summary>The marking's ring, in points, as the separate overlay pass drew it.</summary>
    private const float RingWidthPoints = 3f;

    /// <summary>The marking heading's rule, in points.</summary>
    private const float UnderlineWidthPoints = 2f;

    /// <summary>How much of the circle the shape fills, measured across its own ink.</summary>
    private const float GlyphInkFraction = 0.60f;

    /// <summary>The caption's and heading's em, as a fraction of the circle's diameter.</summary>
    private const float CaptionEmFraction = 0.15f;

    /// <summary>How far below the circle the caption starts, as a fraction of the diameter.</summary>
    private const float CaptionGapFraction = 0.04f;

    /// <summary>How far above the circle the heading starts, as a fraction of the diameter.</summary>
    private const float HeadingLiftFraction = 0.30f;

    /// <summary>Paper left at the sheet's edge, so a caption centred on the circle never runs off it.</summary>
    private const float CaptionPageMarginMillimeters = 2f;

    /// <summary>How wide a box the caption and heading are given, so a long one is not clipped.</summary>
    private const float WordsBoxMillimeters = 101.6f;

    /// <summary>
    /// The fill luminance below which black ink stops showing. Set so the palette's black swatch takes a
    /// white shape while its purple swatch keeps a black one.
    /// </summary>
    private const float MinimumDarkFillLuminance = 0.05f;

    /// <summary>
    /// Draws every control of the label. The caller sets the graphics page unit to millimetres and
    /// leaves the origin at the page's top-left corner, which is where the label's geometry starts.
    /// </summary>
    /// <param name="graphics">The device context to draw on.</param>
    /// <param name="layout">The label to draw.</param>
    /// <exception cref="ArgumentNullException">A required argument is missing.</exception>
    public static void Draw(Graphics graphics, Model_LabelLayout layout)
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(layout);

        var previousUnit = graphics.PageUnit;
        graphics.PageUnit = GraphicsUnit.Millimeter;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.SmoothingMode = SmoothingMode.HighQuality;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

        try
        {
            DrawElements(graphics, layout);
        }
        finally
        {
            graphics.PageUnit = previousUnit;
        }
    }

    /// <summary>
    /// Draws every control of the label inside the area the printer can actually mark, shrinking and
    /// centring it so no frame is cut off by the printer's unprintable edge.
    /// </summary>
    /// <param name="graphics">The device context to draw on.</param>
    /// <param name="layout">The label to draw.</param>
    /// <param name="printableAreaMillimeters">
    /// The page area the printer will mark, in millimetres from the page's top-left corner.
    /// </param>
    /// <exception cref="ArgumentNullException">A required argument is missing.</exception>
    public static void DrawFitted(
        Graphics graphics,
        Model_LabelLayout layout,
        RectangleF printableAreaMillimeters
    )
    {
        ArgumentNullException.ThrowIfNull(graphics);
        ArgumentNullException.ThrowIfNull(layout);

        var fit = ResolveFit(layout, printableAreaMillimeters);
        var previousUnit = graphics.PageUnit;
        var state = graphics.Save();

        graphics.PageUnit = GraphicsUnit.Millimeter;
        graphics.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
        graphics.SmoothingMode = SmoothingMode.HighQuality;
        graphics.InterpolationMode = InterpolationMode.HighQualityBicubic;

        try
        {
            graphics.TranslateTransform(
                printableAreaMillimeters.Left + fit.OffsetXMillimeters,
                printableAreaMillimeters.Top + fit.OffsetYMillimeters
            );
            graphics.ScaleTransform(fit.Scale, fit.Scale);

            DrawElements(graphics, layout);
        }
        finally
        {
            graphics.Restore(state);
            graphics.PageUnit = previousUnit;
        }
    }

    /// <summary>
    /// Works out how the label fits the area the printer can mark. The label is the design's own size and
    /// is only ever shrunk, so a printer that can mark the whole sheet prints it at its measured size and
    /// one that cannot still gets every frame on the paper.
    /// </summary>
    /// <param name="layout">The label being placed.</param>
    /// <param name="printableAreaMillimeters">The area the printer will mark, in millimetres.</param>
    /// <returns>The scale and the offset that centre the label in that area.</returns>
    /// <exception cref="ArgumentNullException">A required argument is missing.</exception>
    public static Model_LabelFit ResolveFit(
        Model_LabelLayout layout,
        RectangleF printableAreaMillimeters
    )
    {
        ArgumentNullException.ThrowIfNull(layout);

        var pageWidth = (float)layout.Page.WidthMillimeters;
        var pageHeight = (float)layout.Page.HeightMillimeters;
        var availableWidth = printableAreaMillimeters.Width;
        var availableHeight = printableAreaMillimeters.Height;

        if (
            pageWidth <= 0f
            || pageHeight <= 0f
            || availableWidth <= 0f
            || availableHeight <= 0f
            || float.IsNaN(availableWidth)
            || float.IsNaN(availableHeight)
        )
        {
            return new Model_LabelFit(1f, 0f, 0f);
        }

        var scale = Math.Min(
            1f,
            Math.Min(availableWidth / pageWidth, availableHeight / pageHeight)
        );

        return new Model_LabelFit(
            scale,
            (availableWidth - (pageWidth * scale)) / 2f,
            (availableHeight - (pageHeight * scale)) / 2f
        );
    }

    private static void DrawElements(Graphics graphics, Model_LabelLayout layout)
    {
        foreach (var element in layout.Elements)
        {
            switch (element)
            {
                case Model_LabelTextElement text:
                    DrawText(graphics, text);
                    break;

                case Model_LabelLineElement line:
                    DrawLine(graphics, line);
                    break;

                case Model_LabelArrowElement arrow:
                    DrawBlockArrow(graphics, arrow);
                    break;

                case Model_LabelImageElement image:
                    DrawImage(graphics, image);
                    break;

                case Model_LabelBarcodeElement barcode:
                    DrawBarcode(graphics, barcode);
                    break;

                case Model_LabelLotMarkElement lotMark:
                    DrawLotMark(graphics, lotMark);
                    break;
            }
        }
    }

    /// <summary>
    /// Renders the label to a bitmap at the given resolution, for previewing or for a print check.
    /// </summary>
    /// <param name="layout">The label to render.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered label.</returns>
    public static Bitmap Render(Model_LabelLayout layout, float dotsPerInch)
    {
        ArgumentNullException.ThrowIfNull(layout);

        var width = Math.Max(1, (int)Math.Round(layout.Page.WidthMillimeters / 25.4 * dotsPerInch));
        var height = Math.Max(1, (int)Math.Round(layout.Page.HeightMillimeters / 25.4 * dotsPerInch));

        var bitmap = new Bitmap(width, height);
        bitmap.SetResolution(dotsPerInch, dotsPerInch);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        Draw(graphics, layout);

        return bitmap;
    }

    /// <summary>
    /// Renders one sheet of a job: the whole page at the given resolution with the label placed exactly
    /// where the printer would place it. The print preview uses this instead of recording a metafile per
    /// page, because recording a page costs about two hundred milliseconds whatever is drawn on it.
    /// </summary>
    /// <param name="layout">The label being placed.</param>
    /// <param name="pageMillimeters">The sheet the job describes, in millimetres.</param>
    /// <param name="printableAreaMillimeters">The area the printer will mark, in millimetres.</param>
    /// <param name="dotsPerInch">The resolution to render at.</param>
    /// <returns>The rendered sheet.</returns>
    /// <exception cref="ArgumentNullException">A required argument is missing.</exception>
    public static Bitmap RenderFitted(
        Model_LabelLayout layout,
        SizeF pageMillimeters,
        RectangleF printableAreaMillimeters,
        float dotsPerInch
    )
    {
        ArgumentNullException.ThrowIfNull(layout);

        var width = Math.Max(1, (int)Math.Round(pageMillimeters.Width / 25.4f * dotsPerInch));
        var height = Math.Max(1, (int)Math.Round(pageMillimeters.Height / 25.4f * dotsPerInch));

        var bitmap = new Bitmap(width, height);
        bitmap.SetResolution(dotsPerInch, dotsPerInch);

        using var graphics = Graphics.FromImage(bitmap);
        graphics.Clear(Color.White);
        DrawFitted(graphics, layout, printableAreaMillimeters);

        return bitmap;
    }

    private static void DrawText(Graphics graphics, Model_LabelTextElement element)
    {
        var frame = new RectangleF(
            (float)element.LeftMillimeters,
            (float)element.TopMillimeters,
            (float)element.WidthMillimeters,
            (float)element.HeightMillimeters
        );

        if (element.BorderColour is { } borderColour)
        {
            using var pen = new Pen(
                borderColour,
                (float)Math.Max(0.05, element.BorderWidthMillimeters)
            );

            graphics.DrawRectangle(
                pen,
                frame.X,
                frame.Y,
                frame.Width,
                frame.Height
            );
        }

        if (string.IsNullOrEmpty(element.Text))
        {
            return;
        }

        using var brush = new SolidBrush(element.Style.Colour);
        using var format = new StringFormat(StringFormatFlags.NoWrap | StringFormatFlags.NoClip)
        {
            Alignment = element.Style.Alignment switch
            {
                Enum_LabelAlignment.Center => StringAlignment.Center,
                Enum_LabelAlignment.Right => StringAlignment.Far,
                _ => StringAlignment.Near,
            },
            LineAlignment = StringAlignment.Center,
            Trimming = StringTrimming.None,
        };

        var style = FontStyle.Regular;
        if (element.Style.Bold)
        {
            style |= FontStyle.Bold;
        }

        if (element.Style.Italic)
        {
            style |= FontStyle.Italic;
        }

        if (element.Style.Underlined)
        {
            style |= FontStyle.Underline;
        }

        // A quarter turn swaps which way the text runs, so "fit to frame" has to measure against the
        // frame's height rather than its width. The text is measured and drawn in its own unrotated box
        // and the box is turned about the frame's centre, which keeps the frames in the label file as
        // the design states them.
        var quarterTurn = IsQuarterTurn(element.RotationDegrees);
        var drawingWidth = quarterTurn ? frame.Height : frame.Width;
        var drawingHeight = quarterTurn ? frame.Width : frame.Height;

        var emMillimeters = element.Style.CapHeightMillimeters / ArialCapHeightRatio;

        using var font = CreateFittedFont(
            graphics,
            element,
            emMillimeters,
            style,
            drawingWidth
        );

        var state = graphics.Save();

        try
        {
            if (element.RotationDegrees % 360 != 0)
            {
                graphics.TranslateTransform(frame.X + (frame.Width / 2f), frame.Y + (frame.Height / 2f));

                // The label file counts counter-clockwise, and GDI+ counts clockwise because its y axis
                // grows downwards, so the angle is negated.
                graphics.RotateTransform((float)-element.RotationDegrees);
            }

            var box = new RectangleF(
                element.RotationDegrees % 360 == 0 ? frame.X : -(drawingWidth / 2f),
                element.RotationDegrees % 360 == 0 ? frame.Y : -(drawingHeight / 2f),
                drawingWidth,
                drawingHeight
            );

            graphics.DrawString(element.Text, font, brush, box, format);
        }
        finally
        {
            graphics.Restore(state);
        }
    }

    /// <summary>True when the turn swaps which way the text runs, which a quarter turn does.</summary>
    private static bool IsQuarterTurn(double degrees)
    {
        var normalised = Math.Abs(degrees % 360);

        return Math.Abs(normalised - 90) < 0.01 || Math.Abs(normalised - 270) < 0.01;
    }

    /// <summary>
    /// Builds the face at the design's size, then shrinks it only if the value would overflow the
    /// frame width. That is LABELVIEW's "fit to frame": the design size is the ceiling, and the frame
    /// can only take text down from it.
    /// </summary>
    private static Font CreateFittedFont(
        Graphics graphics,
        Model_LabelTextElement element,
        double emMillimeters,
        FontStyle style,
        double frameWidth)
    {
        var reference = new Font(
            element.Style.FontFamily,
            (float)Math.Max(0.1, emMillimeters),
            style,
            GraphicsUnit.Millimeter
        );

        var width = MeasureWidth(graphics, element.Text, reference);

        if (width <= frameWidth || width <= 0)
        {
            return reference;
        }

        var scale = frameWidth / width;
        reference.Dispose();

        for (var pass = 0; pass < FitToFramePasses; pass++)
        {
            var fitted = new Font(
                element.Style.FontFamily,
                (float)Math.Max(0.1, emMillimeters * scale),
                style,
                GraphicsUnit.Millimeter
            );

            var fittedWidth = MeasureWidth(graphics, element.Text, fitted);
            if (fittedWidth <= frameWidth || fittedWidth <= 0)
            {
                return fitted;
            }

            fitted.Dispose();
            scale *= frameWidth / fittedWidth;
        }

        return new Font(
            element.Style.FontFamily,
            (float)Math.Max(0.1, emMillimeters * scale),
            style,
            GraphicsUnit.Millimeter
        );
    }

    private static float MeasureWidth(Graphics graphics, string text, Font font)
    {
        using var format = new StringFormat(StringFormatFlags.NoWrap)
        {
            Trimming = StringTrimming.None,
        };

        return graphics.MeasureString(text, font, new PointF(0, 0), format).Width;
    }

    private static void DrawLine(Graphics graphics, Model_LabelLineElement element)
    {
        if (element.IsDashed)
        {
            // A dashed rule is a cut line: one hairline down the middle of the frame it describes, so the
            // guide lands where the frame's centre is rather than where its top-left corner happens to be.
            var thickness = (float)Math.Max(0.05, Math.Min(element.WidthMillimeters, element.HeightMillimeters));
            var horizontal = element.WidthMillimeters >= element.HeightMillimeters;

            var startX = horizontal
                ? (float)element.LeftMillimeters
                : (float)(element.LeftMillimeters + (element.WidthMillimeters / 2d));
            var startY = horizontal
                ? (float)(element.TopMillimeters + (element.HeightMillimeters / 2d))
                : (float)element.TopMillimeters;

            var endX = horizontal ? (float)element.RightMillimeters : startX;
            var endY = horizontal ? startY : (float)element.BottomMillimeters;

            using var pen = new Pen(Color.Black, thickness)
            {
                DashStyle = System.Drawing.Drawing2D.DashStyle.Dash,
            };

            graphics.DrawLine(pen, startX, startY, endX, endY);
            return;
        }

        using var brush = new SolidBrush(Color.Black);
        graphics.FillRectangle(
            brush,
            (float)element.LeftMillimeters,
            (float)element.TopMillimeters,
            (float)Math.Max(0.05, element.WidthMillimeters),
            (float)Math.Max(0.05, element.HeightMillimeters)
        );
    }

    /// <summary>
    /// Draws a solid block arrow: a vertical shaft with a triangular head pointing up or down inside
    /// the frame. The proportions match the mockup's arrow, which filled most of its box.
    /// </summary>
    private static void DrawBlockArrow(Graphics graphics, Model_LabelArrowElement element)
    {
        var width = (float)element.WidthMillimeters;
        var height = (float)element.HeightMillimeters;

        if (width <= 0f || height <= 0f)
        {
            return;
        }

        const float arrowWidthFraction = 0.68f;
        const float shaftWidthFraction = 0.42f;
        const float verticalInsetFraction = 0.10f;
        const float headHeightFraction = 0.45f;

        var arrowWidth = width * arrowWidthFraction;
        var shaftWidth = arrowWidth * shaftWidthFraction;
        var centerX = (float)element.LeftMillimeters + (width / 2f);
        var top = (float)element.TopMillimeters + (height * verticalInsetFraction);
        var bottom = (float)element.BottomMillimeters - (height * verticalInsetFraction);
        var headHeight = (bottom - top) * headHeightFraction;

        using var brush = new SolidBrush(Color.Black);

        if (element.PointsUp)
        {
            var headBaseY = top + headHeight;
            graphics.FillRectangle(brush, centerX - (shaftWidth / 2f), headBaseY, shaftWidth, bottom - headBaseY);
            graphics.FillPolygon(
                brush,
                [
                    new PointF(centerX, top),
                    new PointF(centerX + (arrowWidth / 2f), headBaseY),
                    new PointF(centerX - (arrowWidth / 2f), headBaseY),
                ]
            );
            return;
        }

        var downHeadBaseY = bottom - headHeight;
        graphics.FillRectangle(brush, centerX - (shaftWidth / 2f), top, shaftWidth, downHeadBaseY - top);
        graphics.FillPolygon(
            brush,
            [
                new PointF(centerX, bottom),
                new PointF(centerX + (arrowWidth / 2f), downHeadBaseY),
                new PointF(centerX - (arrowWidth / 2f), downHeadBaseY),
            ]
        );
    }

    private static void DrawImage(Graphics graphics, Model_LabelImageElement element)
    {
        var image = LoadImage(element.ImagePath);

        if (image is null)
        {
            return;
        }

        // GDI+ rejects a cached Image that is drawn on two threads at once, which happens when
        // previews are refreshed faster than they finish. Serialise each cached image's draw calls.
        lock (image)
        {
            graphics.DrawImage(
                image,
                new RectangleF(
                    (float)element.LeftMillimeters,
                    (float)element.TopMillimeters,
                    (float)element.WidthMillimeters,
                    (float)element.HeightMillimeters
                )
            );
        }
    }

    /// <summary>
    /// The graphics a label draws, decoded once per file instead of once per page. A run of twenty tags
    /// used to decode the logo and the weld graphic forty times; the key carries the file's write time, so
    /// a replaced logo is picked up on the next render rather than masked by a stale copy.
    /// </summary>
    private static readonly ConcurrentDictionary<ImageKey, Lazy<Image?>> s_images = new();

    private readonly record struct ImageKey(string Path, long WrittenTicks);

    private static Image? LoadImage(string path)
    {
        if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
        {
            return null;
        }

        ImageKey key;

        try
        {
            key = new ImageKey(path, File.GetLastWriteTimeUtc(path).Ticks);
        }
        catch (IOException)
        {
            return null;
        }

        return s_images
            .GetOrAdd(key, static entry => new Lazy<Image?>(() => ReadImage(entry.Path)))
            .Value;
    }

    private static Image? ReadImage(string path)
    {
        try
        {
            using var stream = new MemoryStream(File.ReadAllBytes(path));
            using var source = Image.FromStream(stream);
            return new Bitmap(source);
        }
        catch (Exception exception)
            when (
                exception is IOException
                    or UnauthorizedAccessException
                    or ArgumentException
                    or OutOfMemoryException
            )
        {
            return null;
        }
    }

    private static void DrawBarcode(Graphics graphics, Model_LabelBarcodeElement element)
    {
        var isCode39 = element.Symbology == Enum_LabelBarcodeSymbology.Code39;
        var value = isCode39
            ? Helper_Code39.Sanitize(element.Value)
            : Helper_Code128.Sanitize(element.Value);

        if (value.Length == 0)
        {
            return;
        }

        IReadOnlyList<int> widths = isCode39
            ? Helper_Code39.Encode(value)
            : Helper_Code128.Encode(value);
        var modules = isCode39
            ? Helper_Code39.TotalModules(widths)
            : Helper_Code128.TotalModules(widths);
        var moduleWidth = element.WidthMillimeters / modules;
        IReadOnlyList<(int Offset, int Width)> bars = isCode39
            ? Helper_Code39.Bars(widths)
            : Helper_Code128.Bars(widths);

        using var brush = new SolidBrush(Color.Black);

        foreach (var (offset, barWidth) in bars)
        {
            graphics.FillRectangle(
                brush,
                (float)(element.LeftMillimeters + (offset * moduleWidth)),
                (float)element.TopMillimeters,
                (float)Math.Max(0.01, barWidth * moduleWidth),
                (float)element.HeightMillimeters
            );
        }
    }

    /// <summary>
    /// Draws the lot's marking: a filled circle ringed in black with the lot's shape inside it, the
    /// colour and shape spelled out underneath, and an underlined heading above.
    /// </summary>
    /// <remarks>
    /// This is the marking the separate overlay pass used to print onto an already-printed tag, so the
    /// proportions are its own: a ring three points wide, the glyph six tenths of the circle across, and
    /// the caption and heading at fifteen percent of the diameter. A marking is a black shape, so the
    /// glyph is black except on a fill dark enough to swallow it, where it turns white rather than
    /// disappearing.
    /// </remarks>
    private static void DrawLotMark(Graphics graphics, Model_LabelLotMarkElement element)
    {
        if (string.IsNullOrWhiteSpace(element.Glyph))
        {
            return;
        }

        var radius = (float)(element.DiameterMillimeters / 2d);
        var circle = new RectangleF(
            (float)element.CentreXMillimeters - radius,
            (float)element.CentreYMillimeters - radius,
            (float)element.DiameterMillimeters,
            (float)element.DiameterMillimeters
        );

        var previousSmoothing = graphics.SmoothingMode;
        graphics.SmoothingMode = SmoothingMode.AntiAlias;

        try
        {
            using (var fill = new SolidBrush(element.FillColor))
            {
                graphics.FillEllipse(fill, circle);
            }

            using (var ring = new Pen(Color.Black, RingWidthPoints / 72f * 25.4f))
            {
                graphics.DrawEllipse(ring, circle);
            }

            DrawLotMarkGlyph(graphics, circle, element);

            var emMillimeters = element.CaptionCapHeightMillimeters is { } captionCapHeight
                ? (float)(captionCapHeight / ArialCapHeightRatio)
                : (float)element.DiameterMillimeters * CaptionEmFraction;

            DrawLotMarkWords(
                graphics,
                element.Caption,
                (float)element.CentreXMillimeters,
                (float)element.CentreYMillimeters
                    + radius
                    + ((float)element.DiameterMillimeters * CaptionGapFraction),
                emMillimeters,
                underline: false,

                // The caption is centred on the circle, so a long one such as "Pink Lightning Bolt" would
                // otherwise run off the left edge of the sheet. It is shrunk to stay on the paper.
                maxWidthMillimeters: Math.Max(
                    10f,
                    (float)(element.CentreXMillimeters - CaptionPageMarginMillimeters) * 2f
                )
            );

            DrawLotMarkWords(
                graphics,
                element.Heading,
                (float)element.CentreXMillimeters,
                (float)element.CentreYMillimeters
                    - radius
                    - ((float)element.DiameterMillimeters * HeadingLiftFraction),
                emMillimeters,
                underline: true
            );
        }
        finally
        {
            graphics.SmoothingMode = previousSmoothing;
        }
    }

    /// <summary>
    /// Draws the shape in the circle, sized and centred on the circle by the glyph's own ink rather than by
    /// its em box: an em box carries leading above and below the shape, so a shape sized and centred by it
    /// came out small and off the middle of the ring.
    /// </summary>
    private static void DrawLotMarkGlyph(
        Graphics graphics,
        RectangleF circle,
        Model_LabelLotMarkElement element
    ) =>
        Helper_LabelGlyphInk.Draw(
            graphics,
            element.Glyph,
            circle,
            GlyphInkFraction,
            InkFor(element.FillColor)
        );

    private static void DrawLotMarkWords(
        Graphics graphics,
        string text,
        float centreX,
        float top,
        float emMillimeters,
        bool underline,
        float maxWidthMillimeters = 0f
    )
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return;
        }

        // A box wide enough for a long part number, centred on the circle, so the words are not clipped.
        var box = new RectangleF(centreX - (WordsBoxMillimeters / 2f), top, WordsBoxMillimeters, emMillimeters * 2f);

        using var format = new StringFormat(StringFormatFlags.NoClip)
        {
            Alignment = StringAlignment.Center,
            LineAlignment = StringAlignment.Near,
        };

        var fittedEm = emMillimeters;
        var font = new Font(WordsFontFamily, fittedEm, FontStyle.Bold, GraphicsUnit.Millimeter);

        if (maxWidthMillimeters > 0f)
        {
            var width = graphics.MeasureString(text, font, new PointF(0f, 0f), format).Width;

            if (width > maxWidthMillimeters && width > 0f)
            {
                font.Dispose();
                fittedEm *= maxWidthMillimeters / width;
                font = new Font(WordsFontFamily, fittedEm, FontStyle.Bold, GraphicsUnit.Millimeter);
            }
        }

        using (font)
        using (var brush = new SolidBrush(Color.Black))
        {
            graphics.DrawString(text, font, brush, box, format);

            if (!underline)
            {
                return;
            }

            // The tag's own headings are underlined, so the marking's heading is too.
            var size = graphics.MeasureString(text, font, new PointF(0f, 0f), format);
            using var pen = new Pen(Color.Black, UnderlineWidthPoints / 72f * 25.4f);

            graphics.DrawLine(
                pen,
                centreX - (size.Width / 2f),
                top + size.Height,
                centreX + (size.Width / 2f),
                top + size.Height
            );
        }
    }

    /// <summary>
    /// The ink for the shape: black, except on a fill dark enough that black would not show, where the
    /// shape turns white rather than vanishing into the circle.
    /// </summary>
    /// <param name="fill">The circle's fill colour.</param>
    /// <returns>The colour to draw the shape in.</returns>
    public static Color InkFor(Color fill)
    {
        static float Linearize(byte channel)
        {
            var srgb = channel / 255f;

            return srgb <= 0.03928f
                ? srgb / 12.92f
                : (float)Math.Pow((srgb + 0.055) / 1.055, 2.4);
        }

        var luminance =
            (0.2126f * Linearize(fill.R))
            + (0.7152f * Linearize(fill.G))
            + (0.0722f * Linearize(fill.B));

        return luminance < MinimumDarkFillLuminance ? Color.White : Color.Black;
    }
}
