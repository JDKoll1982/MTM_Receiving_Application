using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Classifies a duplicate queue insert: an identical stored row is a verified replay, and any receipt
/// field that differs is a conflict that names the load identifier.
/// </summary>
/// <remarks>
/// Every field the receipt insert writes is compared, so a retry after an uncertain outcome can reconcile
/// the submitted row against what is already stored without resubmitting it.
/// </remarks>
public static class Helper_Receiving_ReceiptReplay
{
    /// <summary>
    /// Compares the stored row with the submitted row. Identical receipt fields report a replay; any
    /// difference reports a conflict carrying the load identifier and the differing field names.
    /// </summary>
    /// <param name="storedRow">The row read back from the label queue.</param>
    /// <param name="submittedRow">The row the operator submitted.</param>
    public static ReplayComparison Compare(
        Model_ReceivingLoad storedRow,
        Model_ReceivingLoad submittedRow
    )
    {
        ArgumentNullException.ThrowIfNull(storedRow);
        ArgumentNullException.ThrowIfNull(submittedRow);

        var differingFields = GetDifferingFields(storedRow, submittedRow);

        return new ReplayComparison
        {
            LoadId = submittedRow.LoadID,
            IsReplay = differingFields.Count == 0,
            DifferingFields = differingFields,
        };
    }

    /// <summary>
    /// The names of the receipt-written fields whose stored value differs from the submitted value.
    /// Empty when the stored row is an identical replay.
    /// </summary>
    public static IReadOnlyList<string> GetDifferingFields(
        Model_ReceivingLoad storedRow,
        Model_ReceivingLoad submittedRow
    )
    {
        ArgumentNullException.ThrowIfNull(storedRow);
        ArgumentNullException.ThrowIfNull(submittedRow);

        var differing = new List<string>();

        AddIf(differing, storedRow.LoadNumber != submittedRow.LoadNumber, nameof(Model_ReceivingLoad.LoadNumber));
        AddIf(
            differing,
            storedRow.WeightQuantity != submittedRow.WeightQuantity,
            nameof(Model_ReceivingLoad.WeightQuantity)
        );
        AddIf(differing, !SameText(storedRow.PartID, submittedRow.PartID), nameof(Model_ReceivingLoad.PartID));
        AddIf(
            differing,
            !SameText(storedRow.PartDescription, submittedRow.PartDescription),
            nameof(Model_ReceivingLoad.PartDescription)
        );
        AddIf(differing, !SameText(storedRow.PartType, submittedRow.PartType), nameof(Model_ReceivingLoad.PartType));
        AddIf(differing, !SameText(storedRow.PoNumber, submittedRow.PoNumber), nameof(Model_ReceivingLoad.PoNumber));
        AddIf(
            differing,
            !SameText(storedRow.PoLineNumber, submittedRow.PoLineNumber),
            nameof(Model_ReceivingLoad.PoLineNumber)
        );
        AddIf(differing, !SameText(storedRow.PoVendor, submittedRow.PoVendor), nameof(Model_ReceivingLoad.PoVendor));
        AddIf(differing, !SameText(storedRow.PoStatus, submittedRow.PoStatus), nameof(Model_ReceivingLoad.PoStatus));
        AddIf(
            differing,
            !SameDate(storedRow.PoDueDate, submittedRow.PoDueDate),
            nameof(Model_ReceivingLoad.PoDueDate)
        );
        AddIf(differing, storedRow.QtyOrdered != submittedRow.QtyOrdered, nameof(Model_ReceivingLoad.QtyOrdered));
        AddIf(
            differing,
            !SameText(storedRow.UnitOfMeasure, submittedRow.UnitOfMeasure),
            nameof(Model_ReceivingLoad.UnitOfMeasure)
        );
        AddIf(
            differing,
            storedRow.RemainingQuantity != submittedRow.RemainingQuantity,
            nameof(Model_ReceivingLoad.RemainingQuantity)
        );
        AddIf(
            differing,
            storedRow.EmployeeNumber != submittedRow.EmployeeNumber,
            nameof(Model_ReceivingLoad.EmployeeNumber)
        );
        AddIf(differing, !SameText(storedRow.UserId, submittedRow.UserId), nameof(Model_ReceivingLoad.UserId));
        AddIf(
            differing,
            !SameText(storedRow.UserSetCustomerName, submittedRow.UserSetCustomerName),
            nameof(Model_ReceivingLoad.UserSetCustomerName)
        );
        AddIf(
            differing,
            !SameText(storedRow.UserSetVariable, submittedRow.UserSetVariable),
            nameof(Model_ReceivingLoad.UserSetVariable)
        );
        AddIf(
            differing,
            !SameText(storedRow.HeatLotNumber, submittedRow.HeatLotNumber),
            nameof(Model_ReceivingLoad.HeatLotNumber)
        );
        AddIf(
            differing,
            !SameSecond(storedRow.ReceivedDate, submittedRow.ReceivedDate),
            nameof(Model_ReceivingLoad.ReceivedDate)
        );
        AddIf(
            differing,
            !SameText(storedRow.InitialLocation, submittedRow.InitialLocation),
            nameof(Model_ReceivingLoad.InitialLocation)
        );
        AddIf(
            differing,
            storedRow.PackagesPerLoad != submittedRow.PackagesPerLoad,
            nameof(Model_ReceivingLoad.PackagesPerLoad)
        );
        AddIf(
            differing,
            !SameText(storedRow.PackageTypeName, submittedRow.PackageTypeName),
            nameof(Model_ReceivingLoad.PackageTypeName)
        );
        AddIf(
            differing,
            storedRow.WeightPerPackage != submittedRow.WeightPerPackage,
            nameof(Model_ReceivingLoad.WeightPerPackage)
        );
        AddIf(
            differing,
            storedRow.IsNonPOItem != submittedRow.IsNonPOItem,
            nameof(Model_ReceivingLoad.IsNonPOItem)
        );
        AddIf(
            differing,
            storedRow.IsQualityHoldRequired != submittedRow.IsQualityHoldRequired,
            nameof(Model_ReceivingLoad.IsQualityHoldRequired)
        );
        AddIf(
            differing,
            storedRow.IsQualityHoldAcknowledged != submittedRow.IsQualityHoldAcknowledged,
            nameof(Model_ReceivingLoad.IsQualityHoldAcknowledged)
        );
        AddIf(
            differing,
            !SameText(storedRow.QualityHoldRestrictionType, submittedRow.QualityHoldRestrictionType),
            nameof(Model_ReceivingLoad.QualityHoldRestrictionType)
        );
        AddIf(
            differing,
            !SameText(storedRow.HeatShapeCode, submittedRow.HeatShapeCode),
            nameof(Model_ReceivingLoad.HeatShapeCode)
        );
        AddIf(
            differing,
            !SameText(storedRow.HeatColorCode, submittedRow.HeatColorCode),
            nameof(Model_ReceivingLoad.HeatColorCode)
        );

        return differing;
    }

    private static void AddIf(List<string> differing, bool condition, string fieldName)
    {
        if (condition)
        {
            differing.Add(fieldName);
        }
    }

    private static bool SameText(string? left, string? right) =>
        string.Equals(Normalize(left), Normalize(right), StringComparison.OrdinalIgnoreCase);

    private static string Normalize(string? value) => value?.Trim() ?? string.Empty;

    // The queue column is a DATE, so only the calendar day matters.
    private static bool SameDate(DateTime? left, DateTime? right)
    {
        if (!left.HasValue || !right.HasValue)
        {
            return left.HasValue == right.HasValue;
        }

        return left.Value.Date == right.Value.Date;
    }

    // The insert writes DATETIME, which rounds to the second.
    private static bool SameSecond(DateTime left, DateTime right) =>
        new DateTime(left.Ticks - (left.Ticks % TimeSpan.TicksPerSecond)) == new DateTime(
            right.Ticks - (right.Ticks % TimeSpan.TicksPerSecond)
        );

    /// <summary>
    /// The outcome of comparing one stored row with the submitted row.
    /// </summary>
    public sealed class ReplayComparison
    {
        /// <summary>The submitted load's identifier, which names the load in a conflict.</summary>
        public Guid LoadId { get; init; }

        /// <summary>True when every receipt-written field matches, so the stored row is a verified replay.</summary>
        public bool IsReplay { get; init; }

        /// <summary>True when the stored row differs, so the row is refused as a conflict.</summary>
        public bool IsConflict => !IsReplay;

        /// <summary>The receipt-written fields whose stored value differs from the submitted value.</summary>
        public IReadOnlyList<string> DifferingFields { get; init; } = (string[])[];

        /// <summary>The load identifier as text, for a message that has to name the conflicted load.</summary>
        public string LoadIdentifier => LoadId.ToString("D");
    }
}
