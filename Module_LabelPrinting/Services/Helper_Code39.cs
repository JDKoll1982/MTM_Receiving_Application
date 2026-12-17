using System;
using System.Collections.Generic;
using System.Text;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Encodes a value as Code 39 bars, with the start and stop characters included.
/// </summary>
/// <remarks>
/// Code 39 uses nine elements per character — five bars and four spaces — of which three are wide.
/// Each returned number is a run width in modules: the first is a bar, the next a space, and so on,
/// which is the form the label renderer fills rectangles from.
/// </remarks>
public static class Helper_Code39
{
    private const int Narrow = 1;

    private const int Wide = 3;

    private const char StartStop = '*';

    /// <summary>Bar/space widths for each character, in bar-space order, 1 = narrow and 2 = wide.</summary>
    private static readonly Dictionary<char, string> s_patterns = new()
    {
        ['0'] = "111221211",
        ['1'] = "211211112",
        ['2'] = "112211112",
        ['3'] = "212211111",
        ['4'] = "111221112",
        ['5'] = "211221111",
        ['6'] = "112221111",
        ['7'] = "111211212",
        ['8'] = "211211211",
        ['9'] = "112211211",
        ['A'] = "211112112",
        ['B'] = "112112112",
        ['C'] = "212112111",
        ['D'] = "111122112",
        ['E'] = "211122111",
        ['F'] = "112122111",
        ['G'] = "111112212",
        ['H'] = "211112211",
        ['I'] = "112112211",
        ['J'] = "111122211",
        ['K'] = "211111122",
        ['L'] = "112111122",
        ['M'] = "212111121",
        ['N'] = "111121122",
        ['O'] = "211121121",
        ['P'] = "112121121",
        ['Q'] = "111111222",
        ['R'] = "211111221",
        ['S'] = "112111221",
        ['T'] = "111121221",
        ['U'] = "221111112",
        ['V'] = "122111112",
        ['W'] = "222111111",
        ['X'] = "121121112",
        ['Y'] = "221121111",
        ['Z'] = "122121111",
        ['-'] = "121111212",
        ['.'] = "221111211",
        [' '] = "122111211",
        ['$'] = "121212111",
        ['/'] = "121211121",
        ['+'] = "121112121",
        ['%'] = "111212121",
        [StartStop] = "121121211",
    };

    /// <summary>True when a character can be encoded as data (the start/stop character is not data).</summary>
    /// <param name="value">The character to test.</param>
    /// <returns><c>true</c> when Code 39 has a pattern for the character.</returns>
    public static bool IsSupported(char value)
    {
        var canonical = char.ToUpperInvariant(value);
        return canonical != StartStop && s_patterns.ContainsKey(canonical);
    }

    /// <summary>
    /// Encodes the value as alternating bar and space widths, starting with a bar.
    /// </summary>
    /// <param name="value">The text to encode; upper-case letters, digits and the supported punctuation.</param>
    /// <returns>The run widths in modules.</returns>
    /// <exception cref="ArgumentException">A character cannot be encoded in Code 39.</exception>
    public static IReadOnlyList<int> Encode(string value)
    {
        ArgumentNullException.ThrowIfNull(value);

        var widths = new List<int>();
        AppendSymbol(widths, StartStop);
        widths.Add(Narrow);

        foreach (var raw in value)
        {
            var character = char.ToUpperInvariant(raw);

            if (character == StartStop || !s_patterns.ContainsKey(character))
            {
                throw new ArgumentException(
                    $"'{raw}' cannot be encoded in Code 39.",
                    nameof(value)
                );
            }

            AppendSymbol(widths, character);
            widths.Add(Narrow);
        }

        AppendSymbol(widths, StartStop);
        return widths;
    }

    /// <summary>Total width of an encoded value, in modules.</summary>
    /// <param name="widths">Run widths from <see cref="Encode"/>.</param>
    /// <returns>The module count, which is what a bar width is derived from.</returns>
    public static int TotalModules(IReadOnlyList<int> widths)
    {
        var total = 0;
        foreach (var width in widths)
        {
            total += width;
        }

        return total;
    }

    /// <summary>The bars of an encoded value, as offsets and widths in modules from the first bar.</summary>
    /// <param name="widths">Run widths from <see cref="Encode"/>.</param>
    /// <returns>One entry per bar, in drawing order.</returns>
    public static IReadOnlyList<(int Offset, int Width)> Bars(IReadOnlyList<int> widths)
    {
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

    /// <summary>
    /// The value to print, upper-cased with unsupported characters removed so one odd location
    /// cannot stop a whole print run.
    /// </summary>
    /// <param name="value">The raw value.</param>
    /// <returns>The encodable subset, upper-cased.</returns>
    public static string Sanitize(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return string.Empty;
        }

        var builder = new StringBuilder(value.Length);
        foreach (var raw in value)
        {
            var character = char.ToUpperInvariant(raw);
            if (character != StartStop && s_patterns.ContainsKey(character))
            {
                builder.Append(character);
            }
        }

        return builder.ToString();
    }

    private static void AppendSymbol(List<int> widths, char symbol)
    {
        foreach (var digit in s_patterns[symbol])
        {
            widths.Add(digit == '2' ? Wide : Narrow);
        }
    }
}
