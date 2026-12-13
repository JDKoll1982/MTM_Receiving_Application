using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// The dashed rule a cut line is drawn with. Its frame describes the box the line belongs to, and the line
/// runs through the middle of that frame: computing both ends from the frame's centre drew a zero-length line,
/// so a card sheet came out of the printer with no cut guides on it at all.
/// </summary>
public sealed class Helper_LabelPageRendererCutLineTests
{
    private const double DotsPerMillimeter = 150d / 25.4d;

    /// <summary>A cut line is a fraction of a millimetre wide, so it lands on a few rows and partly grey.</summary>
    private const int Band = 3;

    private const int Inked = 200;

    [Fact]
    public void Render_ShouldDrawADashedRuleAcrossTheFrame_WhenTheRuleIsACutLine()
    {
        using var bitmap = Render(
            new Model_LabelLineElement
            {
                Name = "Cut",
                LeftMillimeters = 10,
                TopMillimeters = 50,
                RightMillimeters = 90,
                BottomMillimeters = 50.15,
                IsDashed = true,
            }
        );

        var inked = CountAcross(bitmap, 50.075, 10, 90);

        inked.Should().BeGreaterThan(Inkable("a dashed rule marks a good part of its frame"));
    }

    [Fact]
    public void Render_ShouldDrawAnUprightRuleDownTheFrame_WhenTheCutLineStandsUp()
    {
        using var bitmap = Render(
            new Model_LabelLineElement
            {
                Name = "Cut",
                LeftMillimeters = 50,
                TopMillimeters = 10,
                RightMillimeters = 50.15,
                BottomMillimeters = 90,
                IsDashed = true,
            }
        );

        var inked = CountDown(bitmap, 50.075, 10, 90);

        inked.Should().BeGreaterThan(Inkable("a dashed rule marks a good part of its frame"));
    }

    /// <summary>Four fifths of a millimetre of line over a frame of eighty: enough to prove it was drawn.</summary>
    private static int Inkable(string because) => (int)(80 * DotsPerMillimeter / 4);

    private static Bitmap Render(Model_LabelLineElement rule) =>
        Helper_LabelPageRenderer.Render(
            new Model_LabelLayout("Cut", new Model_LabelPage(100, 100), (Model_LabelElement[])[rule]),
            150f
        );

    private static int CountAcross(Bitmap bitmap, double yMillimeters, double from, double to)
    {
        var row = (int)(yMillimeters * DotsPerMillimeter);
        var count = 0;

        for (var x = (int)(from * DotsPerMillimeter); x < (int)(to * DotsPerMillimeter); x++)
        {
            if (InkedWithin(bitmap, x, row, horizontal: false))
            {
                count++;
            }
        }

        return count;
    }

    private static int CountDown(Bitmap bitmap, double xMillimeters, double from, double to)
    {
        var column = (int)(xMillimeters * DotsPerMillimeter);
        var count = 0;

        for (var y = (int)(from * DotsPerMillimeter); y < (int)(to * DotsPerMillimeter); y++)
        {
            if (InkedWithin(bitmap, column, y, horizontal: true))
            {
                count++;
            }
        }

        return count;
    }

    /// <summary>
    /// Whether the line marked this place, allowing for a rule thinner than a pixel and the antialiasing that
    /// spreads it over the neighbouring rows or columns.
    /// </summary>
    private static bool InkedWithin(Bitmap bitmap, int x, int y, bool horizontal)
    {
        for (var offset = -Band; offset <= Band; offset++)
        {
            var pixel = horizontal
                ? bitmap.GetPixel(x + offset, y)
                : bitmap.GetPixel(x, y + offset);

            if (pixel.R < Inked)
            {
                return true;
            }
        }

        return false;
    }
}