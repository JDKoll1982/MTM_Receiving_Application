namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>Text a label prints, with the style the design gave that control.</summary>
public sealed record Model_LabelTextElement : Model_LabelElement
{
    /// <summary>The finished text, already composed from the tag's data.</summary>
    public required string Text { get; init; }

    /// <summary>Face, size, weight and colour for this control.</summary>
    public required Model_LabelTextStyle Style { get; init; }
}

/// <summary>A filled rule, which is how the label draws its separators.</summary>
public sealed record Model_LabelLineElement : Model_LabelElement;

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

    /// <summary>The words under the circle, such as "Blue Circle".</summary>
    public string Caption { get; init; } = string.Empty;

    /// <summary>The underlined heading above the circle.</summary>
    public string Heading { get; init; } = "Lot Code";
}
