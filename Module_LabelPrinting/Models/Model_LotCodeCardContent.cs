using System.Drawing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One cut-out lot code card: the part it names, the lot it belongs to, and the marking the lot carries.
/// </summary>
/// <remarks>
/// A card is not a tag. It carries no quantity and no vendor, because its job is to say which lot the
/// material in front of the handler is, so the coloured marking can be recognised without reading a tag
/// that may already be hidden. <see cref="Model_LotCodeCardContent"/> is also the shape a caller passes
/// one per printed sheet: a sheet repeats its card across the page.
/// </remarks>
public sealed record Model_LotCodeCardContent
{
    /// <summary>The part number printed across the top of the card, one or more parts joined for the lot.</summary>
    public required string PartId { get; init; }

    /// <summary>The heat or lot number printed along the bottom of the card.</summary>
    public string LotNumber { get; init; } = string.Empty;

    /// <summary>
    /// The shape glyph the lot's marking draws, as stored against the lot. Empty when the lot has no
    /// marking yet, in which case the card prints the part and the lot and leaves the circle off.
    /// </summary>
    public string LotMarkGlyph { get; init; } = string.Empty;

    /// <summary>The palette colour the marking's circle is filled with.</summary>
    public Color LotMarkFillColor { get; init; } = Color.Gray;

    /// <summary>The words written under the circle, such as "Blue Circle".</summary>
    public string LotMarkCaption { get; init; } = string.Empty;

    /// <summary>True when this lot has a marking to draw, so the card carries a circle.</summary>
    public bool HasLotMark => !string.IsNullOrWhiteSpace(LotMarkGlyph);
}
