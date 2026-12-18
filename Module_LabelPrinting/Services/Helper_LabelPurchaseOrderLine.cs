using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Formats the purchase-order line shared by the label templates.
/// </summary>
internal static class Helper_LabelPurchaseOrderLine
{
    private const string Prefix = "PO-";
    private const string Caption = "PO Number: ";

    /// <summary>
    /// Captions and prefixes a numeric purchase order. A non-PO reference such as
    /// "Customer Supplied" prints as its own value, without the caption or prefix.
    /// </summary>
    public static string Format(string? value, string emptyLine)
    {
        var (formatted, isPurchaseOrder) = Normalize(value);
        if (formatted.Length == 0)
        {
            return emptyLine;
        }

        return isPurchaseOrder ? $"{Caption}{formatted}" : formatted;
    }

    /// <summary>
    /// Formats the purchase-order value without its "PO Number: " caption, for a label that already
    /// places the value under its own caption.
    /// </summary>
    /// <param name="value">The purchase order or reference to format.</param>
    /// <param name="emptyLine">What to print when there is no usable value.</param>
    /// <returns>The prefixed purchase order, the reference as typed, or the empty line.</returns>
    public static string FormatValue(string? value, string emptyLine)
    {
        var (formatted, _) = Normalize(value);
        return formatted.Length == 0 ? emptyLine : formatted;
    }

    private static (string Value, bool IsPurchaseOrder) Normalize(string? value)
    {
        var po = value?.Trim() ?? string.Empty;
        if (po.Length == 0)
        {
            return (string.Empty, false);
        }

        var hasPrefix = po.StartsWith(Prefix, StringComparison.OrdinalIgnoreCase);
        var body = hasPrefix ? po[Prefix.Length..].TrimStart() : po;
        if (body.Length == 0)
        {
            return (string.Empty, false);
        }

        return IsPurchaseOrderNumber(body)
            ? ($"{Prefix}{body}", true)
            : (body, false);
    }

    private static bool IsPurchaseOrderNumber(string value)
    {
        var digits = value.Length > 0 && value[^1] is 'B' or 'b' ? value[..^1] : value;
        if (digits.Length == 0)
        {
            return false;
        }

        var hasNonZeroDigit = false;
        foreach (var character in digits)
        {
            if (!char.IsAsciiDigit(character))
            {
                return false;
            }

            if (character != '0')
            {
                hasNonZeroDigit = true;
            }
        }

        return hasNonZeroDigit;
    }
}
