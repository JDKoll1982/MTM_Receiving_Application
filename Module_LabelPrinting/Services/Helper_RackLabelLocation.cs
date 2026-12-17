using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Helpers;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// The rack label's location rules: canonical formatting, start-to-stop expansion and the arrow a
/// location's rack-height digit asks for.
/// </summary>
public static class Helper_RackLabelLocation
{
    /// <summary>The most labels one print run can generate, matching the original label counter.</summary>
    public const int MaximumLabels = 99;

    /// <summary>The glyph printed when the rack-height digit is 1.</summary>
    public const string UpArrow = "\u2191";

    /// <summary>The glyph printed when the rack-height digit is 0.</summary>
    public const string DownArrow = "\u2193";

    /// <summary>
    /// A location whose final hyphen-separated segment is a one or two digit number, captured as the
    /// prefix to keep and the number to increment.
    /// </summary>
    private static readonly Regex s_rangePartRegex = new(
        @"^(?<prefix>.+-)(?<number>\d{1,2})$",
        RegexOptions.Compiled | RegexOptions.CultureInvariant
    );

    /// <summary>
    /// Formats a typed location the way every other MTM location field does, falling back to trimmed
    /// upper case when the value does not fit a known layout.
    /// </summary>
    /// <param name="rawInput">Location text as typed or scanned.</param>
    /// <returns>The canonical location, or an empty string for blank input.</returns>
    public static string Normalize(string? rawInput)
    {
        if (string.IsNullOrWhiteSpace(rawInput))
        {
            return string.Empty;
        }

        return Helper_SharedLocationFormat.Sanitize(rawInput) ?? rawInput.Trim().ToUpperInvariant();
    }

    /// <summary>Splits a location into the prefix every range label keeps and its final number.</summary>
    /// <param name="input">The location to split.</param>
    /// <param name="prefix">Everything through the final hyphen, in upper case.</param>
    /// <param name="number">The final one or two digit number.</param>
    /// <returns><see langword="true"/> when the location ends in a rangeable number.</returns>
    public static bool TryParsePart(string? input, out string prefix, out int number)
    {
        prefix = string.Empty;
        number = 0;

        var normalized = Normalize(input);
        var match = s_rangePartRegex.Match(normalized);

        if (!match.Success)
        {
            return false;
        }

        if (
            !int.TryParse(
                match.Groups["number"].Value,
                NumberStyles.None,
                CultureInfo.InvariantCulture,
                out number
            )
        )
        {
            return false;
        }

        prefix = match.Groups["prefix"].Value.ToUpperInvariant();
        return true;
    }

    /// <summary>
    /// Expands a start and stop location into every label to print. The stop and start swap when
    /// reversed; both bounds must share the same prefix and only the final number changes.
    /// </summary>
    /// <param name="startInput">The start location typed by the operator.</param>
    /// <param name="stopInput">The stop location typed by the operator.</param>
    /// <param name="errorMessage">Why no plan could be built, when it could not.</param>
    /// <returns>The plan, or <see langword="null"/> when the range is not valid.</returns>
    public static Model_RackLabelRangePlan? TryBuildRange(
        string? startInput,
        string? stopInput,
        out string? errorMessage
    )
    {
        errorMessage = null;

        var start = Normalize(startInput);
        var stop = Normalize(stopInput);

        if (start.Length == 0 || stop.Length == 0)
        {
            errorMessage = "Enter both a Start Location and a Stop Location.";
            return null;
        }

        if (!TryParsePart(start, out var startPrefix, out var startNumber))
        {
            errorMessage = $"Start Location '{start}' must end in a 1–2 digit number, for example DC-E1-10.";
            return null;
        }

        if (!TryParsePart(stop, out var stopPrefix, out var stopNumber))
        {
            errorMessage = $"Stop Location '{stop}' must end in a 1–2 digit number, for example DC-E1-12.";
            return null;
        }

        if (!string.Equals(startPrefix, stopPrefix, StringComparison.OrdinalIgnoreCase))
        {
            errorMessage =
                "Start and Stop must share the same rack, bay and height (for example DC-E1-10 and DC-E1-12).";
            return null;
        }

        var wasSwapped = stopNumber < startNumber;

        if (wasSwapped)
        {
            (startNumber, stopNumber) = (stopNumber, startNumber);
        }

        var count = stopNumber - startNumber + 1;

        if (count > MaximumLabels)
        {
            errorMessage =
                $"A range can print at most {MaximumLabels} labels; this range asks for {count}.";
            return null;
        }

        var prefix = startPrefix.ToUpperInvariant();
        var locations = new List<string>(count);

        for (var number = startNumber; number <= stopNumber; number++)
        {
            locations.Add($"{prefix}{number:00}");
        }

        return new Model_RackLabelRangePlan(
            $"{prefix}{startNumber:00}",
            $"{prefix}{stopNumber:00}",
            wasSwapped,
            locations
        );
    }

    /// <summary>
    /// The arrow both sides of the label print: up for rack-height digit 1, down for 0, and none for
    /// any other value or a location without a letter+digit middle segment.
    /// </summary>
    /// <param name="location">The label's canonical location.</param>
    /// <returns>The arrow glyph, or an empty string when none is printed.</returns>
    public static string ArrowFor(string? location)
    {
        var normalized = Normalize(location);
        var parts = normalized.Split('-');

        if (parts.Length != 3)
        {
            return string.Empty;
        }

        var middle = parts[1];

        if (middle.Length != 2 || !char.IsLetter(middle[0]) || !char.IsDigit(middle[1]))
        {
            return string.Empty;
        }

        return middle[1] switch
        {
            '1' => UpArrow,
            '0' => DownArrow,
            _ => string.Empty,
        };
    }
}
