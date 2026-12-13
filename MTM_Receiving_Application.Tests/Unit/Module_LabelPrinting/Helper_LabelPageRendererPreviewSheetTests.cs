using System.Drawing;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// The sheet the print preview draws. A preview page is drawn on a bitmap the size of the sheet instead of
/// being recorded as a metafile, because recording costs about two hundred milliseconds a page whatever it
/// holds; the page must still be the sheet's size and the label must still sit where the printer puts it.
/// </summary>
public sealed class Helper_LabelPageRendererPreviewSheetTests
{
    private const float DotsPerInch = 150f;

    private const double DotsPerMillimeter = DotsPerInch / 25.4d;

    private static readonly Color s_ink = Color.Black;

    [Fact]
    public void RenderFitted_ShouldMatchTheSheetsPixelSize_WhenTheSheetIsTheSixByFourTag()
    {
        using var sheet = Helper_LabelPageRenderer.RenderFitted(
            Layout(100, 50),
            new SizeF(152.4f, 101.6f),
            new RectangleF(0f, 0f, 152.4f, 101.6f),
            DotsPerInch
        );

        sheet.Width.Should().Be(900);
        sheet.Height.Should().Be(600);
    }

    [Fact]
    public void RenderFitted_ShouldPlaceTheLabelInThePrintableArea_WhenTheSheetHasMargins()
    {
        var printable = new RectangleF(20f, 20f, 100f, 50f);

        using var sheet = Helper_LabelPageRenderer.RenderFitted(
            Layout(100, 50),
            new SizeF(200f, 150f),
            printable,
            DotsPerInch
        );

        HasInk(sheet, printable).Should().BeTrue("the label is drawn in the area the printer marks");
        HasInk(sheet, new RectangleF(0f, 0f, 19f, 19f))
            .Should()
            .BeFalse("the top-left corner is an unprintable margin, not part of the label");
    }

    [Fact]
    public void RenderFitted_ShouldShrinkTheLabelIntoTheArea_WhenTheLabelIsLargerThanThePrinterCanMark()
    {
        var printable = new RectangleF(10f, 10f, 100f, 50f);

        using var sheet = Helper_LabelPageRenderer.RenderFitted(
            Layout(200, 100),
            new SizeF(200f, 150f),
            printable,
            DotsPerInch
        );

        HasInk(sheet, printable).Should().BeTrue("the label is fitted into the area");
        HasInk(sheet, new RectangleF(printable.Right + 1f, 0f, 89f, 150f))
            .Should()
            .BeFalse("the label is shrunk rather than run off the edge of the area");
    }

    /// <summary>A label whose whole face is one bordered frame, so any ink at all proves where it landed.</summary>
    private static Model_LabelLayout Layout(double widthMillimeters, double heightMillimeters) =>
        new(
            "Sheet",
            new Model_LabelPage(200, 150),
            (Model_LabelElement[])[
                new Model_LabelTextElement
                {
                    Name = "Face",
                    Text = string.Empty,
                    LeftMillimeters = 0,
                    TopMillimeters = 0,
                    RightMillimeters = widthMillimeters,
                    BottomMillimeters = heightMillimeters,
                    BorderColour = s_ink,
                    BorderWidthMillimeters = 0.4,
                    Style = new Model_LabelTextStyle { CapHeightMillimeters = 3 },
                },
            ]
        );

    private static bool HasInk(Bitmap sheet, RectangleF areaMillimeters)
    {
        var left = Math.Max(0, (int)Math.Floor(areaMillimeters.Left * DotsPerMillimeter));
        var top = Math.Max(0, (int)Math.Floor(areaMillimeters.Top * DotsPerMillimeter));
        var right = Math.Min(sheet.Width, (int)Math.Ceiling(areaMillimeters.Right * DotsPerMillimeter));
        var bottom = Math.Min(sheet.Height, (int)Math.Ceiling(areaMillimeters.Bottom * DotsPerMillimeter));

        for (var y = top; y < bottom; y++)
        {
            for (var x = left; x < right; x++)
            {
                if (sheet.GetPixel(x, y).ToArgb() != Color.White.ToArgb())
                {
                    return true;
                }
            }
        }

        return false;
    }
}

