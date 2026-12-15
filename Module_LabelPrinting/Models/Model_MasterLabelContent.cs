using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The values one master label prints: a part, a piece quantity, and who created it.
/// </summary>
/// <remarks>
/// The master label is not built from receiving rows but from whichever rows an operator gathered into
/// one label, so this carries a total piece quantity rather than a single load's weight.
/// </remarks>
public sealed record Model_MasterLabelContent
{
    /// <summary>The part the label is for, which the bar code beside it also encodes.</summary>
    public required string PartId { get; init; }

    /// <summary>The rows' total piece quantity, rounded up the way the label prints it.</summary>
    public decimal PieceQuantity { get; init; }

    /// <summary>The purchase order the rows came from.</summary>
    public string PoNumber { get; init; } = string.Empty;

    /// <summary>
    /// Package breakdown printed under the PO line, or empty when the source rows carry none.
    /// </summary>
    public string PackageSummary { get; init; } = string.Empty;

    /// <summary>
    /// The vendor printed under the PO line, or empty when nothing knows it. The master label's own
    /// design takes this from a user-set customer field this application does not collect for a master
    /// label, so an empty value is the normal case rather than an error.
    /// </summary>
    public string VendorName { get; init; } = string.Empty;

    /// <summary>
    /// True when the part is on the welded-coil list, so the tag prints the weld graphic in place of the
    /// company logo with the words "Requires Welding" and an empty tick box beneath it, exactly as the
    /// design's <c>WeldCheck</c> asks for the swap.
    /// </summary>
    public bool RequiresWeld { get; init; }

    /// <summary>The operator who created the label.</summary>
    public int OperatorEmployeeNumber { get; init; }

    /// <summary>The day the label is created for.</summary>
    public DateOnly WorkDate { get; init; }
}
