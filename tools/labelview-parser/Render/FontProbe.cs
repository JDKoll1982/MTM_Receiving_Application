using LabelViewParser.LabelView;
using LabelViewParser.Preview;

namespace LabelViewParser.Render;

/// <summary>Text style measured from the label's own rendered preview.</summary>
internal readonly record struct TextStyle(
    int CapHeightPixels,
    bool Bold,
    bool Italic,
    bool Underlined,
    byte Red,
    byte Green,
    byte Blue,
    double InsetLeft,
    double InsetTop,
    double InsetRight,
    double InsetBottom,
    string Alignment,
    bool VerticallyCentered,
    int StrokeWidth,
    int InkLeft,
    int InkTop,
    int InkRight,
    int InkBottom)
{
    public bool IsBlack => Red < 40 && Green < 40 && Blue < 40;

    public string ToHex() => $"#{Red:X2}{Green:X2}{Blue:X2}";
}

/// <summary>
/// LABELVIEW keeps the font face in a shared prototype and stores the per-object style in a nested
/// record this parser does not decode yet. The preview image carries the answer instead: the height,
/// weight, slant and underline of the text the designer actually rendered.
/// </summary>
internal static class FontProbe
{
    /// <summary>Rows this close to the frame width are rules or frames, not glyphs.</summary>
    private const double StructureRowRatio = 0.85;

    /// <summary>A stroke is bold when its thickness is this fraction of the cap height or more.</summary>
    private const double BoldStrokeRatio = 0.125;

    /// <summary>Antialiasing widens a thin stroke by about a pixel at every size.</summary>
    private const double BoldAntialiasPixels = 1.2;

    /// <summary>A glyph leans when its left edge moves right this many pixels per pixel of height.</summary>
    private const byte InkGray = 160;

    private const byte CoreGray = 96;

    public static TextStyle? Measure(
        ThumbnailPreview preview,
        LabelBox box,
        int documentWidth,
        int documentHeight)
    {
        var scaleX = (double)preview.Width / documentWidth;
        var scaleY = (double)preview.Height / documentHeight;

        var left = (int)Math.Floor(box.Left * scaleX) + 3;
        var top = (int)Math.Floor(box.Top * scaleY) + 3;
        var right = (int)Math.Ceiling(box.Right * scaleX) - 3;
        var bottom = (int)Math.Ceiling(box.Bottom * scaleY) - 3;

        var ink = new InkScan(preview.Gray, preview.Rgb, preview.Width, left, top, right, bottom);
        if (!ink.HasInk)
        {
            return null;
        }

        var capHeight = Math.Max(1, ink.Baseline - ink.MinY + 1);
        var stroke = ink.MedianStrokeWidth();

        return new TextStyle(
            capHeight,
            stroke >= (capHeight * BoldStrokeRatio) + BoldAntialiasPixels,
            false,
            ink.Underlined,
            ink.InkRed,
            ink.InkGreen,
            ink.InkBlue,
            Units(ink.MinX - left, scaleX) / 100.0,
            Units(ink.MinY - top, scaleY) / 100.0,
            Units(right - ink.MaxX, scaleX) / 100.0,
            Units(bottom - ink.MaxY, scaleY) / 100.0,
            InferAlignment(ink, left, right),
            InferVerticalCentering(ink, top, bottom),
            stroke,
            ink.MinX,
            ink.MinY,
            ink.MaxX + 1,
            ink.MaxY + 1);
    }

    /// <summary>
    /// LABELVIEW stores alignment in a nested record, so the design's own ink position is the
    /// evidence: text that sits centred in its frame is centred, text flush to the right edge is
    /// right aligned.
    /// </summary>
    private static string InferAlignment(InkScan ink, int left, int right)
    {
        var width = Math.Max(1, right - left);
        var inkCenter = (ink.MinX + ink.MaxX) / 2.0;
        var boxCenter = left + (width / 2.0);
        var offset = (inkCenter - boxCenter) / width;

        if (Math.Abs(offset) < 0.02)
        {
            return "center";
        }

        return offset > 0 ? "right" : "left";
    }

    private static bool InferVerticalCentering(InkScan ink, int top, int bottom)
    {
        var height = Math.Max(1, bottom - top);
        var inkCenter = (ink.MinY + ink.MaxY) / 2.0;
        var boxCenter = top + (height / 2.0);

        return Math.Abs((inkCenter - boxCenter) / height) < 0.12;
    }

    private static double Units(int pixels, double pixelsPerUnit) => pixels / pixelsPerUnit;

    private sealed class InkScan
    {
        private readonly byte[] _gray;
        private readonly byte[]? _rgb;
        private readonly int _width;
        private readonly int _left;
        private readonly int _top;
        private readonly int _right;
        private readonly int _bottom;
        private readonly int[] _rowDark;
        private readonly bool[] _isTextRow;

        public InkScan(byte[] gray, byte[]? rgb, int imageWidth, int left, int top, int right, int bottom)
        {
            _gray = gray;
            _rgb = rgb;
            _width = imageWidth;
            _left = Math.Max(0, left);
            _top = Math.Max(0, top);
            _right = Math.Min(imageWidth - 1, right);
            _bottom = Math.Min((gray.Length / Math.Max(1, imageWidth)) - 1, bottom);

            MinX = int.MaxValue;
            MinY = int.MaxValue;
            MaxX = int.MinValue;
            MaxY = int.MinValue;
            Baseline = int.MinValue;

            if (_right < _left || _bottom < _top)
            {
                _rowDark = [];
                _isTextRow = [];
                return;
            }

            var rows = _bottom - _top + 1;
            _rowDark = new int[rows];
            _isTextRow = new bool[rows];

            // A frame or rule inside the object is structure, not text: a row that is dark almost
            // edge to edge is a line, and it would otherwise become the tallest part of the ink.
            var structureLimit = Math.Max(3, (int)((_right - _left + 1) * StructureRowRatio));

            for (var row = 0; row < rows; row++)
            {
                var y = _top + row;
                var dark = 0;
                for (var x = _left; x <= _right; x++)
                {
                    if (IsDark(x, y))
                    {
                        dark++;
                    }
                }

                _rowDark[row] = dark;
                _isTextRow[row] = dark > 0 && dark < structureLimit;
            }

            Scan();

            if (!HasInk)
            {
                return;
            }

            TrimFaintEdges();
            var underline = TrimLineRows();
            Baseline = MeasureBaseline();
            if (Baseline < MinY)
            {
                Baseline = MaxY;
            }

            Underlined = underline >= 0;
            if (Underlined)
            {
                // The ink box has to grow back over the underline so the renderer erases it.
                MaxY = Math.Max(MaxY, underline);
            }

            MeasureInkColor();
        }

        /// <summary>
        /// Drops faint rows at the top and bottom of the box. A descender from the object above, or
        /// the tip of a rule below, would otherwise count as this object's text and inflate its size.
        /// </summary>
        private void TrimFaintEdges()
        {
            var peak = 0;
            for (var row = 0; row < _rowDark.Length; row++)
            {
                if (_isTextRow[row])
                {
                    peak = Math.Max(peak, _rowDark[row]);
                }
            }

            if (peak < 6)
            {
                return;
            }

            var faint = Math.Max(2, (int)(peak * 0.12));
            var first = -1;
            var last = -1;

            for (var row = 0; row < _rowDark.Length; row++)
            {
                if (!_isTextRow[row] || _rowDark[row] < faint)
                {
                    continue;
                }

                if (first < 0)
                {
                    first = row;
                }

                last = row;
            }

            if (first < 0)
            {
                return;
            }

            for (var row = 0; row < first; row++)
            {
                _isTextRow[row] = false;
            }

            for (var row = last + 1; row < _rowDark.Length; row++)
            {
                _isTextRow[row] = false;
            }

            Rescan();
        }

        private void Rescan()
        {
            MinX = int.MaxValue;
            MinY = int.MaxValue;
            MaxX = int.MinValue;
            MaxY = int.MinValue;
            Scan();
        }

        /// <summary>Bounds over the rows that hold glyphs.</summary>
        private void Scan()
        {
            for (var row = 0; row < _rowDark.Length; row++)
            {
                if (!_isTextRow[row])
                {
                    continue;
                }

                var y = _top + row;
                for (var x = _left; x <= _right; x++)
                {
                    if (!IsDark(x, y))
                    {
                        continue;
                    }

                    MinX = Math.Min(MinX, x);
                    MaxX = Math.Max(MaxX, x);
                    MinY = Math.Min(MinY, y);
                    MaxY = Math.Max(MaxY, y);
                }
            }

            if (!HasInk)
            {
                return;
            }

            TrimDarkColumns();
        }

        /// <summary>
        /// Removes line rows from the glyph rows: an underline under the text, or a rule the object
        /// frame clips. Both would otherwise be counted as the object's tallest ink. A line is one
        /// long unbroken run across the text, while a row of glyphs shows several short runs.
        /// </summary>
        /// <returns>The y of an underline under the text, or -1 when there is none.</returns>
        private int TrimLineRows()
        {
            var inkWidth = MaxX - MinX + 1;
            var frameWidth = _right - _left + 1;
            if (inkWidth < 6)
            {
                return -1;
            }

            var underline = -1;
            var trimmed = false;
            var midpoint = (MinY + MaxY) / 2;

            for (var row = 0; row < _rowDark.Length; row++)
            {
                if (!_isTextRow[row])
                {
                    continue;
                }

                var y = _top + row;

                // A line sits below the text with a gap above it; the arc of a round glyph is
                // inside the text and touches the shape above it.
                if (y <= midpoint || _rowDark[row - 1 > 0 ? row - 1 : 0] >= Math.Max(2, _rowDark[row] * 0.15))
                {
                    continue;
                }

                var longest = 0;
                var runs = 0;
                var run = 0;

                for (var x = MinX; x <= MaxX + 1; x++)
                {
                    if (x <= MaxX && IsDark(x, y))
                    {
                        run++;
                        continue;
                    }

                    if (run == 0)
                    {
                        continue;
                    }

                    runs++;
                    longest = Math.Max(longest, run);
                    run = 0;
                }

                if (runs > 2 || longest < inkWidth * 0.6)
                {
                    continue;
                }

                _isTextRow[row] = false;
                trimmed = true;

                // A rule spans the whole frame; an underline only spans the text it belongs to.
                if (longest < frameWidth * 0.8)
                {
                    underline = y;
                }
            }

            if (trimmed)
            {
                Rescan();
            }

            return underline;
        }

        /// <summary>
        /// The baseline is the row most letters stand on, so the cap height excludes descenders,
        /// which a plain bounding box would count and render the text far too large.
        /// </summary>
        private int MeasureBaseline()
        {
            var histogram = new Dictionary<int, int>();
            for (var x = MinX; x <= MaxX; x++)
            {
                var columnBottom = -1;
                for (var y = MinY; y <= MaxY; y++)
                {
                    if (IsTextPixel(x, y))
                    {
                        columnBottom = y;
                    }
                }

                if (columnBottom >= 0)
                {
                    histogram[columnBottom] = histogram.GetValueOrDefault(columnBottom) + 1;
                }
            }

            return histogram.Count == 0
                ? MaxY
                : histogram.OrderByDescending(static h => h.Value).First().Key;
        }

        private void TrimDarkColumns()
        {
            var limit = Math.Max(2, (int)((MaxY - MinY + 1) * 0.55));

            while (MinX <= MaxX && DarkInColumn(MinX) >= limit)
            {
                MinX++;
            }

            while (MaxX >= MinX && DarkInColumn(MaxX) >= limit)
            {
                MaxX--;
            }
        }

        private int DarkInColumn(int x)
        {
            var count = 0;
            for (var y = MinY; y <= MaxY; y++)
            {
                if (IsTextPixel(x, y))
                {
                    count++;
                }
            }

            return count;
        }

        private void MeasureInkColor()
        {
            var counts = new Dictionary<int, int>();

            for (var y = MinY; y <= MaxY; y++)
            {
                if (!IsTextRow(y))
                {
                    continue;
                }

                for (var x = MinX; x <= MaxX; x++)
                {
                    if (!IsDark(x, y))
                    {
                        continue;
                    }

                    var key = (_rgb is null ? 0 : Red(x, y) << 16)
                              | (_rgb is null ? 0 : Green(x, y) << 8)
                              | (_rgb is null ? 0 : Blue(x, y));
                    counts[key] = counts.GetValueOrDefault(key) + 1;
                }
            }

            if (counts.Count == 0)
            {
                return;
            }

            var dominant = counts.OrderByDescending(static c => c.Value).First().Key;
            InkRed = (byte)((dominant >> 16) & 0xFF);
            InkGreen = (byte)((dominant >> 8) & 0xFF);
            InkBlue = (byte)(dominant & 0xFF);
        }

        /// <summary>
        /// The median horizontal thickness of the stems, measured on the dark core of the ink so
        /// antialiasing does not inflate thin strokes at small sizes. A bold face is heavier than a
        /// regular one at the same height, and this ratio does not depend on how full the row is.
        /// </summary>
        public int MedianStrokeWidth()
        {
            var runs = new List<int>();
            var to = Baseline > MinY ? Baseline : MaxY;

            for (var y = MinY; y <= to; y++)
            {
                if (!IsTextRow(y))
                {
                    continue;
                }

                var run = 0;
                for (var x = MinX; x <= MaxX + 1; x++)
                {
                    if (x <= MaxX && IsCoreDark(x, y))
                    {
                        run++;
                        continue;
                    }

                    if (run > 0)
                    {
                        runs.Add(run);
                        run = 0;
                    }
                }
            }

            if (runs.Count == 0)
            {
                return 1;
            }

            runs.Sort();
            return runs[runs.Count / 2];
        }

        private bool IsTextRow(int y)
        {
            var row = y - _top;
            return row >= 0 && row < _isTextRow.Length && _isTextRow[row];
        }

        private bool IsTextPixel(int x, int y) => IsTextRow(y) && IsDark(x, y);

        private byte Red(int x, int y) => _rgb![((y * _width) + x) * 3];

        private byte Green(int x, int y) => _rgb![(((y * _width) + x) * 3) + 1];

        private byte Blue(int x, int y) => _rgb![(((y * _width) + x) * 3) + 2];

        public int MinX { get; private set; }

        public int MinY { get; private set; }

        public int MaxX { get; private set; }

        public int MaxY { get; private set; }

        /// <summary>The row the glyphs stand on; descenders and an underline lie below it.</summary>
        public int Baseline { get; private set; }

        public bool Underlined { get; private set; }

        public bool HasInk => MinX <= MaxX;

        public byte InkRed { get; private set; }

        public byte InkGreen { get; private set; }

        public byte InkBlue { get; private set; }

        public bool IsDark(int x, int y)
            => x >= _left && x <= _right && y >= _top && y <= _bottom
               && _gray[(y * _width) + x] < InkGray;

        /// <summary>The solid middle of a stroke, free of the antialiased edge.</summary>
        private bool IsCoreDark(int x, int y)
            => x >= _left && x <= _right && y >= _top && y <= _bottom
               && _gray[(y * _width) + x] < CoreGray;
    }
}
