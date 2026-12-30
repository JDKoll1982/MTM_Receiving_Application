namespace MTM_Receiving_Application.Module_Core.Models.Master;

/// <summary>
/// One printed line of a master label: a part, the purchase order or reference it arrived on, and the
/// combined piece quantity of every source row that matches both.
/// </summary>
public sealed record Model_MasterLabelLine
{
    /// <summary>The part identifier the line prints.</summary>
    public required string PartId { get; init; }

    /// <summary>The purchase order or non-PO reference the line prints.</summary>
    public string PoNumber { get; init; } = string.Empty;

    /// <summary>The combined piece quantity of the source rows grouped on this line.</summary>
    public decimal PieceQuantity { get; init; }
}
