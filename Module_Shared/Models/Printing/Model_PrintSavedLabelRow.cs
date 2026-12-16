using System;
using System.Globalization;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One row saved on a module's label data table, as the print control sees it: enough to name the row in a
/// list and to ask the owning module to print it again.
/// </summary>
/// <remarks>
/// The row is a copy, not a live record. A module maps its own load model onto this shape, keeps the
/// original beside it, and turns a selection of these back into the tags its label prints.
/// </remarks>
public sealed class Model_PrintSavedLabelRow
{
    /// <summary>The module's own identifier for the row, used to find the original it came from.</summary>
    public string SourceRowId { get; init; } = string.Empty;

    /// <summary>The label or load number the row prints, when the module gives it one.</summary>
    public string LabelNumber { get; init; } = string.Empty;

    /// <summary>The part the row prints.</summary>
    public string PartId { get; init; } = string.Empty;

    /// <summary>The part's description, when the module holds one.</summary>
    public string PartDescription { get; init; } = string.Empty;

    /// <summary>The quantity or weight the row prints.</summary>
    public decimal Quantity { get; init; }

    /// <summary>Where the load was put away.</summary>
    public string Location { get; init; } = string.Empty;

    /// <summary>The purchase order the row carries, when it has one.</summary>
    public string PoNumber { get; init; } = string.Empty;

    /// <summary>The heat or lot the row prints, when it has one.</summary>
    public string HeatLotNumber { get; init; } = string.Empty;

    /// <summary>The day the row belongs to.</summary>
    public DateOnly WorkDate { get; init; }

    /// <summary>
    /// The receiving sequence the row belongs to, so rows saved together are shown in one collapsible group.
    /// An empty value groups by part number.
    /// </summary>
    public string GroupKey { get; init; } = string.Empty;

    /// <summary>When the sequence this row belongs to was saved, used to find the newest group.</summary>
    public DateTime? GroupTimestamp { get; init; }

    /// <summary>The operator who saved the row.</summary>
    public int OperatorEmployeeNumber { get; init; }

    /// <summary>
    /// True when this row's label carries a lot code, so the lot also needs its cut-out cards. The module
    /// decides it: Receiving sets it for a row whose lot already has a marking, which is what makes a card
    /// worth printing.
    /// </summary>
    public bool RequiresLotCode { get; init; }

    /// <summary>The quantity as it is shown in the list.</summary>
    public string QuantityText => Quantity.ToString("0.##", CultureInfo.InvariantCulture);

    /// <summary>The day as it is shown in the list.</summary>
    public string WorkDateText => WorkDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);
}
