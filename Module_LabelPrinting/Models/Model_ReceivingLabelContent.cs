using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// Everything the receiving label prints for one tag, already reduced to the values the label's own
/// query columns carry.
/// </summary>
/// <remarks>
/// The fields mirror the <c>receiving_label_data</c> columns the label reads, so a tag printed here
/// carries the same values as one printed from the queued row: the quantity is the rounded whole
/// number, the transaction date is the receipt's date, and the vendor is the PO vendor.
/// </remarks>
public sealed record Model_ReceivingLabelContent
{
    /// <summary>The part number printed on the Standard ID line.</summary>
    public required string PartId { get; init; }

    /// <summary>The part description printed after "Description:".</summary>
    public string PartDescription { get; init; } = string.Empty;

    /// <summary>The part type, which only changes the tag's title when the label uses a custom one.</summary>
    public string PartType { get; init; } = string.Empty;

    /// <summary>
    /// True when the part is on the welded-coil list, so the tag prints the weld graphic in its right
    /// gutter instead of the company logo, with the words "Requires Welding" and an empty tick box beneath it.
    /// </summary>
    public bool RequiresWeld { get; init; }

    /// <summary>The whole number printed on the Quantity / Weight line.</summary>
    public int Quantity { get; init; }

    /// <summary>Unit of measure printed beside the quantities.</summary>
    public string UnitOfMeasure { get; init; } = "EA";

    /// <summary>The employee who received the load.</summary>
    public int EmployeeNumber { get; init; }

    /// <summary>The date the load was received, printed as the label's created-on date.</summary>
    public DateTime TransactionDate { get; init; }

    /// <summary>The location the load was put away to.</summary>
    public string InitialLocation { get; init; } = string.Empty;

    /// <summary>The header the operator's own variable prints under, when one was set.</summary>
    public string? UserSetVariableLabel { get; init; }

    /// <summary>The operator's own variable value, which replaces the location line when set.</summary>
    public string? UserSetVariable { get; init; }

    /// <summary>How many packages the load was split into.</summary>
    public int PackagesPerLoad { get; init; }

    /// <summary>The package type's name, which is the word printed before the package count.</summary>
    public string PackageTypeName { get; init; } = "Skid";

    /// <summary>The quantity of each package, printed when the load has more than one.</summary>
    public decimal WeightPerPackage { get; init; }

    /// <summary>The PO's vendor, printed on the Vendor line.</summary>
    public string? VendorName { get; init; }

    /// <summary>The PO number as the label prints it.</summary>
    public string? PoNumber { get; init; }

    /// <summary>The heat or lot number printed on the Lot Number line.</summary>
    public string HeatLotNumber { get; init; } = string.Empty;

    /// <summary>True when the tag is a reprint rather than the original.</summary>
    public bool IsReprint { get; init; }

    /// <summary>This tag's position among the tags for the same part.</summary>
    public int SkidSequence { get; init; }

    /// <summary>How many tags the same part produced.</summary>
    public int SkidTotal { get; init; }

    /// <summary>The scrap type printed after "Scrap Type:"; empty when nothing is known for the part.</summary>
    public string ScrapType { get; init; } = string.Empty;

    /// <summary>
    /// The shape glyph the lot's marking draws, as stored against the lot, or empty when this tag needs
    /// no marking. The glyph itself is the persisted value, so a lot marked today prints the same shape.
    /// </summary>
    public string LotMarkGlyph { get; init; } = string.Empty;

    /// <summary>The palette colour the marking's circle is filled with.</summary>
    public System.Drawing.Color LotMarkFillColor { get; init; } = System.Drawing.Color.Gray;

    /// <summary>The caption written under the circle, such as "Blue Circle".</summary>
    public string LotMarkCaption { get; init; } = string.Empty;

    /// <summary>
    /// True when this tag carries a lot marking. A marking with no shape is not one: a circle with
    /// nothing in it says less than the blank tag already does.
    /// </summary>
    public bool HasLotMark => !string.IsNullOrWhiteSpace(LotMarkGlyph);
}
