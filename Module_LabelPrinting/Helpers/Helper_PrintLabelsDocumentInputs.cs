using System;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Helpers;

/// <summary>
/// Validates the inputs collected by the Print Labels document modals before anything is loaded or printed.
/// </summary>
public static class Helper_PrintLabelsDocumentInputs
{
    /// <summary>The most message labels one print run can build.</summary>
    public const int MaximumMessageLabelCount = 50;

    /// <summary>The message label's free-text attention bottom line.</summary>
    public const string MessageBottomLabelAttention = "Attention";

    /// <summary>The message label's validated PO-number bottom line.</summary>
    public const string MessageBottomLabelPurchaseOrder = "PO Number";

    /// <summary>Validates the End of Day Report modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateEndOfDay(Model_PrintLabels_EndOfDayReportInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.StartDate is null || input.EndDate is null)
        {
            return "Choose both a start date and an end date.";
        }

        if (input.StartDate.Value.Date > input.EndDate.Value.Date)
        {
            return "The start date must be on or before the end date.";
        }

        if (
            input.IncludeReceiving is false
            && input.IncludeDunnage is false
            && input.IncludeVolvo is false
        )
        {
            return "Tick at least one area before printing the report.";
        }

        return null;
    }

    /// <summary>Validates the Delivery Schedule modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateDeliverySchedule(Model_PrintLabels_DeliveryScheduleInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (
            input.FromDate is not null
            && input.ToDate is not null
            && input.FromDate.Value.Date > input.ToDate.Value.Date
        )
        {
            return "The from date must be on or before the to date.";
        }

        if (
            input.ShowNearFilled
            && (
                !int.TryParse(input.NearFillPctText?.Trim(), out var percent)
                || percent < 1
                || percent > 99
            )
        )
        {
            return "Enter a near-filled percentage from 1 to 99.";
        }

        return null;
    }

    /// <summary>Reads the near-filled percentage, falling back to 90 when the text is not a number.</summary>
    /// <param name="text">The percentage text.</param>
    /// <returns>A value clamped to 1-99.</returns>
    public static int ParseNearFillPercentage(string? text) =>
        int.TryParse(text?.Trim(), out var percent) ? Math.Clamp(percent, 1, 99) : 90;

    /// <summary>Validates the Receiving Analytics modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateReceivingAnalytics(
        Model_PrintLabels_ReceivingAnalyticsInput input
    )
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.FromDate is null || input.ToDate is null)
        {
            return "Choose both a start date and an end date.";
        }

        if (input.FromDate.Value.Date > input.ToDate.Value.Date)
        {
            return "The start date must be on or before the end date.";
        }

        if (!IsKnownPeriod(input.Period))
        {
            return "Choose Day, Week, or Month as the period.";
        }

        if (
            input.ScopeParts is false
            && input.ScopeCoils is false
            && input.ScopeFlat is false
            && input.ScopeOutside is false
            && input.ScopeUninventoried is false
        )
        {
            return "Tick at least one category before printing.";
        }

        return null;
    }

    /// <summary>Validates the Stock &amp; Supply Report (Part Dossier) modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidatePartDossier(Model_PrintLabels_PartDossierInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.SearchMode == Enum_PrintLabels_PartDossierSearchMode.LocationRange)
        {
            if (
                string.IsNullOrWhiteSpace(input.RangeStart)
                || string.IsNullOrWhiteSpace(input.RangeStop)
            )
            {
                return "Enter both a start and a stop location for the range.";
            }
        }
        else if (string.IsNullOrWhiteSpace(input.SearchTerm))
        {
            return "Enter a search term before printing.";
        }

        if (!IsKnownHighlightOption(input.HighlightOption))
        {
            return "Choose 30, 60, 90, or All as the highlight window.";
        }

        return null;
    }

    /// <summary>Validates the Stock &amp; Supply Transaction Sheet modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateTransactionSheet(
        Model_PrintLabels_TransactionSheetInput input
    )
    {
        ArgumentNullException.ThrowIfNull(input);

        if (
            string.IsNullOrWhiteSpace(input.RangeStart)
            || string.IsNullOrWhiteSpace(input.RangeStop)
        )
        {
            return "Enter both a start and a stop location for the range.";
        }

        if (
            input.ReceiptStart is not null
            && input.ReceiptEnd is not null
            && input.ReceiptStart.Value.Date > input.ReceiptEnd.Value.Date
        )
        {
            return "The receipt start date must be on or before the receipt end date.";
        }

        return null;
    }

    /// <summary>Validates the Heat / Lot Management Report modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateHeatLotReport(Model_PrintLabels_HeatLotInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (
            input.FromDate is not null
            && input.ToDate is not null
            && input.FromDate.Value.Date > input.ToDate.Value.Date
        )
        {
            return "The from date must be on or before the to date.";
        }

        return null;
    }

    /// <summary>Validates the Non-Inventoried Book modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateNonInventoriedBook(Model_PrintLabels_BookInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (input.SelectedPartIds is null || input.SelectedPartIds.Count == 0)
        {
            return "Tick at least one part to build the book.";
        }

        return null;
    }

    /// <summary>Validates the Message Label modal inputs.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <returns>The reason printing is blocked, or null when valid.</returns>
    public static string? ValidateMessageLabel(Model_PrintLabels_MessageLabelInput input)
    {
        ArgumentNullException.ThrowIfNull(input);

        if (string.IsNullOrWhiteSpace(input.Line1) && string.IsNullOrWhiteSpace(input.Line2))
        {
            return "Enter a message on Line 1 or Line 2 before printing.";
        }

        if (input.LabelCount < 1 || input.LabelCount > MaximumMessageLabelCount)
        {
            return $"Choose how many labels to print from 1 to {MaximumMessageLabelCount}.";
        }

        if (input.IsBoxCounted && string.IsNullOrWhiteSpace(input.BoxName))
        {
            return "Enter a box name when the box count is on.";
        }

        var bottomLabel = input.BottomLabel?.Trim() ?? string.Empty;
        var isAttention = string.Equals(
            bottomLabel,
            MessageBottomLabelAttention,
            StringComparison.OrdinalIgnoreCase
        );
        var isPurchaseOrder = string.Equals(
            bottomLabel,
            MessageBottomLabelPurchaseOrder,
            StringComparison.OrdinalIgnoreCase
        );

        if (!isAttention && !isPurchaseOrder)
        {
            return "Choose Attention or PO Number as the bottom label.";
        }

        if (isPurchaseOrder)
        {
            if (string.IsNullOrWhiteSpace(input.BottomText))
            {
                return "Enter a PO number when PO Number is selected.";
            }

            var normalized = Helper_DunnagePoNumber.FormatForEntry(input.BottomText);
            if (!Helper_DunnagePoNumber.IsValidLookupInput(normalized))
            {
                return "Enter a valid PO number such as PO-073464.";
            }
        }

        return null;
    }

    private static bool IsKnownPeriod(string? period) =>
        string.Equals(period, "Day", StringComparison.OrdinalIgnoreCase)
        || string.Equals(period, "Week", StringComparison.OrdinalIgnoreCase)
        || string.Equals(period, "Month", StringComparison.OrdinalIgnoreCase);

    private static bool IsKnownHighlightOption(string? option) =>
        string.Equals(option, "30", StringComparison.Ordinal)
        || string.Equals(option, "60", StringComparison.Ordinal)
        || string.Equals(option, "90", StringComparison.Ordinal)
        || string.Equals(option, "All", StringComparison.Ordinal);
}
