using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DieLocation;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class LabelDieLocationTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static Model_DieLocationLabel LabelOf(
        string location,
        params (string PartNumber, string DieNumber)[] dies
    ) =>
        new(location, dies.Select(die => new Model_DieLocationEntry(die.PartNumber, die.DieNumber)).ToList());

    private static Model_LabelLayout CreateLayout(Model_DieLocationLabel label) =>
        Label_DieLocationTemplate.Create(label, s_missingLogoPath);

    private static Model_LabelTextElement Text(Model_LabelLayout layout, string name) =>
        layout.Elements.OfType<Model_LabelTextElement>().Single(element => element.Name == name);

    private static Model_LabelLineElement Rule(Model_LabelLayout layout, string name) =>
        layout.Elements.OfType<Model_LabelLineElement>().Single(element => element.Name == name);

    [Fact]
    public void Create_ShouldUseASixByFourLandscapePage_WhenTheSingleDieIsGiven()
    {
        var layout = CreateLayout(LabelOf("R-H0-00", ("777395", "FGT0085-01")));

        layout.Name.Should().Be("MTM Die Location Label");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
    }

    [Fact]
    public void Create_ShouldPrintTheBannerPartDieAndLocation_WhenTheSingleDieIsGiven()
    {
        var layout = CreateLayout(LabelOf("r-h0-00", ("777395", "FGT0085-01")));

        Text(layout, "HeaderBannerText").Text.Should().Be("DIE LOCATION");
        Text(layout, "HeaderText").Text.Should().Be("777395");
        Text(layout, "DieNumberText").Text.Should().Be("FGT0085-01");
        Text(layout, "LocationText").Text.Should().Be("R-H0-00");
        layout.Elements.OfType<Model_LabelBarcodeElement>().Should().BeEmpty(
            "the operator asked for no barcodes on the die location label"
        );
    }

    [Fact]
    public void Create_ShouldDrawALargeDownArrowBox_WhenTheSingleDieLocationIsTierZero()
    {
        var layout = CreateLayout(LabelOf("R-H0-00", ("777395", "FGT0085-01")));

        var arrow = layout.Elements.OfType<Model_LabelArrowElement>()
            .Single(element => element.Name == "Arrow");
        arrow.PointsUp.Should().BeFalse();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Count(element => element.Name.StartsWith("ArrowBox"))
            .Should()
            .Be(4);
        Rule(layout, "ArrowBoxLeft").LeftMillimeters.Should().BeApproximately(101.3, 0.1);
        Rule(layout, "LowerRule").RightMillimeters.Should().BeApproximately(95.1, 0.1);
    }

    [Fact]
    public void Create_ShouldExtendLowerRuleAndOmitArrowBox_WhenTheSingleDieLocationHasNoArrow()
    {
        var layout = CreateLayout(LabelOf("R-H2-00", ("777395", "FGT0085-01")));

        layout.Elements.OfType<Model_LabelArrowElement>().Should().BeEmpty();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Should()
            .NotContain(element => element.Name.StartsWith("ArrowBox"));
        Rule(layout, "LowerRule").RightMillimeters.Should().Be(145.7);
        Text(layout, "LocationText").RightMillimeters.Should().Be(145.7);
    }

    [Fact]
    public void Create_ShouldStackTwoDiesInOneFullWidthColumn_WhenTwoDiesShareALocation()
    {
        var layout = CreateLayout(
            LabelOf("R-H0-00", ("777395", "FGT0085-01"), ("812404", "FGT0142-01"))
        );

        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Should()
            .NotContain(element => element.Name == "GridColumnDivider");
        Rule(layout, "GridRowDivider").RightMillimeters.Should().Be(145.7);
        Text(layout, "Die1Caption").Text.Should().Be("PART / DIE 1:");
        Text(layout, "Die2Caption").Text.Should().Be("PART / DIE 2:");
        Text(layout, "HeaderText").Text.Should().Be("777395");
        Text(layout, "HeaderText2").Text.Should().Be("812404");
        Text(layout, "Die1Caption").LeftMillimeters.Should().BeApproximately(
            Text(layout, "Die2Caption").LeftMillimeters,
            0.01
        );
        Text(layout, "Die2Caption").TopMillimeters.Should().BeGreaterThan(
            Text(layout, "Die1Caption").TopMillimeters
        );
    }

    [Fact]
    public void Create_ShouldPutTheFirstTwoDiesOnTopAndTheThirdAcrossTheBottomRow_WhenThreeDiesShareALocation()
    {
        var layout = CreateLayout(
            LabelOf(
                "R-H0-00",
                ("777395", "FGT0085-01"),
                ("812404", "FGT0142-01"),
                ("649118", "FGT0219-02")
            )
        );

        Rule(layout, "GridColumnDivider").BottomMillimeters.Should().BeApproximately(52.3, 0.1);
        Rule(layout, "GridRowDivider").RightMillimeters.Should().Be(145.7);
        Text(layout, "Die1Caption").LeftMillimeters.Should().BeLessThan(76.5);
        Text(layout, "Die2Caption").LeftMillimeters.Should().BeGreaterThan(76.5);
        Text(layout, "Die2Caption").TopMillimeters.Should().BeApproximately(
            Text(layout, "Die1Caption").TopMillimeters,
            0.01
        );
        Text(layout, "Die3Caption").LeftMillimeters.Should().BeLessThan(76.5);
        Text(layout, "Die3Caption").TopMillimeters.Should().BeGreaterThan(
            Text(layout, "Die1Caption").TopMillimeters
        );
        Text(layout, "Die3Caption").RightMillimeters.Should().BeGreaterThan(140.0);
        Text(layout, "HeaderText3").Text.Should().Be("649118");
    }

    [Fact]
    public void Create_ShouldPlaceFourDiesInATwoByTwoGrid_WhenFourDiesShareALocation()
    {
        var layout = CreateLayout(
            LabelOf(
                "R-H0-00",
                ("777395", "FGT0085-01"),
                ("812404", "FGT0142-01"),
                ("649118", "FGT0219-02"),
                ("903571", "FGT0304-01")
            )
        );

        Text(layout, "Die1Caption").LeftMillimeters.Should().BeLessThan(76.5);
        Text(layout, "Die1Caption").TopMillimeters.Should().BeLessThan(52.0);
        Text(layout, "Die2Caption").LeftMillimeters.Should().BeGreaterThan(76.5);
        Text(layout, "Die2Caption").TopMillimeters.Should().BeLessThan(52.0);
        Text(layout, "Die3Caption").LeftMillimeters.Should().BeLessThan(76.5);
        Text(layout, "Die3Caption").TopMillimeters.Should().BeGreaterThan(52.0);
        Text(layout, "Die4Caption").LeftMillimeters.Should().BeGreaterThan(76.5);
        Text(layout, "Die4Caption").TopMillimeters.Should().BeGreaterThan(52.0);
        Text(layout, "HeaderText4").Text.Should().Be("903571");
        Rule(layout, "GridRowDivider").RightMillimeters.Should().Be(145.7);
    }

    [Fact]
    public void Create_ShouldUseTheCompactBottomArrowBox_WhenTheMultiDieLocationIsTierZero()
    {
        var layout = CreateLayout(
            LabelOf("R-H0-00", ("777395", "FGT0085-01"), ("812404", "FGT0142-01"))
        );

        var arrow = layout.Elements.OfType<Model_LabelArrowElement>()
            .Single(element => element.Name == "Arrow");
        arrow.PointsUp.Should().BeFalse();
        Rule(layout, "ArrowBoxLeft").LeftMillimeters.Should().BeApproximately(126.3, 0.1);
        Rule(layout, "ArrowBoxTop").TopMillimeters.Should().BeApproximately(77.9, 0.1);
        Rule(layout, "ArrowBoxBottom").BottomMillimeters.Should().BeApproximately(97.1, 0.1);
    }

    [Fact]
    public void Create_ShouldPutAnUpArrowOnTheMultiDieLabel_WhenTheLocationTierIsOne()
    {
        var layout = CreateLayout(
            LabelOf("R-H1-01", ("777395", "FGT0085-01"), ("812404", "FGT0142-01"))
        );

        layout.Elements
            .OfType<Model_LabelArrowElement>()
            .Single(element => element.Name == "Arrow")
            .PointsUp.Should()
            .BeTrue();
    }

    [Fact]
    public void Create_ShouldOmitTheArrowBox_WhenTheMultiDieLocationHasNoArrow()
    {
        var layout = CreateLayout(
            LabelOf("R-H2-00", ("777395", "FGT0085-01"), ("812404", "FGT0142-01"))
        );

        layout.Elements.OfType<Model_LabelArrowElement>().Should().BeEmpty();
        layout.Elements
            .OfType<Model_LabelLineElement>()
            .Should()
            .NotContain(element => element.Name.StartsWith("ArrowBox"));
        Text(layout, "LocationText").RightMillimeters.Should().Be(145.7);
    }

    [Fact]
    public void Create_ShouldRefuseMoreThanFourDies_WhenFiveDiesAreGiven()
    {
        var label = LabelOf(
            "R-H0-00",
            ("1", "FGT0002-01"),
            ("2", "FGT0002-01"),
            ("3", "FGT0002-01"),
            ("4", "FGT0002-01"),
            ("5", "FGT0002-01")
        );

        var act = () => Label_DieLocationTemplate.Create(label, s_missingLogoPath);

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Create_ShouldRefuseNoDies_WhenTheDieListIsEmpty()
    {
        var label = new Model_DieLocationLabel("R-H0-00", (Model_DieLocationEntry[])[]);

        var act = () => Label_DieLocationTemplate.Create(label, s_missingLogoPath);

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_ShouldInkTheBannerAndArrowBox_WhenTheLabelIsRendered()
    {
        var layout = CreateLayout(LabelOf("R-H0-00", ("777395", "FGT0085-01")));

        using var bitmap = Helper_LabelPageRenderer.Render(layout, 100f);
        var scale = 100f / 25.4f;

        CountDarkPixels(bitmap, (int)(60 * scale), (int)(8 * scale), (int)(145 * scale), (int)(24 * scale))
            .Should()
            .BeGreaterThan(1500, "the DIE LOCATION banner is printed as a black block");
        CountDarkPixels(bitmap, (int)(100 * scale), (int)(52 * scale), (int)(146 * scale), (int)(97 * scale))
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
