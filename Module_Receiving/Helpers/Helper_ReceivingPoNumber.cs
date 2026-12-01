using System;
using System.Text.RegularExpressions;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Formats a purchase-order number typed by an operator into the canonical <c>PO-NNNNNN</c> shape.
/// </summary>
public static partial class Helper_ReceivingPoNumber
{
    // 1-6 digits with an optional B/b suffix, after any recognised PO prefix has been stripped.
    [GeneratedRegex(@"^(\d{1,6})([Bb]?)$")]
    private static partial Regex NumberPartPattern();

    /// <summary>
    /// Formats a PO number to canonical form: <c>PO-NNNNNN</c>, six digits zero-padded, with the
    /// blanket-PO <c>B</c> suffix preserved. The prefixes <c>PO-</c> and bare <c>PO</c> are accepted
    /// and stripped. Anything unrecognised is returned trimmed and otherwise untouched.
    /// </summary>
    /// <param name="input">What the operator typed.</param>
    public static string FormatCanonical(string? input)
    {
        if (string.IsNullOrWhiteSpace(input))
        {
            return string.Empty;
        }

        var trimmed = input.Trim();
        var numberPart = StripPurchaseOrderPrefix(trimmed);

        var match = NumberPartPattern().Match(numberPart);
        if (!match.Success)
        {
            return trimmed;
        }

        var digits = match.Groups[1].Value;
        var suffix = match.Groups[2].Value.ToUpperInvariant();
        return $"PO-{digits.PadLeft(6, '0')}{suffix}";
    }

    private static string StripPurchaseOrderPrefix(string trimmed)
    {
        if (trimmed.StartsWith("po-", StringComparison.OrdinalIgnoreCase))
        {
            return trimmed[3..];
        }

        return trimmed.StartsWith("po", StringComparison.OrdinalIgnoreCase) && trimmed.Length > 2
            ? trimmed[2..]
            : trimmed;
    }
}
