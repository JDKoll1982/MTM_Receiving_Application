using System.Drawing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// How one label element's text is set: face, size, weight, slant, underline and colour.
/// </summary>
/// <remarks>
/// The size is a <see cref="CapHeightMillimeters"/> rather than a point size because that is what the
/// design was measured in: the label's own preview gives the height of a capital letter for each
/// control, and the renderer converts it to an em size using the face's cap ratio. Recording the
/// measurement keeps the number traceable to the label instead of an opaque point value.
/// </remarks>
public sealed record Model_LabelTextStyle
{
    /// <summary>The face the label's shared font prototype declares.</summary>
    public string FontFamily { get; init; } = "Arial";

    /// <summary>Height of a capital letter, measured from the label's own preview.</summary>
    public double CapHeightMillimeters { get; init; }

    /// <summary>The face is heavier than regular.</summary>
    public bool Bold { get; init; }

    /// <summary>The face is slanted.</summary>
    public bool Italic { get; init; }

    /// <summary>The text carries an underline.</summary>
    public bool Underlined { get; init; }

    /// <summary>The colour the control prints in.</summary>
    public Color Colour { get; init; } = Color.Black;

    /// <summary>Where the text sits inside its frame.</summary>
    public Enum_LabelAlignment Alignment { get; init; } = Enum_LabelAlignment.Left;
}
