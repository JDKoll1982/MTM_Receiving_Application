namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>Text a label prints, with the style the design gave that control.</summary>
public sealed record Model_LabelTextElement : Model_LabelElement
{
    /// <summary>The finished text, already composed from the tag's data.</summary>
    public required string Text { get; init; }

    /// <summary>Face, size, weight and colour for this control.</summary>
    public required Model_LabelTextStyle Style { get; init; }

    /// <summary>
    /// The colour of the box the design draws around this control, or <c>null</c> when it draws none.
    /// </summary>
    /// <remarks>
    /// The label file carries borders that its decoder does not expose, so a border here is a template's
    /// decision with the design's own rendering cited as its evidence, not a value read from the file.
    /// </remarks>
    public System.Drawing.Color? BorderColour { get; init; }

    /// <summary>How thick that box is drawn.</summary>
    public double BorderWidthMillimeters { get; init; }
}

/// <summary>A solid block arrow drawn inside its frame, used by the home location label.</summary>
public sealed record Model_LabelArrowElement : Model_LabelElement
{
    /// <summary>True when the arrow points up; false when it points down.</summary>
    public required bool PointsUp { get; init; }
}

/// <summary>A filled rule, which is how the label draws its separators.</summary>
public sealed record Model_LabelLineElement : Model_LabelElement
{
    /// <summary>
    /// True when the rule is drawn as a dashed line rather than filled solid. A cut line is a guide for a
    /// pair of scissors or a knife, so it is dashed on the lot code card sheet and solid everywhere else.
    /// </summary>
    public bool IsDashed { get; init; }
}

/// <summary>A graphic placed into its frame, such as the company logo.</summary>
public sealed record Model_LabelImageElement : Model_LabelElement
{
    /// <summary>Absolute path of the image to draw.</summary>
    public required string ImagePath { get; init; }
}

/// <summary>A bar code drawn across its frame from the value it encodes.</summary>
public sealed record Model_LabelBarcodeElement : Model_LabelElement
{
    /// <summary>The value the bars encode.</summary>
    public required string Value { get; init; }

    /// <summary>The symbology the bars are drawn in.</summary>
    public required Enum_LabelBarcodeSymbology Symbology { get; init; }
}

/// <summary>
/// The lot's marking: a filled circle with a shape in it, a caption underneath and an underlined
/// heading above, drawn in the free gutter the tag's own artwork leaves.
/// </summary>
/// <remarks>
/// This is the same marking the separate overlay pass used to add to an already printed tag. It is an
/// element of the label now, so a tag comes off the printer complete and never needs a second pass.
/// </remarks>
public sealed record Model_LabelLotMarkElement : Model_LabelElement
{
    /// <summary>The circle's centre, across from the sheet's left edge.</summary>
    public required double CentreXMillimeters { get; init; }

    /// <summary>The circle's centre, down from the sheet's top edge.</summary>
    public required double CentreYMillimeters { get; init; }

    /// <summary>The circle's diameter.</summary>
    public required double DiameterMillimeters { get; init; }

    /// <summary>The shape drawn in the circle, as the lot stored it.</summary>
    public required string Glyph { get; init; }

    /// <summary>The colour the circle is filled with.</summary>
    public required System.Drawing.Color FillColor { get; init; }

    /// <summary>
    /// The words under the circle, such as "Blue Circle".
    /// </summary>
    public string Caption { get; init; } = string.Empty;

    /// <summary>
    /// The caption's cap height, or <c>null</c> to size it from the circle as a tag does.
    /// </summary>
    /// <remarks>
    /// A cut-out card is smaller than a tag's marking, so its caption has to be smaller than the fraction of
    /// the circle a tag gives it; without this the words under the shape came out nearly as tall as the part
    /// number above it.
    /// </remarks>
    public double? CaptionCapHeightMillimeters { get; init; }

    /// <summary>The underlined heading above the circle.</summary>
    public string Heading { get; init; } = "Lot Code";
}
