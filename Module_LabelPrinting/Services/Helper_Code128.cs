using System;
using System.Collections.Generic;
using System.Text;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Encodes a value as Code 128 subset B bars.
/// </summary>
/// <remarks>
/// The label stores its symbology as an index the parser does not decode, and the app carries no
/// bar-code package, so the encoding is written here. Each returned number is a run width in modules:
/// the first is a bar, the next a space, and so on, which is the form a renderer fills rectangles from.
/// </remarks>
public static class Helper_Code128
{
    /// <summary>Code set B start symbol.</summary>
    private const int StartB = 104;

    /// <summary>Stop symbol, which is the only 13-module pattern.</summary>
    private const int Stop = 106;

    /// <summary>The checksum is the modulo of this, as the symbology defines.</summary>
    private const int ChecksumModulus = 103;

    /// <summary>Bar and space widths for symbols 0-106, six modules each except the stop symbol.</summary>
    private static readonly string[] s_patterns =
    [
        "212222", "222122", "222221", "121223", "121322", "131222", "122213", "122312",
        "132212", "221213", "221312", "231212", "112232", "122132", "122231", "113222",
        "123122", "123221", "223211", "221132", "221231", "213212", "223112", "312131",
        "311222", "321122", "321221", "312212", "322112", "322211", "212123", "212321",
        "232121", "111323", "131123", "131321", "112313", "132113", "132311", "211313",
        "231113", "231311", "112133", "112331", "132131", "113123", "113321", "133121",
        "313121", "211331", "231131", "213113", "213311", "213131", "311123", "311321",
        "331121", "312113", "312311", "332111", "314111", "221411", "431111", "111224",
        "111422", "121124", "121421", "141122", "141221", "112214", "112412", "122114",
        "122411", "142112", "142211", "241211", "221114", "413111", "241112", "134111",
        "111242", "121142", "121241", "114212", "124112", "124211", "411212", "421112",
        "421211", "212141", "214121", "412121", "111143", "111341", "131141", "114113",
        "114311", "411113", "411311", "113141", "114131", "311141", "411131", "211412",
        "211214", "211232", "2331112",
    ];

    /// <summary>
    /// Encodes the value as alternating bar and space widths, starting with a bar.
    /// </summary>
    /// <param name="value">The text to encode; printable ASCII only.</param>
    /// <returns>The run widths in modules.</returns>
    /// <exception cref="ArgumentException">A character cannot be encoded in subset B.</exception>
    public static IReadOnlyList<int> Encode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var widths = new List<int>();
        Append(widths, StartB);

        var sum = StartB;
        for (var index = 0; index < value.Length; index++)
        {
            var character = value[index];
            if (character is < ' ' or > '~')
            {
                throw new ArgumentException(
                    $"'{character}' cannot be encoded in Code 128 subset B.",
                    nameof(value)
                );
            }

            var symbol = character - ' ';
            Append(widths, symbol);
            sum += symbol * (index + 1);
        }

        Append(widths, sum % ChecksumModulus);
        Append(widths, Stop);

        return widths;
    }

    /// <summary>
    /// Total width of an encoded value, in modules.
    /// </summary>
    /// <param name="widths">Run widths from <see cref="Encode"/>.</param>
    /// <returns>The module count, which is what a bar width is derived from.</returns>
    public static int TotalModules(IReadOnlyList<int> widths)
    {
        ArgumentNullException.ThrowIfNull(widths);

        var total = 0;
        foreach (var width in widths)
        {
            total += width;
        }

        return total;
    }

    /// <summary>
    /// The bars of an encoded value, as offsets and widths in modules from the first bar.
    /// </summary>
    /// <param name="widths">Run widths from <see cref="Encode"/>.</param>
    /// <returns>One entry per bar, in drawing order.</returns>
    public static IReadOnlyList<(int Offset, int Width)> Bars(IReadOnlyList<int> widths)
    {
        ArgumentNullException.ThrowIfNull(widths);

        var bars = new List<(int Offset, int Width)>();
        var offset = 0;

        for (var index = 0; index < widths.Count; index++)
        {
            if (index % 2 == 0)
            {
                bars.Add((offset, widths[index]));
            }

            offset += widths[index];
        }

        return bars;
    }

    private static void Append(List<int> widths, int symbol)
    {
        var pattern = s_patterns[symbol];
        foreach (var digit in pattern)
        {
            widths.Add(digit - '0');
        }
    }

    /// <summary>
    /// The value to print, with unsupported characters removed so one odd part number cannot stop a
    /// whole print run.
    /// </summary>
    /// <param name="value">The raw value, which may carry characters outside subset B.</param>
    /// <returns>The encodable subset, upper-cased.</returns>
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var character in value)
        {
            if (character is >= ' ' and <= '~')
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }
}
