using System.Buffers.Binary;

namespace LabelViewParser.Preview;

/// <summary>
/// LABELVIEW stores a rendered thumbnail of the label in the <c>SummaryInformation</c> stream as
/// a Windows metafile whose only record is a bitmap blit. Extracting it gives an independent
/// picture of the finished label, which is what the geometry validation is checked against.
/// </summary>
public sealed class ThumbnailPreview
{
    private const int VtCf = 0x0047;
    private const int ThumbnailPropertyId = 0x11;

    private const ushort MetaDibBitBlt = 0x0B41;
    private const ushort MetaStretchDib = 0x0F43;
    private const ushort MetaSetDibToDev = 0x0D33;
    private const ushort MetaEof = 0x0000;

    private ThumbnailPreview(int width, int height, byte[] gray, byte[]? rgb)
    {
        Width = width;
        Height = height;
        Gray = gray;
        Rgb = rgb;
    }

    public int Width { get; }

    public int Height { get; }

    /// <summary>One byte per pixel, 0 = black, 255 = white, row major, top row first.</summary>
    public byte[] Gray { get; }

    /// <summary>
    /// Three bytes per pixel (RGB) when the label is not greyscale. LABELVIEW renders into a colour
    /// palette, so a label with coloured text carries its colours here; null means greyscale.
    /// </summary>
    public byte[]? Rgb { get; }

    public bool IsDark(int x, int y)
        => x >= 0 && y >= 0 && x < Width && y < Height && Gray[(y * Width) + x] < 160;

    public static ThumbnailPreview? TryExtract(byte[] summaryInformation)
    {
        var metafile = TryReadMetafileProperty(summaryInformation)
                       ?? FindMetafileBySignature(summaryInformation);

        return metafile is null ? null : TryDecodeMetafile(metafile);
    }

    /// <summary>Fraction of dark pixels inside a rectangle; used to confirm geometry lands on ink.</summary>
    public double InkCoverage(int left, int top, int right, int bottom, int threshold = 160)
    {
        left = Math.Max(0, left);
        top = Math.Max(0, top);
        right = Math.Min(Width - 1, right);
        bottom = Math.Min(Height - 1, bottom);

        if (right < left || bottom < top)
        {
            return 0;
        }

        var dark = 0;
        var total = 0;

        for (var y = top; y <= bottom; y++)
        {
            for (var x = left; x <= right; x++)
            {
                total++;
                if (Gray[(y * Width) + x] < threshold)
                {
                    dark++;
                }
            }
        }

        return total == 0 ? 0 : (double)dark / total;
    }

    private static byte[]? TryReadMetafileProperty(byte[] data)
    {
        if (data.Length < 48 || BinaryPrimitives.ReadUInt16LittleEndian(data) != 0xFFFE)
        {
            return null;
        }

        var setCount = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(24));
        if (setCount == 0 || data.Length < 48)
        {
            return null;
        }

        var sectionOffset = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(44));
        if (sectionOffset + 8 > data.Length)
        {
            return null;
        }

        var propertyCount = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan((int)sectionOffset + 4));
        for (var i = 0; i < propertyCount; i++)
        {
            var entry = (int)sectionOffset + 8 + (i * 8);
            if (entry + 8 > data.Length)
            {
                return null;
            }

            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(entry)) != ThumbnailPropertyId)
            {
                continue;
            }

            var valueOffset = (int)sectionOffset
                              + (int)BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(entry + 4));
            if (valueOffset + 8 > data.Length)
            {
                return null;
            }

            if (BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(valueOffset)) != VtCf)
            {
                return null;
            }

            var byteCount = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(valueOffset + 4));
            var start = valueOffset + 12;
            if (byteCount <= 0 || start >= data.Length)
            {
                return null;
            }

            var available = Math.Min(byteCount, data.Length - start);
            var slice = data.AsSpan(start, available).ToArray();
            var wmfStart = FindWmfStart(slice);
            return wmfStart >= 0 ? slice[wmfStart..] : slice;
        }

        return null;
    }

    private static byte[]? FindMetafileBySignature(byte[] data)
    {
        var start = FindWmfStart(data);
        return start >= 0 ? data[start..] : null;
    }

    private static int FindWmfStart(ReadOnlySpan<byte> data)
    {
        for (var i = 0; i + 6 < data.Length; i++)
        {
            // METAHEADER: type == 1 (memory metafile) and header size == 9 words.
            if (data[i] == 0x01
                && data[i + 1] == 0x00
                && data[i + 2] == 0x09
                && data[i + 3] == 0x00)
            {
                return i;
            }
        }

        return -1;
    }

    private static ThumbnailPreview? TryDecodeMetafile(byte[] metafile)
    {
        if (metafile.Length < 18)
        {
            return null;
        }

        var cursor = 18;
        while (cursor + 6 <= metafile.Length)
        {
            var sizeWords = BinaryPrimitives.ReadUInt32LittleEndian(metafile.AsSpan(cursor));
            var function = BinaryPrimitives.ReadUInt16LittleEndian(metafile.AsSpan(cursor + 4));

            if (sizeWords == 0)
            {
                break;
            }

            var recordBytes = (int)sizeWords * 2;
            if (recordBytes < 6 || cursor + recordBytes > metafile.Length)
            {
                break;
            }

            var dibOffset = function switch
            {
                MetaStretchDib => 22,
                MetaDibBitBlt => 24,
                MetaSetDibToDev => 14,
                _ => -1,
            };

            if (dibOffset > 0 && RecordHasDib(metafile, cursor + 6 + dibOffset))
            {
                var decoded = TryDecodeDib(metafile, cursor + 6 + dibOffset);
                if (decoded is not null)
                {
                    return decoded;
                }
            }

            if (function == MetaEof)
            {
                break;
            }

            cursor += recordBytes;
        }

        return null;
    }

    private static bool RecordHasDib(byte[] data, int offset)
        => offset + 40 <= data.Length
           && BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset)) is >= 12 and <= 124;

    private static ThumbnailPreview? TryDecodeDib(byte[] data, int offset)
    {
        var headerSize = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset));
        var width = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset + 4));
        var height = BinaryPrimitives.ReadInt32LittleEndian(data.AsSpan(offset + 8));
        var bitCount = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(offset + 14));
        var compression = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 16));
        var colorsUsed = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(offset + 32));

        if (width <= 0 || height == 0 || compression != 0)
        {
            return null;
        }

        var paletteCount = bitCount <= 8 ? (int)(colorsUsed == 0 ? 1u << bitCount : colorsUsed) : 0;
        var paletteOffset = offset + (int)headerSize;
        var bitsOffset = paletteOffset + (paletteCount * 4);
        var stride = ((width * bitCount) + 31) / 32 * 4;
        var topDown = height < 0;
        var rows = Math.Abs(height);

        if (bitsOffset + (stride * rows) > data.Length)
        {
            return null;
        }

        var palette = new byte[paletteCount * 3];
        for (var i = 0; i < paletteCount; i++)
        {
            palette[(i * 3) + 2] = data[paletteOffset + (i * 4)];
            palette[(i * 3) + 1] = data[paletteOffset + (i * 4) + 1];
            palette[(i * 3)] = data[paletteOffset + (i * 4) + 2];
        }

        var colored = bitCount >= 24 || HasColor(palette, paletteCount);
        var gray = new byte[width * rows];
        var rgb = colored ? new byte[width * rows * 3] : null;
        for (var row = 0; row < rows; row++)
        {
            var sourceRow = topDown ? row : rows - 1 - row;
            var rowOffset = bitsOffset + (sourceRow * stride);
            var target = row * width;

            for (var x = 0; x < width; x++)
            {
                byte r, g, b;
                switch (bitCount)
                {
                    case 1:
                        var bit = (data[rowOffset + (x / 8)] >> (7 - (x % 8))) & 1;
                        b = palette[bit * 3];
                        g = palette[(bit * 3) + 1];
                        r = palette[(bit * 3) + 2];
                        break;
                    case 4:
                        var nibble = (x % 2) == 0
                            ? data[rowOffset + (x / 2)] >> 4
                            : data[rowOffset + (x / 2)] & 0x0F;
                        b = palette[nibble * 3];
                        g = palette[(nibble * 3) + 1];
                        r = palette[(nibble * 3) + 2];
                        break;
                    case 8:
                        var index = data[rowOffset + x];
                        b = palette[index * 3];
                        g = palette[(index * 3) + 1];
                        r = palette[(index * 3) + 2];
                        break;
                    case 24:
                        b = data[rowOffset + (x * 3)];
                        g = data[rowOffset + (x * 3) + 1];
                        r = data[rowOffset + (x * 3) + 2];
                        break;
                    case 32:
                        b = data[rowOffset + (x * 4)];
                        g = data[rowOffset + (x * 4) + 1];
                        r = data[rowOffset + (x * 4) + 2];
                        break;
                    default:
                        return null;
                }

                gray[target + x] = (byte)((r * 299 + g * 587 + b * 114) / 1000);

                if (rgb is not null)
                {
                    var pixel = (target + x) * 3;
                    rgb[pixel] = r;
                    rgb[pixel + 1] = g;
                    rgb[pixel + 2] = b;
                }
            }
        }

        return new ThumbnailPreview(width, rows, gray, rgb);
    }

    private static bool HasColor(byte[] palette, int count)
    {
        for (var i = 0; i < count; i++)
        {
            if (palette[i * 3] != palette[(i * 3) + 1] || palette[(i * 3) + 1] != palette[(i * 3) + 2])
            {
                return true;
            }
        }

        return false;
    }
}
