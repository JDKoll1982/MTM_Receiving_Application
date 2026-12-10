using System.Drawing;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// How a marking's shape is sized and placed inside its circle: the face's em, the scale that turns a
/// probe pixel into a millimetre on this circle, and the ink box the shape actually draws.
/// </summary>
/// <param name="EmMillimeters">The em the shape is drawn with, so its ink fills the circle as asked.</param>
/// <param name="MillimetersPerProbePixel">What one pixel of the glyph probe is worth on this circle.</param>
/// <param name="Ink">The shape's ink box, in probe pixels, measured from the point it is drawn from.</param>
public readonly record struct Model_LabelGlyphFit(
    float EmMillimeters,
    float MillimetersPerProbePixel,
    RectangleF Ink
);
