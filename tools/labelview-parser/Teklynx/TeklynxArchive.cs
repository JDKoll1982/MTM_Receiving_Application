using System.Buffers.Binary;
using System.Text;

namespace LabelViewParser.Teklynx;

/// <summary>
/// Readers for the serialization primitives TEKLYNX uses inside the compound-file streams.
/// </summary>
/// <remarks>
/// Strings are written as a three-byte <c>FF FE FF</c> marker followed by a length and UTF-16
/// code units. Lengths up to 0xFD are one byte; 0xFE and 0xFF introduce a 16-bit length in the
/// files LABELVIEW 2022 writes. Dynamic objects are introduced by <c>FF FF 01 00</c>, a 16-bit
/// class-name length, and an ASCII class name.
/// </remarks>
public static class TeklynxArchive
{
    public static ReadOnlySpan<byte> StringMarker => [0xFF, 0xFE, 0xFF];

    public static ReadOnlySpan<byte> ClassTagMarker => [0xFF, 0xFF, 0x01, 0x00];

    public static int IndexOf(ReadOnlySpan<byte> haystack, ReadOnlySpan<byte> needle, int start = 0)
        => haystack[start..].IndexOf(needle) is var i and >= 0 ? i + start : -1;

    /// <summary>Reads the string that starts at <paramref name="offset"/>, if one does.</summary>
    public static bool TryReadString(
        ReadOnlySpan<byte> data,
        int offset,
        out string value,
        out int nextOffset)
    {
        value = string.Empty;
        nextOffset = offset;

        if (offset + 4 > data.Length || !data[offset..].StartsWith(StringMarker))
        {
            return false;
        }

        var cursor = offset + 3;
        int length = data[cursor++];
        switch (length)
        {
            case 0xFE:
            case 0xFF:
                if (cursor + 2 > data.Length)
                {
                    return false;
                }

                length = BinaryPrimitives.ReadUInt16LittleEndian(data[cursor..]);
                cursor += 2;
                break;
        }

        var byteCount = length * 2;
        if (cursor + byteCount > data.Length)
        {
            return false;
        }

        value = Encoding.Unicode.GetString(data.Slice(cursor, byteCount));
        nextOffset = cursor + byteCount;
        return true;
    }

    /// <summary>Reads a class tag (<c>FF FF 01 00</c> + length + ASCII class name).</summary>
    public static bool TryReadClassTag(
        ReadOnlySpan<byte> data,
        int offset,
        out string className,
        out int nextOffset)
    {
        className = string.Empty;
        nextOffset = offset;

        if (offset + 8 > data.Length || !data[offset..].StartsWith(ClassTagMarker))
        {
            return false;
        }

        var length = BinaryPrimitives.ReadUInt16LittleEndian(data[(offset + 4)..]);
        if (length is < 1 or > 64 || offset + 6 + length > data.Length)
        {
            return false;
        }

        className = Encoding.ASCII.GetString(data.Slice(offset + 6, length));
        nextOffset = offset + 6 + length;
        return true;
    }

    /// <summary>Returns every non-empty string between two offsets, in file order.</summary>
    public static List<(int Offset, string Value)> ReadStrings(ReadOnlySpan<byte> data, int start, int end)
    {
        var results = new List<(int, string)>();
        var cursor = Math.Max(0, start);
        var limit = Math.Min(end, data.Length);

        while (cursor < limit)
        {
            var marker = IndexOf(data[..limit], StringMarker, cursor);
            if (marker < 0)
            {
                break;
            }

            if (TryReadString(data, marker, out var value, out var next))
            {
                results.Add((marker, value));
                cursor = next;
            }
            else
            {
                cursor = marker + 3;
            }
        }

        return results;
    }

    /// <summary>
    /// Enumerates LABELVIEW's property entries inside one object record. Each entry is
    /// <c>01 80</c>, a 32-bit index, a 32-bit payload size, then the payload.
    /// </summary>
    public static List<TeklynxProperty> ReadProperties(ReadOnlySpan<byte> body)
    {
        var properties = new List<TeklynxProperty>();
        var cursor = 0;

        while (cursor + 6 <= body.Length)
        {
            var marker = IndexOf(body, [0x01, 0x80], cursor);
            if (marker < 0)
            {
                break;
            }

            if (marker + 10 > body.Length)
            {
                break;
            }

            var index = BinaryPrimitives.ReadUInt32LittleEndian(body[(marker + 2)..]);
            var size = BinaryPrimitives.ReadUInt32LittleEndian(body[(marker + 6)..]);

            if (index > 0x400
                || size < 10
                || marker + 10 + size > body.Length)
            {
                cursor = marker + 2;
                continue;
            }

            var payload = body.Slice(marker + 10, (int)size);
            if (!IsValuePayload(payload))
            {
                cursor = marker + 2;
                continue;
            }

            properties.Add(new TeklynxProperty(index, payload.ToArray()));

            // The trailing 32-bit "size" is an identifier, not a payload length, so the next entry
            // is located by scanning for its marker rather than by skipping a byte count.
            cursor = marker + 2;
        }

        return properties;
    }

    private static bool IsValuePayload(ReadOnlySpan<byte> payload)
    {
        if (payload.Length < 14
            || payload[2] != 0xFF
            || payload[3] != 0xFE
            || payload[4] != 0xFF
            || payload[5] != 0x00)
        {
            return false;
        }

        if (payload[0] is not (3 or 4 or 8 or 11))
        {
            return false;
        }

        var count = BinaryPrimitives.ReadUInt16LittleEndian(payload[6..]);
        return count is >= 1 and <= 8;
    }

    /// <summary>
    /// Reads the integer a property carries. Every property this parser cares about (rotation,
    /// alignment, box width/height, anchor x/y) stores it as a 32-bit little-endian int at
    /// payload offset 14.
    /// </summary>
    public static int ReadInt(TeklynxProperty property)
        => property.Payload.Length >= 18
            ? BinaryPrimitives.ReadInt32LittleEndian(property.Payload.AsSpan(14))
            : 0;
}

public sealed record TeklynxProperty(uint Index, byte[] Payload);
