using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The values one master label prints: its part / quantity / PO lines, its totals, and who created it.
/// </summary>
/// <remarks>
/// The master label is not built from receiving rows but from whichever rows an operator gathered into
/// one label, so it prints one line per distinct part and PO pair rather than a single load's weight.
/// </remarks>
public sealed record Model_MasterLabelContent
{
    /// <summary>The part / quantity / PO lines the label prints, in printed order.</summary>
    public required IReadOnlyList<Model_MasterLabelLine> Lines { get; init; }

    /// <summary>
    /// Package breakdown printed in the footer, or empty when the source rows carry none.
    /// </summary>
    public string PackageSummary { get; init; } = string.Empty;

    /// <summary>
    /// The vendor printed above the footer's bottom rule, or empty when nothing knows it. The master
    /// label's own design takes this from a user-set customer field this application does not collect
    /// for a master label, so an empty value is the normal case rather than an error.
    /// </summary>
    public string VendorName { get; init; } = string.Empty;

    /// <summary>
    /// True when any part the label covers is on the welded-coil list, so the tag prints the weld graphic
    /// in place of the company logo with the words "Requires Welding" and an empty tick box beneath it,
    /// exactly as the design's <c>WeldCheck</c> asks for the swap.
    /// </summary>
    public bool RequiresWeld { get; init; }

    /// <summary>The operator who created the label.</summary>
    public int OperatorEmployeeNumber { get; init; }

    /// <summary>The day the label is created for.</summary>
    public DateOnly WorkDate { get; init; }
}
