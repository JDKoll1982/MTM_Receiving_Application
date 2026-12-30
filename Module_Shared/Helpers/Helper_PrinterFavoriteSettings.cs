using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using Microsoft.Win32;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// Reads the Favorite Settings a printer driver keeps for a queue, so the application can offer the
/// printer's own named configurations instead of asking the operator for trays and paper types.
/// </summary>
/// <remarks>
/// KONICA MINOLTA Universal PS stores each favorite as a <c>KMES</c> configuration record under the
/// signed-in user's driver key, with an EasySet order list naming them. Other drivers have no such
/// store and therefore report only <see cref="Model_PrinterFavoriteSetting.DefaultSettingName"/>.
/// </remarks>
public static class Helper_PrinterFavoriteSettings
{
    private const string KonicaDriverKey =
        @"Software\KONICA MINOLTA\KONICA MINOLTA Universal PS";

    private static readonly byte[] s_recordMagic = [(byte)'K', (byte)'M', (byte)'E', (byte)'S'];

    /// <summary>
    /// Reads the Favorite Settings offered for a printer queue.
    /// </summary>
    /// <param name="printerName">The installed printer name, such as a UNC share.</param>
    /// <returns>The favorites with Default Setting first; never empty.</returns>
    public static IReadOnlyList<Model_PrinterFavoriteSetting> Read(string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            return (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default];
        }

        try
        {
            using var queueKey = FindQueueKey(printerName.Trim());

            if (queueKey is null)
            {
                return (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default];
            }

            var data = ReadCombinedData(queueKey);

            return data.Length == 0
                ? (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default]
                : ParseFavoriteData(data, ReadOrderedNames(queueKey));
        }
        catch (Exception exception)
            when (exception is UnauthorizedAccessException or System.Security.SecurityException)
        {
            return (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default];
        }
    }

    private static RegistryKey? FindQueueKey(string printerName)
    {
        var parts = printerName.Split('\\', StringSplitOptions.RemoveEmptyEntries);

        if (parts.Length < 2)
        {
            return null;
        }

        var server = parts[0].Trim();
        var queue = parts[1].Trim();

        using var driverKey = Registry.CurrentUser.OpenSubKey(KonicaDriverKey, writable: false);

        if (driverKey is null)
        {
            return null;
        }

        return driverKey.OpenSubKey($@"{server}\{queue}", writable: false);
    }

    private static IReadOnlyList<string> ReadOrderedNames(RegistryKey queueKey)
    {
        var entries = new List<(int Slot, string Name)>();

        foreach (var valueName in queueKey.GetValueNames())
        {
            if (
                !valueName.StartsWith("EasySetOrder", StringComparison.OrdinalIgnoreCase)
                || valueName.Length <= "EasySetOrder".Length
                || !int.TryParse(
                    valueName["EasySetOrder".Length..],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var slot
                )
                || queueKey.GetValue(valueName) is not string value
            )
            {
                continue;
            }

            var comma = value.IndexOf(',');

            if (comma < 0)
            {
                continue;
            }

            var name = value[(comma + 1)..].Trim();

            if (!string.IsNullOrWhiteSpace(name))
            {
                entries.Add((slot, name));
            }
        }

        return entries.OrderBy(entry => entry.Slot).Select(entry => entry.Name).ToList();
    }

    internal static IReadOnlyList<Model_PrinterFavoriteSetting> ParseFavoriteData(
        byte[] data,
        IReadOnlyList<string> orderedNames
    )
    {
        var records = ParseRecords(data);
        var favorites = new List<Model_PrinterFavoriteSetting>
        {
            Model_PrinterFavoriteSetting.Default,
        };

        foreach (var name in orderedNames)
        {
            if (
                string.IsNullOrWhiteSpace(name)
                || string.Equals(
                    name,
                    Model_PrinterFavoriteSetting.DefaultSettingName,
                    StringComparison.OrdinalIgnoreCase
                )
                || !records.TryGetValue(name, out var record)
                || favorites.Any(item =>
                    string.Equals(item.Name, name, StringComparison.OrdinalIgnoreCase)
                )
            )
            {
                continue;
            }

            favorites.Add(record with { Name = name });
        }

        return favorites;
    }

    private static Dictionary<string, Model_PrinterFavoriteSetting> ParseRecords(byte[] data)
    {
        var records = new Dictionary<string, Model_PrinterFavoriteSetting>(
            StringComparer.OrdinalIgnoreCase
        );
        var starts = FindRecordStarts(data);

        for (var index = 0; index < starts.Count; index++)
        {
            var start = starts[index];
            var end = index + 1 < starts.Count ? starts[index + 1] : data.Length;
            var record = ParseRecord(data, start, end);

            if (record is not null)
            {
                records[record.Name] = record;
            }
        }

        return records;
    }

    private static byte[] ReadCombinedData(RegistryKey queueKey)
    {
        var chunks = new List<(int Index, byte[] Data)>();

        foreach (var valueName in queueKey.GetValueNames())
        {
            if (
                !valueName.StartsWith("EasySetData", StringComparison.OrdinalIgnoreCase)
                || valueName.Length <= "EasySetData".Length
                || !int.TryParse(
                    valueName["EasySetData".Length..],
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var index
                )
            )
            {
                continue;
            }

            if (queueKey.GetValue(valueName) is byte[] blob and { Length: > 0 })
            {
                chunks.Add((index, blob));
            }
        }

        return CombineChunks(chunks);
    }

    internal static byte[] CombineChunks(IReadOnlyList<(int Index, byte[] Data)> chunks)
    {
        if (chunks.Count == 0)
        {
            return [];
        }

        var ordered = chunks.OrderBy(chunk => chunk.Index).ToList();
        var combined = new byte[ordered.Sum(chunk => chunk.Data.Length)];
        var offset = 0;

        foreach (var chunk in ordered)
        {
            Buffer.BlockCopy(chunk.Data, 0, combined, offset, chunk.Data.Length);
            offset += chunk.Data.Length;
        }

        return combined;
    }

    private static List<int> FindRecordStarts(byte[] blob)
    {
        var starts = new List<int>();
        var position = 0;

        while (position <= blob.Length - s_recordMagic.Length)
        {
            if (
                blob[position] == s_recordMagic[0]
                && blob[position + 1] == s_recordMagic[1]
                && blob[position + 2] == s_recordMagic[2]
                && blob[position + 3] == s_recordMagic[3]
            )
            {
                starts.Add(position);
                position += s_recordMagic.Length;
            }
            else
            {
                position++;
            }
        }

        return starts;
    }

    private static Model_PrinterFavoriteSetting? ParseRecord(byte[] blob, int start, int end)
    {
        if (end - start <= 8)
        {
            return null;
        }

        var text = Encoding.Unicode.GetString(blob, start + 8, end - start - 8).TrimEnd('\0');

        if (!text.Contains("[OEMDEV]", StringComparison.Ordinal))
        {
            return null;
        }

        var name = ReadQuoted(text, "name=");
        var comment = ReadQuoted(text, "comment=");

        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var values = ReadOemDev(text);

        return new Model_PrinterFavoriteSetting(
            name,
            comment,
            ReadCommentOrientation(comment) ?? ReadShort(values, "nOrientation") ?? 1,
            ReadShort(values, "nPhysPaperSize") ?? ReadShort(values, "nOutPaperSize"),
            ReadShort(values, "nDefaultSource"),
            ReadUInt(values, "nMediaType") ?? 256,
            ReadShort(values, "nDuplex") ?? 2
        );
    }

    private static short? ReadCommentOrientation(string? comment)
    {
        if (string.IsNullOrWhiteSpace(comment))
        {
            return null;
        }

        var lines = comment
            .Replace("\\r\\n", "\n", StringComparison.Ordinal)
            .Replace("\r\n", "\n", StringComparison.Ordinal)
            .Replace('\r', '\n')
            .Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        foreach (var line in lines)
        {
            if (string.Equals(line, "Portrait", StringComparison.OrdinalIgnoreCase))
            {
                return 1;
            }

            if (string.Equals(line, "Landscape", StringComparison.OrdinalIgnoreCase))
            {
                return 2;
            }
        }

        return null;
    }

    private static string ReadQuoted(string text, string key)
    {
        var marker = text.IndexOf(key + "\"", StringComparison.Ordinal);

        if (marker < 0)
        {
            return string.Empty;
        }

        var start = marker + key.Length + 1;
        var end = text.IndexOf('"', start);

        return end > start ? text[start..end] : string.Empty;
    }

    private static Dictionary<string, string> ReadOemDev(string text)
    {
        var values = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        var header = text.IndexOf("[OEMDEV]", StringComparison.Ordinal);

        if (header < 0)
        {
            return values;
        }

        var lines = text[(header + "[OEMDEV]".Length)..].Split('\n');

        foreach (var rawLine in lines)
        {
            var line = rawLine.Trim();

            if (line.StartsWith('['))
            {
                break;
            }

            if (line.Length == 0 || line.StartsWith(';') || line.StartsWith('#'))
            {
                continue;
            }

            var equals = line.IndexOf('=');

            if (equals <= 0)
            {
                continue;
            }

            values[line[..equals].Trim()] = line[(equals + 1)..].Trim();
        }

        return values;
    }

    private static short? ReadShort(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var text)
        && short.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;

    private static uint? ReadUInt(Dictionary<string, string> values, string key) =>
        values.TryGetValue(key, out var text)
        && uint.TryParse(text, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
}
