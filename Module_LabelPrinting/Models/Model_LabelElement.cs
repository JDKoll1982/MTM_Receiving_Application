namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One control on a label, positioned the way the label file positions it: a frame in millimetres
/// measured from the sheet's top-left corner.
/// </summary>
public abstract record Model_LabelElement
{
    /// <summary>The control's name in the label file, so a print can be traced back to the design.</summary>
    public required string Name { get; init; }

    /// <summary>Left edge of the control's frame, in millimetres from the sheet's left edge.</summary>
    public required double LeftMillimeters { get; init; }

    /// <summary>Top edge of the control's frame, in millimetres from the sheet's top edge.</summary>
    public required double TopMillimeters { get; init; }

    /// <summary>Right edge of the control's frame.</summary>
    public required double RightMillimeters { get; init; }

    /// <summary>Bottom edge of the control's frame.</summary>
    public required double BottomMillimeters { get; init; }

    /// <summary>Frame width, which is what "fit to frame" measures the text against.</summary>
    public double WidthMillimeters => RightMillimeters - LeftMillimeters;

    /// <summary>Frame height.</summary>
    public double HeightMillimeters => BottomMillimeters - TopMillimeters;

    /// <summary>
    /// How far the control is turned, in degrees, exactly as the label file records it. Zero for every
    /// control that is not turned, which is most of them.
    /// </summary>
    /// <remarks>
    /// The label file counts <b>counter-clockwise</b>. GDI+ counts clockwise because its y axis grows
    /// downwards, so the renderer negates the angle before turning the drawing box. Do not "correct" that
    /// negation: removing it flips every turned control over.
    /// </remarks>
    public double RotationDegrees { get; init; }
}
