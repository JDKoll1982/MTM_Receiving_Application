using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.RackLabel;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class LabelRackLabelTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void Create_ShouldUseASixByFourLandscapePage_WhenTheLocationIsGiven()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("DC-E1-10"),
            s_missingLogoPath
        );

        layout.Name.Should().Be("MTM Rack Label Ver. 1.1");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
        layout.Elements.Should().HaveCount(5);
    }

    [Fact]
    public void Create_ShouldDrawACode39BarcodeWithTheLocationAndLogo_WhenTheLocationIsGiven()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("dc-e1-10"),
            s_missingLogoPath
        );

        var barcode = layout.Elements.OfType<Model_LabelBarcodeElement>().Single();
        barcode.Name.Should().Be("Bar Code 1");
        barcode.Symbology.Should().Be(Enum_LabelBarcodeSymbology.Code39);
        barcode.Value.Should().Be("DC-E1-10");

        var body = layout.Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "LocationText");
        body.Text.Should().Be("DC-E1-10");

        var logo = layout.Elements.OfType<Model_LabelImageElement>().Single();
        logo.Name.Should().Be("Image1");
        logo.ImagePath.Should().Be(s_missingLogoPath);
    }

    [Fact]
    public void Create_ShouldPutTheSameUpArrowOnBothSides_WhenRackHeightIsOne()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("DC-E1-10"),
            s_missingLogoPath
        );

        var arrows = layout.Elements.OfType<Model_LabelTextElement>()
            .Where(element => element.Name is "Text1" or "Text2")
            .ToList();

        arrows.Should().HaveCount(2);
        arrows.Should().OnlyContain(element => element.Text == "\u2191");
    }

    [Fact]
    public void Create_ShouldPutDownArrowsOnBothSides_WhenRackHeightIsZero()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("DC-E0-10"),
            s_missingLogoPath
        );

        layout.Elements.OfType<Model_LabelTextElement>()
            .Where(element => element.Name is "Text1" or "Text2")
            .Should()
            .OnlyContain(element => element.Text == "\u2193");
    }

    [Fact]
    public void Create_ShouldLeaveTheArrowsEmpty_WhenRackHeightIsNeitherOneNorZero()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("DC-E2-10"),
            s_missingLogoPath
        );

        layout.Elements.OfType<Model_LabelTextElement>()
            .Where(element => element.Name is "Text1" or "Text2")
            .Should()
            .OnlyContain(element => element.Text == string.Empty);
    }

    [Fact]
    public void Create_ShouldInkTheBarcodeAndLocation_WhenTheLabelIsRendered()
    {
        var layout = Label_RackLabelTemplate.Create(
            new Model_RackLabelContent("DC-E1-10"),
            s_missingLogoPath
        );
        var barcode = layout.Elements.OfType<Model_LabelBarcodeElement>().Single();

        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);
        var scale = 100f / 25.4f;
        var dark = CountDarkPixels(
            bitmap,
            (int)(barcode.LeftMillimeters * scale),
            (int)(barcode.TopMillimeters * scale),
            (int)(barcode.RightMillimeters * scale),
            (int)(barcode.BottomMillimeters * scale)
        );

        dark.Should().BeGreaterThan(500, "the Code 39 bars must reach the sheet");
    }

    private static int CountDarkPixels(
        System.Drawing.Bitmap bitmap,
        int left,
        int top,
        int right,
        int bottom
    )
    {
        var count = 0;
        for (var y = top; y < bottom && y < bitmap.Height; y++)
        {
            for (var x = left; x < right && x < bitmap.Width; x++)
            {
                if (bitmap.GetPixel(x, y).R < 128)
                {
                    count++;
                }
            }
        }

        return count;
    }
}
