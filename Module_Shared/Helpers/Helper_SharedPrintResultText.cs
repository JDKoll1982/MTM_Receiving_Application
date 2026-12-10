using System;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Helpers;

/// <summary>
/// The one place a print outcome is turned into the operator's sentence. The wording claims only
/// what the application can know, so a successful submission reads as sent to the printer, never
/// as printed.
/// </summary>
public static class Helper_SharedPrintResultText
{
    /// <summary>Renders the sentence the result strip shows for a job result.</summary>
    /// <param name="result">The job result to describe.</param>
    /// <returns>The operator-facing sentence.</returns>
    public static string Describe(Model_PrintJobResult result)
    {
        return result.Outcome switch
        {
            Enum_PrintJobOutcome.Sent => DescribeSent(result),
            Enum_PrintJobOutcome.Cancelled => "Print cancelled — nothing was sent",
            Enum_PrintJobOutcome.Refused => $"Print refused — {Reason(result.Message, "the job was refused")}",
            Enum_PrintJobOutcome.Failed => DescribeFailed(result),
            Enum_PrintJobOutcome.HandedOff => DescribeHandedOff(result),
            _ => string.Empty,
        };
    }

    /// <summary>
    /// The job went to another program, so the sentence names that program and the label and claims
    /// nothing about paper: neither "printed" nor "sent" appears anywhere in it.
    /// </summary>
    private static string DescribeHandedOff(Model_PrintJobResult result)
    {
        var label =
            Module_Shared.Settings.LabelCatalog.TryGet(result.LabelKey, out var definition)
                ? definition.LabelName
                : result.LabelKey;

        return string.IsNullOrWhiteSpace(label)
            ? "Opened the label file in LABELVIEW."
            : $"Opened {label} in LABELVIEW.";
    }

    private static string DescribeSent(Model_PrintJobResult result)
    {
        return $"Sent {result.PageCount} {Unit(result.PrintTypeKey, result.PageCount)} to {PrinterOrFallback(result.PrinterName)}";
    }

    private static string DescribeFailed(Model_PrintJobResult result)
    {
        var printer = PrinterOrFallback(result.PrinterName);
        return $"Print failed — {Reason(result.Message, $"Printer \"{printer}\" could not be reached")}";
    }

    private static string Unit(string printTypeKey, int count)
    {
        var noun = printTypeKey.Contains("labels", StringComparison.OrdinalIgnoreCase)
            ? "label"
            : "page";

        return count == 1 ? noun : $"{noun}s";
    }

    private static string PrinterOrFallback(string printerName)
    {
        return string.IsNullOrWhiteSpace(printerName)
            ? "the selected printer"
            : printerName.Trim();
    }

    private static string Reason(string? message, string fallback)
    {
        var reason = message?.Trim();
        return string.IsNullOrEmpty(reason) ? fallback : reason;
    }
}
