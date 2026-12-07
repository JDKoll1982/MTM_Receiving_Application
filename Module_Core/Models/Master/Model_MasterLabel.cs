using System;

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

    public string? PoNumber { get; set; }

    public string PartId { get; set; } = string.Empty;

    public string? Location { get; set; }

    public decimal PieceQuantity { get; set; }

    public int SourceRowCount { get; set; }

    public string LotNumbers { get; set; } = string.Empty;

    public string RowData { get; set; } = string.Empty;

    public int LabelIndex { get; set; }

    public DateTime CreatedAt { get; set; }

    public string CreatedBy { get; set; } = string.Empty;
}
