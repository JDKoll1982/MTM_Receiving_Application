using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Core.Models.Master;

/// <summary>
/// One saved master label row in <c>master_label_data</c>, read back over ODBC by LabelView.
/// </summary>
public class Model_MasterLabel
{
    public int Id { get; set; }

    public string Module { get; set; } = string.Empty;

    public int OperatorEmployeeNumber { get; set; }

    public string OperatorName { get; set; } = string.Empty;

    public DateOnly WorkDate { get; set; }

    /// <summary>The distinct PO numbers or references the label covers, joined with ", ".</summary>
    public string? PoNumber { get; set; }

    /// <summary>The distinct part identifiers the label covers, joined with ", ".</summary>
    public string PartId { get; set; } = string.Empty;

    /// <summary>The distinct source-row locations the label covers, joined with ", ".</summary>
    public string? Location { get; set; }

    public decimal PieceQuantity { get; set; }

    public int SourceRowCount { get; set; }

    public string LotNumbers { get; set; } = string.Empty;

    public string RowData { get; set; } = string.Empty;

    /// <summary>
    /// One printed line per record, newline separated; each record is
    /// <c>PartId|Quantity|PoNumber</c>.
    /// </summary>
    public string LineData { get; set; } = string.Empty;

    /// <summary>
    /// The printed lines read from <see cref="LineData"/>, or the pending label's own lines while it
    /// is being saved and printed.
    /// </summary>
    public IReadOnlyList<Model_MasterLabelLine> Lines { get; set; } =
        Array.Empty<Model_MasterLabelLine>();

    /// <summary>
    /// Human-readable package breakdown for the app's native master layout (for example
    /// <c>Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)</c>). Not part of the LabelView database contract.
    /// </summary>
    public string PackageSummary { get; set; } = string.Empty;

    public int LabelIndex { get; set; }

    public DateTime CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;
}
