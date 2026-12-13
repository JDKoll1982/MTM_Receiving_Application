using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// The shape inside a marking's circle. It is sized and centred by the ink the glyph actually draws, because
/// sizing it by the font's em box left it about two thirds of the width it was meant to be and nudged it off
/// the middle of the ring.
/// </summary>
public sealed class Helper_LabelPageRendererLotMarkGlyphTests
{
    private const double DotsPerMillimeter = 150d / 25.4d;

    private const double CircleDiameterMillimeters = 40d;

    private const double CircleCentreMillimeters = 50d;

    /// <summary>Clear of the ring at the circle's edge, which is ink of its own.</summary>
    private const double InsideTheRing = 1.5d;

    [Fact]
    public void Render_ShouldFillSixTenthsOfTheCircleWithTheShape_WhenTheShapeIsAFilledSquare()
    {
        using var bitmap = RenderSquare();

        var run = DarkRunThroughCentre(bitmap);

        run.Length.Should().BeApproximately(CircleDiameterMillimeters * 0.60, 2d);
    }

    [Fact]
    public void Render_ShouldCentreTheShapeOnTheCircle_WhenTheShapeIsAFilledSquare()
    {
        using var bitmap = RenderSquare();

        var run = DarkRunThroughCentre(bitmap);

        run.Centre.Should().BeApproximately(CircleCentreMillimeters, 1.5d);
    }

    [Fact]
    public void Fit_ShouldSizeTheShapeByItsInk_WhenTheShapeIsAFilledSquare()
    {
        var fit = Helper_LabelGlyphInk.Fit("■", (float)CircleDiameterMillimeters, 0.60f);

        fit.Should().NotBeNull();

        var inkMillimeters = fit!.Value.Ink.Height * fit.Value.MillimetersPerProbePixel;

        inkMillimeters.Should().BeApproximately((float)(CircleDiameterMillimeters * 0.60), 0.01f);
    }

    private static Bitmap RenderSquare() =>
        Helper_LabelPageRenderer.Render(
            new Model_LabelLayout(
                "Shape",
                new Model_LabelPage(100, 100),
                (Model_LabelElement[])[
                    new Model_LabelLotMarkElement
                    {
                        Name = "Mark",
                        LeftMillimeters = CircleCentreMillimeters - (CircleDiameterMillimeters / 2d),
                        TopMillimeters = CircleCentreMillimeters - (CircleDiameterMillimeters / 2d),
                        RightMillimeters = CircleCentreMillimeters + (CircleDiameterMillimeters / 2d),
                        BottomMillimeters = CircleCentreMillimeters + (CircleDiameterMillimeters / 2d),
                        CentreXMillimeters = CircleCentreMillimeters,
                        CentreYMillimeters = CircleCentreMillimeters,
                        DiameterMillimeters = CircleDiameterMillimeters,
                        Glyph = "■",
                        FillColor = Color.White,
                        Caption = string.Empty,
                        Heading = string.Empty,
                    },
                ]
            ),
            150f
        );

    /// <summary>
    /// The longest dark run on the row through the circle's centre, which is the shape itself rather than the
    /// ring: the scan starts inside the ring so a stroke a fraction of a millimetre wide cannot be mistaken for
    /// the shape.
    /// </summary>
    private static (double Length, double Centre) DarkRunThroughCentre(Bitmap bitmap)
    {
        var row = (int)(CircleCentreMillimeters * DotsPerMillimeter);
        var from = (int)((CircleCentreMillimeters - (CircleDiameterMillimeters / 2d) + InsideTheRing) * DotsPerMillimeter);
        var to = (int)((CircleCentreMillimeters + (CircleDiameterMillimeters / 2d) - InsideTheRing) * DotsPerMillimeter);

        var longest = 0;
        var longestStart = 0;
        var runStart = -1;

        for (var x = from; x <= to; x++)
        {
            var isInk = x <= to && bitmap.GetPixel(x, row).R < 128;

            if (isInk && runStart < 0)
            {
                runStart = x;
            }

            if (!isInk && runStart >= 0)
            {
                if (x - runStart > longest)
                {
                    longest = x - runStart;
                    longestStart = runStart;
                }

                runStart = -1;
            }
        }

        return longest == 0
            ? (0d, 0d)
            : (longest / DotsPerMillimeter, (longestStart + (longest / 2d)) / DotsPerMillimeter);
    }
}