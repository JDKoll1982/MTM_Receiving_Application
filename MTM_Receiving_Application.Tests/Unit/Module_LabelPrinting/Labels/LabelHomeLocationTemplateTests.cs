using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.HomeLocation;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class LabelHomeLocationTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static Model_LabelLayout CreateLayout(string partNumber, string location) =>
        Label_HomeLocationTemplate.Create(
            new Model_HomeLocationContent(partNumber, location),
            s_missingLogoPath
        );

    [Fact]
    public void Create_ShouldUseASixByFourLandscapePage_WhenTheContentIsGiven()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "V-N0-19");

        layout.Name.Should().Be("MTM Home Location Label");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
    }

    [Fact]
    public void Create_ShouldPrintTheBannerPartNumberLocationAndLogo_WhenTheContentIsGiven()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "v-n0-19");

        var banner = layout.Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "HomeLocationBannerText");
        banner.Text.Should().Be("HOME LOCATION");

        var partNumber = layout.Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "HeaderText");
        partNumber.Text.Should().Be("K 49 x 20 Skids");

        var location = layout.Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "LocationText");
        location.Text.Should().Be("V-N0-19");

        var logo = layout.Elements.OfType<Model_LabelImageElement>().Single();
        logo.Name.Should().Be("Image1");
        logo.ImagePath.Should().Be(s_missingLogoPath);

        layout.Elements.OfType<Model_LabelBarcodeElement>().Should().BeEmpty(
            "the operator asked for no barcodes on the home location label"
        );
    }

    [Fact]
    public void Create_ShouldDrawADownArrowInItsBox_WhenRackHeightIsZero()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "V-N0-19");

        var arrow = layout.Elements.OfType<Model_LabelArrowElement>()
            .Single(element => element.Name == "Arrow");
        arrow.PointsUp.Should().BeFalse();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Count(element => element.Name.StartsWith("ArrowBox"))
            .Should()
            .Be(4);
    }

    [Fact]
    public void Create_ShouldDrawAnUpArrowInItsBox_WhenRackHeightIsOne()
    {
        var layout = CreateLayout("MTM-40892-B", "DC-E1-10");

        var arrow = layout.Elements.OfType<Model_LabelArrowElement>()
            .Single(element => element.Name == "Arrow");
        arrow.PointsUp.Should().BeTrue();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Count(element => element.Name.StartsWith("ArrowBox"))
            .Should()
            .Be(4);
    }

    [Fact]
    public void Create_ShouldOmitTheArrowAndItsBox_WhenRackHeightIsNeitherOneNorZero()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "V-N2-19");

        layout.Elements.OfType<Model_LabelArrowElement>().Should().BeEmpty();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Should()
            .NotContain(element => element.Name.StartsWith("ArrowBox"));
    }

    [Fact]
    public void Create_ShouldGiveTheWholeWidthToTheLocation_WhenThereIsNoArrow()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "V-N2-19");

        var divider = layout.Elements.OfType<Model_LabelLineElement>()
            .Single(element => element.Name == "Rule2");
        divider.RightMillimeters.Should().Be(144.7);
    }

    [Fact]
    public void Create_ShouldInkTheBannerArrowAndLocation_WhenTheLabelIsRendered()
    {
        var layout = CreateLayout("K 49 x 20 Skids", "V-N0-19");

        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);
        var scale = 100f / 25.4f;

        CountDarkPixels(bitmap, (int)(60 * scale), (int)(8 * scale), (int)(145 * scale), (int)(24 * scale))
            .Should()
            .BeGreaterThan(1500, "the HOME LOCATION banner is printed as a black block");
        CountDarkPixels(bitmap, (int)(102 * scale), (int)(53 * scale), (int)(145 * scale), (int)(97 * scale))
            .Should()
            .BeGreaterThan(3000, "the arrow box and arrow must reach the sheet");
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
