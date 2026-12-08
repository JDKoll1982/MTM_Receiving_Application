using LabelViewParser.LabelView;
using LabelViewParser.Preview;

namespace LabelViewParser.Render;

/// <summary>
/// Builds a preview of the label with mock data. The label's own embedded preview is the base layer
/// because it carries what the parser does not decode: the real font metrics, the colours, the logos,
/// the rules and the object frames. Only the text that comes from data is erased and redrawn, so a
/// variant shows the true layout carrying different values.
/// </summary>
internal static class LabelRenderer
{
    private const double PixelsPerMillimeter = 4.0;
    private const int CaptionHeight = 22;
    private const int BorderInset = 2;

    /// <summary>
    /// A slant shows up as this fraction of the cap height shifting between the design's ink and our
    /// own upright rendering of the same string.
    /// </summary>
    private const double ItalicDriftRatio = 0.07;

    private static readonly GdiText.TextDraw s_emptyDraw = new(
        string.Empty, 0, 0, 0, 1, 1, 1, "left", 0, false, false, false, 0, 0, 0);

    public static (int Width, int Height, byte[] Rgb) Render(
        LabelDocument document,
        EvaluationContext context,
        string caption,
        ThumbnailPreview? preview,
        out IReadOnlyList<(string Name, string Reason)> suppressed)
    {
        var renderable = SelectRenderable(document, context, out suppressed);

        return preview is null
            ? RenderVector(document, context, caption, renderable)
            : Compose(document, context, caption, preview, renderable, suppressed);
    }

    /// <summary>The colour each text object prints in, measured from the label's own preview.</summary>
    public static IReadOnlyDictionary<string, TextStyle> MeasureStyles(
        LabelDocument document,
        ThumbnailPreview? preview)
    {
        var styles = new Dictionary<string, TextStyle>(StringComparer.Ordinal);

        if (preview is null)
        {
            return styles;
        }

        foreach (var item in document.Objects)
        {
            if (item.Kind is not ("text" or "barcode"))
            {
                continue;
            }

            if (FontProbe.Measure(preview, item.Box, document.Size.Width, document.Size.Height) is { } style)
            {
                styles[item.Name] = style;
            }
        }

        return styles;
    }

    private static (int, int, byte[]) Compose(
        LabelDocument document,
        EvaluationContext context,
        string caption,
        ThumbnailPreview preview,
        List<LabelObject> renderable,
        IReadOnlyList<(string Name, string Reason)> suppressed)
    {
        var width = preview.Width;
        var pageHeight = preview.Height;
        var height = pageHeight + CaptionHeight;
        var rgb = new byte[width * height * 3];

        Array.Fill(rgb, (byte)255);

        if (preview.Rgb is { } source)
        {
            Array.Copy(source, rgb, Math.Min(source.Length, width * pageHeight * 3));
        }
        else
        {
            for (var i = 0; i < width * pageHeight; i++)
            {
                var value = preview.Gray[i];
                rgb[i * 3] = value;
                rgb[(i * 3) + 1] = value;
                rgb[(i * 3) + 2] = value;
            }
        }

        var scaleX = (double)width / document.Size.Width;
        var scaleY = (double)pageHeight / document.Size.Height;

        var plans = Plan(document, context, preview, renderable, scaleX, scaleY, width, pageHeight);

        foreach (var plan in plans)
        {
            // Design text with no replacement stays: erasing it would delete a caption the parser
            // could not read, which looks worse than leaving the design-time sample in place.
            if (string.IsNullOrEmpty(plan.Draw.Text) && plan.Ink is not null)
            {
                continue;
            }

            Clear(rgb, width, pageHeight, plan.Frame.Left, plan.Frame.Top, plan.Frame.Right, plan.Frame.Bottom, plan.Ink);
        }

        var fontFamily = document.FontFamily ?? "Arial";
        var drawings = plans.ConvertAll(static p => p.Draw);

        // The real face is drawn by GDI into a white layer and composited with a channel-wise
        // minimum, which keeps the antialiasing of the label's own rendering.
        var layer = GdiText.RenderLayer(width, height, fontFamily, drawings);
        if (layer is not null)
        {
            for (var i = 0; i < rgb.Length; i++)
            {
                if (layer[i] < rgb[i])
                {
                    rgb[i] = layer[i];
                }
            }
        }
        else
        {
            foreach (var drawing in drawings)
            {
                DrawString(
                    rgb,
                    width,
                    height,
                    drawing.BoxLeft,
                    drawing.CenterY - (BitmapFont.GlyphHeight / 2),
                    drawing.Text,
                    Math.Max(1, drawing.InkHeight / BitmapFont.GlyphHeight),
                    drawing.Red,
                    drawing.Green,
                    drawing.Blue,
                    drawing.Bold,
                    drawing.Italic,
                    drawing.Underlined);
            }
        }

        DrawString(rgb, width, height, 4, pageHeight + 6, caption, 1, 0, 0, 0);
        return (width, height, rgb);
    }

    /// <summary>
    /// Draws the label with every control's frame outlined, one colour per control type, so the
    /// parsed object list can be checked against the artwork. Written as its own file: the
    /// LABELVIEW-rendered preview must stay untouched.
    /// </summary>
    public static (int Width, int Height, byte[] Rgb, IReadOnlyDictionary<string, int> Counts) RenderControlsMap(
        LabelDocument document,
        ThumbnailPreview? preview)
    {
        var width = preview?.Width ?? Math.Max(200, (int)Math.Round(document.Size.WidthMillimeters * PixelsPerMillimeter));
        var pageHeight = preview?.Height ?? Math.Max(120, (int)Math.Round(document.Size.HeightMillimeters * PixelsPerMillimeter));
        const int legendHeight = 24;
        var height = pageHeight + legendHeight;
        var rgb = new byte[width * height * 3];

        Array.Fill(rgb, (byte)255);

        if (preview is not null)
        {
            if (preview.Rgb is { } source)
            {
                Array.Copy(source, rgb, Math.Min(source.Length, width * pageHeight * 3));
            }
            else
            {
                for (var i = 0; i < width * pageHeight; i++)
                {
                    var value = preview.Gray[i];
                    rgb[i * 3] = value;
                    rgb[(i * 3) + 1] = value;
                    rgb[(i * 3) + 2] = value;
                }
            }
        }

        var scaleX = (double)width / document.Size.Width;
        var scaleY = (double)pageHeight / document.Size.Height;
        var counts = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var item in document.Objects)
        {
            var color = KindColor(item.Kind);
            counts[item.Kind] = counts.GetValueOrDefault(item.Kind) + 1;

            Outline(
                rgb,
                width,
                pageHeight,
                (int)Math.Floor(item.Box.Left * scaleX),
                (int)Math.Floor(item.Box.Top * scaleY),
                (int)Math.Ceiling(item.Box.Right * scaleX),
                (int)Math.Ceiling(item.Box.Bottom * scaleY),
                color);
        }

        // Legend, so the colours do not need a lookup table by hand.
        var cursor = 6;
        foreach (var (kind, count) in counts.OrderBy(static c => c.Key, StringComparer.Ordinal))
        {
            Fill(rgb, width, height, cursor, pageHeight + 6, cursor + 10, pageHeight + 16, KindColor(kind));
            DrawString(rgb, width, height, cursor + 14, pageHeight + 7, $"{kind.ToUpperInvariant()} {count}", 1, 0, 0, 0);
            cursor += 16 + (BitmapFont.Measure($"{kind.ToUpperInvariant()} {count}", 1) / 1) + 16;
        }

        return (width, height, rgb, counts);
    }

    public static (byte Red, byte Green, byte Blue) KindColor(string kind) => kind switch
    {
        "text" => (30, 136, 229),
        "barcode" => (46, 125, 50),
        "image" => (239, 108, 0),
        "line" => (106, 27, 154),
        _ => (97, 97, 97),
    };

    private static void Outline(
        byte[] rgb,
        int width,
        int height,
        int left,
        int top,
        int right,
        int bottom,
        (byte Red, byte Green, byte Blue) color)
    {
        for (var thickness = 0; thickness < 2; thickness++)
        {
            for (var x = left + thickness; x <= right - thickness; x++)
            {
                SetPixel(rgb, width, height, x, top + thickness, color.Red, color.Green, color.Blue);
                SetPixel(rgb, width, height, x, bottom - thickness, color.Red, color.Green, color.Blue);
            }

            for (var y = top + thickness; y <= bottom - thickness; y++)
            {
                SetPixel(rgb, width, height, left + thickness, y, color.Red, color.Green, color.Blue);
                SetPixel(rgb, width, height, right - thickness, y, color.Red, color.Green, color.Blue);
            }
        }
    }

    private static void Fill(byte[] rgb, int width, int height, int left, int top, int right, int bottom, (byte Red, byte Green, byte Blue) color)
    {
        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                SetPixel(rgb, width, height, x, y, color.Red, color.Green, color.Blue);
            }
        }
    }

    /// <summary>
    /// Marks the controls whose value this variant changes, with the label's own frame as the box so
    /// the reader can see exactly which control a scenario touches.
    /// </summary>
    public static void MarkParticipatingControls(
        byte[] rgb,
        int width,
        int height,
        LabelDocument document,
        IReadOnlyList<LabelObject> objects,
        ThumbnailPreview? preview)
    {
        if (preview is null)
        {
            return;
        }

        var scaleX = (double)width / document.Size.Width;
        var scaleY = (double)preview.Height / document.Size.Height;

        foreach (var item in objects)
        {
            var left = (int)Math.Floor(item.Box.Left * scaleX) - 1;
            var top = (int)Math.Floor(item.Box.Top * scaleY) - 1;
            var right = (int)Math.Ceiling(item.Box.Right * scaleX) + 1;
            var bottom = (int)Math.Ceiling(item.Box.Bottom * scaleY) + 1;

            for (var thickness = 0; thickness < 2; thickness++)
            {
                for (var x = left + thickness; x <= right - thickness; x++)
                {
                    SetPixel(rgb, width, height, x, top + thickness, 220, 20, 20);
                    SetPixel(rgb, width, height, x, bottom - thickness, 220, 20, 20);
                }

                for (var y = top + thickness; y <= bottom - thickness; y++)
                {
                    SetPixel(rgb, width, height, left + thickness, y, 220, 20, 20);
                    SetPixel(rgb, width, height, right - thickness, y, 220, 20, 20);
                }
            }
        }
    }

    private static void SetPixel(byte[] rgb, int width, int height, int x, int y, byte red, byte green, byte blue)
    {
        if (x < 0 || y < 0 || x >= width || y >= height)
        {
            return;
        }

        var pixel = ((y * width) + x) * 3;
        rgb[pixel] = red;
        rgb[pixel + 1] = green;
        rgb[pixel + 2] = blue;
    }

    private readonly record struct InkBox(int Left, int Top, int Right, int Bottom);

    private readonly record struct DrawingPlan(GdiText.TextDraw Draw, InkBox? Ink, InkBox Frame);

    /// <summary>
    /// Works out what each control prints and where, using the design's own ink as the reference for
    /// size, style, colour and alignment.
    /// </summary>
    private static List<DrawingPlan> Plan(
        LabelDocument document,
        EvaluationContext context,
        ThumbnailPreview preview,
        List<LabelObject> renderable,
        double scaleX,
        double scaleY,
        int width,
        int pageHeight)
    {
        var plans = new List<DrawingPlan>();

        foreach (var item in renderable)
        {
            if (item.Kind is not ("text" or "barcode"))
            {
                continue;
            }

            var left = (int)Math.Floor(item.Box.Left * scaleX);
            var top = (int)Math.Floor(item.Box.Top * scaleY);
            var right = (int)Math.Ceiling(item.Box.Right * scaleX);
            var bottom = (int)Math.Ceiling(item.Box.Bottom * scaleY);

            if (right <= 0 || bottom <= 0 || left >= width || top >= pageHeight)
            {
                continue;
            }

            // Bar codes keep their design-time graphic: the symbology is not decoded, so redrawing
            // an invented one would look more authoritative than it is.
            if (item.Kind == "barcode")
            {
                continue;
            }

            var text = Collapse(context.ResolveObject(item));
            var style = FontProbe.Measure(preview, item.Box, document.Size.Width, document.Size.Height);
            var ink = style is { } probed
                ? new InkBox(probed.InkLeft, probed.InkTop, probed.InkRight, probed.InkBottom)
                : (InkBox?)null;
            var frame = new InkBox(left, top, right, bottom);

            if (text.Length == 0)
            {
                plans.Add(new DrawingPlan(s_emptyDraw, ink, frame));
                continue;
            }

            var target = ink ?? new InkBox(left + BorderInset, top + BorderInset, right - BorderInset, bottom - BorderInset);
            var colors = style is { } measured ? (measured.Red, measured.Green, measured.Blue) : ((byte)0, (byte)0, (byte)0);

            // Anchor on the design's own ink: text whose ink sits centred in its frame is centred,
            // text flush to one edge is aligned to that edge. This reproduces where LABELVIEW put
            // the text instead of trusting the stored alignment, which sits in a record we cannot
            // read yet and was leaving centred values hanging off the left side of the frame.
            var marginLeft = target.Left - (left + BorderInset);
            var marginRight = (right - BorderInset) - target.Right;
            string alignment;
            var anchorLeft = left + BorderInset;
            var anchorRight = right - BorderInset;

            if (Math.Abs(marginLeft - marginRight) <= 3)
            {
                alignment = "center";
            }
            else if (marginLeft < marginRight)
            {
                alignment = "left";
                anchorLeft = target.Left;
            }
            else
            {
                alignment = "right";
                anchorRight = target.Right;
            }

            if (item.RotationDegrees is 90 or 270)
            {
                alignment = item.HorizontalAlignment;
            }

            // "Fit to frame" only ever shrinks text, and only within the space the anchor leaves:
            // a right-anchored value grows to the left, so its room is the gap to the frame's left.
            var frameLeft = left + BorderInset;
            var frameRight = right - BorderInset;
            var availableWidth = alignment switch
            {
                "right" => anchorRight - frameLeft,
                "center" => 2 * Math.Min(((anchorLeft + anchorRight) / 2) - frameLeft, frameRight - ((anchorLeft + anchorRight) / 2)),
                _ => frameRight - anchorLeft,
            };

            plans.Add(new DrawingPlan(
                new GdiText.TextDraw(
                    text,
                    anchorLeft,
                    anchorRight,
                    (target.Top + target.Bottom) / 2,
                    Math.Max(1, style?.CapHeightPixels ?? (target.Bottom - target.Top)),
                    Math.Max(1, availableWidth),
                    Math.Max(2, bottom - top - (BorderInset * 2)),
                    alignment,
                    item.RotationDegrees,
                    style?.Bold ?? false,
                    style?.Italic ?? false,
                    style?.Underlined ?? false,
                    colors.Item1,
                    colors.Item2,
                    colors.Item3),
                ink,
                frame));
        }

        return plans;
    }

    /// <summary>True when the object's printed text depends on the variable a variant overrides.</summary>
    public static bool Participates(LabelObject item, IReadOnlyCollection<string> variables)
    {
        if (variables.Count == 0)
        {
            return false;
        }

        if (!string.IsNullOrWhiteSpace(item.Variable)
            && variables.Contains(item.Variable, StringComparer.OrdinalIgnoreCase))
        {
            return true;
        }

        return item.FormulaReferences.Any(r => variables.Contains(r, StringComparer.OrdinalIgnoreCase));
    }

    private static byte Luminance(byte[] rgb, int pixel)
        => (byte)((rgb[pixel * 3] * 299 + rgb[(pixel * 3) + 1] * 587 + rgb[(pixel * 3) + 2] * 114) / 1000);

    /// <summary>
    /// Clears the design-time value from the base layer. The ink box is grown a few pixels so an
    /// underline or a descender goes with it, while the object frame just outside stays intact.
    /// </summary>
    private static void Clear(byte[] rgb, int width, int height, int left, int top, int right, int bottom, InkBox? ink)
    {
        if (ink is not { } box)
        {
            return;
        }

        var minX = Math.Max(box.Left - 6, left + 1);
        var minY = Math.Max(box.Top - 3, top + 1);
        var maxX = Math.Min(box.Right + 6, right - 1);
        var maxY = Math.Min(box.Bottom + 8, bottom - 1);

        Fill(rgb, width, height, minX, minY, maxX, maxY, 255, 255, 255);
    }

    /// <summary>Fallback for a label whose embedded preview cannot be decoded.</summary>
    private static (int, int, byte[]) RenderVector(
        LabelDocument document,
        EvaluationContext context,
        string caption,
        List<LabelObject> renderable)
    {
        var width = Math.Max(200, (int)Math.Round(document.Size.WidthMillimeters * PixelsPerMillimeter));
        var pageHeight = Math.Max(120, (int)Math.Round(document.Size.HeightMillimeters * PixelsPerMillimeter));
        var height = pageHeight + CaptionHeight;
        var rgb = new byte[width * height * 3];

        Array.Fill(rgb, (byte)255);

        foreach (var item in renderable)
        {
            var left = (int)Math.Round(item.Box.LeftMillimeters * PixelsPerMillimeter);
            var top = (int)Math.Round(item.Box.TopMillimeters * PixelsPerMillimeter);
            var right = (int)Math.Round(item.Box.RightMillimeters * PixelsPerMillimeter);
            var bottom = (int)Math.Round(item.Box.BottomMillimeters * PixelsPerMillimeter);

            if (right <= 0 || bottom <= 0 || left >= width || top >= pageHeight)
            {
                continue;
            }

            var text = Collapse(context.ResolveObject(item));

            switch (item.Kind)
            {
                case "line":
                    Fill(rgb, width, height, left, top, right, Math.Max(1, bottom - top), 0, 0, 0);
                    break;

                case "barcode":
                case "image":
                    break;

                default:
                    if (text.Length > 0)
                    {
                        var scale = Math.Max(1, (bottom - top) / (BitmapFont.GlyphHeight + 2));
                        DrawString(rgb, width, height, left, top, text, scale, 0, 0, 0);
                    }

                    break;
            }
        }

        DrawString(rgb, width, height, 4, pageHeight + 6, caption, 1, 0, 0, 0);
        return (width, height, rgb);
    }

    /// <summary>
    /// A label often carries alternate layouts of the same field (NormalLabelHeader beside
    /// OldCoilHeader, NarrowPartID beside Part ID), and legacy objects can share a box. They would
    /// overprint here, so all but the one that actually has text at print time are suppressed and
    /// reported.
    /// </summary>
    private static List<LabelObject> SelectRenderable(
        LabelDocument document,
        EvaluationContext context,
        out IReadOnlyList<(string Name, string Reason)> suppressed)
    {
        var hidden = new Dictionary<string, string>(StringComparer.Ordinal);
        var texts = document.Objects
            .Where(static o => o.Kind is "text" or "barcode")
            .ToList();

        // A narrow twin only steps aside when its wide counterpart actually prints: on some labels
        // the wide box is the alternate that stays empty, and the narrow one carries the value.
        foreach (var item in texts.Where(static o => o.Name.StartsWith("Narrow", StringComparison.OrdinalIgnoreCase)))
        {
            var wide = texts.FirstOrDefault(o => !o.Name.StartsWith("Narrow", StringComparison.OrdinalIgnoreCase)
                                                 && string.Equals(Normalize(o.Name), Normalize(item.Name), StringComparison.OrdinalIgnoreCase));
            if (wide is not null && Collapse(context.ResolveObject(wide)).Length > 0)
            {
                hidden[item.Name] = $"narrow layout of '{wide.Name}', which prints";
            }
        }

        // Overlapping objects are alternate content: keep the one that resolves to the most text.
        var kept = new List<(LabelObject Item, int Length)>();
        foreach (var item in texts)
        {
            if (hidden.ContainsKey(item.Name))
            {
                continue;
            }

            var length = Collapse(context.ResolveObject(item)).Length;
            var clash = kept.FirstOrDefault(k => Overlaps(k.Item, item));

            if (clash.Item is null)
            {
                kept.Add((item, length));
                continue;
            }

            if (length > clash.Length)
            {
                kept.Remove(clash);
                kept.Add((item, length));
                hidden[clash.Item.Name] = $"overlaps '{item.Name}', which has the text at print time";
            }
            else
            {
                hidden[item.Name] = clash.Length > 0
                    ? $"overlaps '{clash.Item.Name}', which has the text at print time"
                    : $"overlaps '{clash.Item.Name}'";
            }
        }

        suppressed = hidden.Select(static h => (h.Key, h.Value)).ToList();
        return document.Objects.Where(o => !hidden.ContainsKey(o.Name)).ToList();
    }

    private static bool Overlaps(LabelObject left, LabelObject right)
    {
        var overlapWidth = Math.Min(left.Box.Right, right.Box.Right) - Math.Max(left.Box.Left, right.Box.Left);
        var overlapHeight = Math.Min(left.Box.Bottom, right.Box.Bottom) - Math.Max(left.Box.Top, right.Box.Top);

        if (overlapWidth <= 0 || overlapHeight <= 0)
        {
            return false;
        }

        var overlap = overlapWidth * overlapHeight;
        var smallest = Math.Min(left.Box.Width * left.Box.Height, right.Box.Width * right.Box.Height);
        return smallest > 0 && overlap / smallest >= 0.6;
    }

    private static string Normalize(string name)
    {
        var trimmed = name.StartsWith("Narrow", StringComparison.OrdinalIgnoreCase) ? name[6..] : name;
        var builder = new System.Text.StringBuilder(trimmed.Length);
        foreach (var character in trimmed)
        {
            if (char.IsLetterOrDigit(character))
            {
                builder.Append(char.ToUpperInvariant(character));
            }
        }

        return builder.ToString();
    }

    private static string Collapse(string text)
        => string.Join(' ', text.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries));

    private static void DrawString(
        byte[] rgb,
        int width,
        int height,
        int x,
        int y,
        string text,
        int scale,
        byte red,
        byte green,
        byte blue,
        bool bold = false,
        bool italic = false,
        bool underlined = false)
    {
        var cursor = x;
        var textWidth = BitmapFont.Measure(text, scale);

        foreach (var character in text)
        {
            if (!BitmapFont.TryGet(character, out var rows))
            {
                cursor += (BitmapFont.GlyphWidth + 1) * scale;
                continue;
            }

            for (var row = 0; row < rows.Length; row++)
            {
                for (var column = 0; column < BitmapFont.GlyphWidth; column++)
                {
                    if (rows[row][column] != '#')
                    {
                        continue;
                    }

                    // Italic is approximated by shearing each glyph left as it rises.
                    var shear = italic ? (rows.Length - row) / 2 : 0;
                    var startX = cursor + ((column + shear) * scale);

                    Fill(
                        rgb,
                        width,
                        height,
                        startX,
                        y + (row * scale),
                        startX + scale + (bold ? Math.Max(1, scale / 2) : 0),
                        y + ((row + 1) * scale),
                        red,
                        green,
                        blue);
                }
            }

            cursor += (BitmapFont.GlyphWidth + 1) * scale;
        }

        if (underlined)
        {
            var underlineY = y + (BitmapFont.GlyphHeight * scale) + Math.Max(1, scale / 2);
            Fill(
                rgb,
                width,
                height,
                x,
                underlineY,
                x + textWidth + (italic ? scale : 0),
                underlineY + Math.Max(1, scale / 2),
                red,
                green,
                blue);
        }
    }

    private static void Fill(
        byte[] rgb,
        int width,
        int height,
        int left,
        int top,
        int right,
        int bottom,
        byte red,
        byte green,
        byte blue)
    {
        for (var y = Math.Max(0, top); y < Math.Min(height, bottom); y++)
        {
            for (var x = Math.Max(0, left); x < Math.Min(width, right); x++)
            {
                var pixel = ((y * width) + x) * 3;
                rgb[pixel] = red;
                rgb[pixel + 1] = green;
                rgb[pixel + 2] = blue;
            }
        }
    }
}
