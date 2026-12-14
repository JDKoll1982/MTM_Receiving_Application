using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.DunnageMini;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The miniature dunnage tag against its decoded definition: the 6 x 4 inch sheet, every control's own
/// frame, the shared contents and status rules, and what the tag does not carry (FR-020, FR-021, FR-035,
/// FR-074).
/// </summary>
/// <remarks>
/// The contents lines and the two status lines are the same rules the full dunnage tag uses, because the two
/// labels bind the same expressions. What is asserted here is that this tag places them on its own frames and
/// that it prints nothing the full tag prints elsewhere: the two off-sheet status controls the label file
/// still carries at 150 mm down a 101.6 mm sheet are not drawn.
/// </remarks>
public sealed class LabelDunnageMiniTemplateTests
{
    private static readonly string s_missingLogoPath = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void Create_ShouldProduceTheSixByFourInchSheet_WhenTheSampleIsBuilt()
    {
        var layout = Label_DunnageMiniTemplate.Create(Sample(), s_missingLogoPath);

        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
        layout.Page.WidthMillimeters.Should().BeGreaterThan(layout.Page.HeightMillimeters);
    }

    [Theory]
    [InlineData("Image2", 3.2, 5.08, 27.58, 17.78)]
    [InlineData("Image1", 125.12, 5.08, 149.5, 17.78)]
    [InlineData("HeaderText", 27.58, 2.54, 125.12, 20.32)]
    [InlineData("Dunnage Specs Textbox", 0.0, 23.37, 152.4, 30.48)]
    [InlineData("UDC1 Textbox", 6.35, 33.12, 149.5, 41.35)]
    [InlineData("ODC2 Textbox", 6.35, 43.66, 149.5, 51.89)]
    [InlineData("ODC3 Textbox", 6.35, 54.2, 149.5, 62.43)]
    [InlineData("ODC4 Textbox", 6.35, 64.77, 149.5, 73.0)]
    [InlineData("Text4", 0.0, 74.57, 152.4, 82.8)]
    [InlineData("Text5", 0.0, 74.57, 152.4, 82.8)]
    [InlineData("Location Textbox", 5.08, 84.53, 75.31, 89.33)]
    [InlineData("Quantity Textbox", 5.08, 89.33, 75.31, 98.93)]
    [InlineData("Employee Textbox", 78.23, 84.53, 148.46, 89.33)]
    [InlineData("Date Textbox", 78.23, 89.33, 148.46, 94.13)]
    [InlineData("Label Number Textbox", 78.23, 94.13, 148.46, 98.93)]
    public void Create_ShouldPlaceTheControlOnItsDecodedFrame_WhenTheSampleIsBuilt(
        string name,
        double left,
        double top,
        double right,
        double bottom
    )
    {
        var element = Element(name);

        element.LeftMillimeters.Should().BeApproximately(left, 0.001);
        element.TopMillimeters.Should().BeApproximately(top, 0.001);
        element.RightMillimeters.Should().BeApproximately(right, 0.001);
        element.BottomMillimeters.Should().BeApproximately(bottom, 0.001);
    }

    [Fact]
    public void Create_ShouldDrawTheFourRules_WhenTheSampleIsBuilt()
    {
        Layout().Elements.OfType<Model_LabelLineElement>().Select(line => line.Name)
            .Should()
            .BeEquivalentTo("Line1", "Line2", "Line3", "Line4");
    }

    [Fact]
    public void Create_ShouldPrintTheTypeSpecificationsCaptionAndFooter_WhenTheSampleIsBuilt()
    {
        Text("Dunnage Specs Textbox").Should().Be("Plastic Dunnage Specifications");
        Text("Location Textbox").Should().Be("Location: U-A0-00");
        Text("Quantity Textbox").Should().Be("Gallons: 55");
        Text("Employee Textbox").Should().Be("Tag Created By: 6229");
        Text("Date Textbox").Should().Be("Date: 12/3/2026 7:25:51 AM");
        Text("Label Number Textbox").Should().Be("Label: 1 of 2");
    }

    [Fact]
    public void Create_ShouldPrintRaffleTitleAndPackageContents_WhenTheDunnageTypeIsRaffle()
    {
        var layout = Label_DunnageMiniTemplate.Create(
            Sample() with { DunnageTypeName = "Raffle", PartId = "TEST-PART" },
            s_missingLogoPath
        );

        TextOf(layout, "HeaderText").Should().Be("Raffle Tag");
        TextOf(layout, "Dunnage Specs Textbox").Should().Be("Package Contents");
    }

    [Fact]
    public void Create_ShouldUseTheLabelTextSlotAsTheHeader_WhenOneIsNamed()
    {
        var content = Sample() with
        {
            PartId = "TEST-FALLBACK-PART",
            Udcs = (Model_DunnageUdc[])[new(7, "Label Text", "TEST-HEADER-FROM-SLOT")],
        };

        var layout = Label_DunnageMiniTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "HeaderText").Should().Be("TEST-HEADER-FROM-SLOT");
    }

    [Fact]
    public void Create_ShouldUseTheBlankFirstLabelTextSlot_WhenALaterLabelTextSlotHasAValue()
    {
        var content = Sample() with
        {
            Udcs = (Model_DunnageUdc[])[new(2, "Label Text", "  "), new(5, "Label Text", "TEST-FIFTH")],
        };

        var layout = Label_DunnageMiniTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "HeaderText").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintEachSlotInCompactForm_WhenTheFourSlotsHaveValues()
    {
        var content = Sample() with
        {
            Udcs =
            (Model_DunnageUdc[])[
                new(1, "One", "first"),
                new(2, "Two", "second"),
                new(3, "Three", "third"),
                new(4, "Four", "fourth"),
            ],
        };

        var layout = Label_DunnageMiniTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "UDC1 Textbox").Should().Be("One:first");
        TextOf(layout, "ODC2 Textbox").Should().Be("Two:second");
        TextOf(layout, "ODC3 Textbox").Should().Be("Three:third");
        TextOf(layout, "ODC4 Textbox").Should().Be("Four:fourth");
    }

    [Fact]
    public void Create_ShouldSuppressCustomerAndEmptySlots_WhenTheLabelTextIsResolved()
    {
        var content = Sample() with
        {
            Udcs =
            (Model_DunnageUdc[])[
                new(1, "Customer Part", "abc"),
                new(2, "Two", "second"),
                new(3, "Label Text", "Header"),
                new(4, "Four", string.Empty),
            ],
        };

        var layout = Label_DunnageMiniTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "UDC1 Textbox").Should().BeEmpty();
        TextOf(layout, "ODC2 Textbox").Should().Be("Two:second");
        TextOf(layout, "ODC3 Textbox").Should().BeEmpty();
        TextOf(layout, "ODC4 Textbox").Should().Be("Four:");
    }

    [Fact]
    public void Create_ShouldStyleAllFourContentsLinesAlike_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        foreach (var name in new[] { "UDC1 Textbox", "ODC2 Textbox", "ODC3 Textbox", "ODC4 Textbox" })
        {
            var text = (Model_LabelTextElement)layout.Elements.Single(element => element.Name == name);

            text.Style.CapHeightMillimeters.Should().BeApproximately(5.16, 0.001);
            text.Style.Bold.Should().BeTrue();
        }
    }

    [Fact]
    public void Create_ShouldPlaceThePoNumberBelowThePartNumber_WhenTheSampleIsBuilt()
    {
        var layout = Layout();
        var header = (Model_LabelTextElement)layout.Elements.Single(element => element.Name == "HeaderText");
        var po = (Model_LabelTextElement)layout.Elements.Single(element => element.Name == "PO Textbox");
        var rule = (Model_LabelLineElement)layout.Elements.Single(element => element.Name == "Line1");

        ((po.TopMillimeters + po.BottomMillimeters) / 2)
            .Should()
            .BeGreaterThan((header.TopMillimeters + header.BottomMillimeters) / 2);
        po.BottomMillimeters.Should().BeLessThan(rule.TopMillimeters);
        ((po.LeftMillimeters + po.RightMillimeters) / 2).Should().BeApproximately(76.2, 0.001);
        po.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        po.Style.CapHeightMillimeters.Should().BeLessThan(header.Style.CapHeightMillimeters);
    }

    [Fact]
    public void Create_ShouldPrintCustomerSuppliedWithoutCaption_WhenThePoIsAnAlternative()
    {
        var layout = Label_DunnageMiniTemplate.Create(
            Sample() with { PoNumber = "Customer Supplied" },
            s_missingLogoPath
        );

        TextOf(layout, "PO Textbox").Should().Be("Customer Supplied");
    }

    [Fact]
    public void Create_ShouldCaptionAndPrefixThePo_WhenThePoIsNumeric()
    {
        var layout = Label_DunnageMiniTemplate.Create(
            Sample() with { PoNumber = "073284" },
            s_missingLogoPath
        );

        TextOf(layout, "PO Textbox").Should().Be("PO Number: PO-073284");
    }

    [Theory]
    [InlineData("Adjust In", "*** This MUST be Inventoried into VISUAL ***")]
    [InlineData("Receive In", "*** This MUST be Inventoried into VISUAL ***")]
    [InlineData("WIP", "*** This MUST be Inventoried into WIP ***")]
    public void Create_ShouldPrintTheAsteriskedStatusLine_WhenThePartMustBeInventoried(
        string status,
        string expected
    )
    {
        var layout = Label_DunnageMiniTemplate.Create(
            Sample() with { PartInventoryStatus = status },
            s_missingLogoPath
        );

        TextOf(layout, "Text4").Should().Be(expected);
        TextOf(layout, "Text5").Should().BeEmpty();
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == "Text4"))
            .Style.Colour.Should()
            .Be(Color.Red);
    }

    [Fact]
    public void Create_ShouldKeepTheNotInventoriedStatusBlack_WhenThePartNeedNotBeInventoried()
    {
        var layout = Label_DunnageMiniTemplate.Create(
            Sample() with { PartInventoryStatus = "Stock" },
            s_missingLogoPath
        );

        TextOf(layout, "Text5").Should().Be("This does NOT need to be Inventoried");
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == "Text5"))
            .Style.Colour.Should()
            .Be(Color.Black);
    }

    [Fact]
    public void Create_ShouldDrawNoOffSheetStatusControls_WhenTheSampleIsBuilt()
    {
        // The label file still carries two controls at 150 mm down a 101.6 mm sheet, left over from the
        // full tag. They cannot print, so they are not drawn.
        var names = Layout().Elements.Select(element => element.Name).ToList();

        names.Should().NotContain("Not Inventoried");
        names.Should().NotContain("Text2");
        names.Should().NotContain("Text3");
        names.Should().NotContain("Text1");
    }

    [Fact]
    public void Create_ShouldCarryNoBarcodeAndNoRotationAndNoLotMark_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        layout.Elements.Should().NotContain(element => element is Model_LabelBarcodeElement);
        layout.Elements.Should().NotContain(element => element.RotationDegrees != 0);
        layout.Elements.Should().NotContain(element => element is Model_LabelLotMarkElement);
    }

    private static Model_LabelLayout Layout() =>
        Label_DunnageMiniTemplate.Create(Sample(), s_missingLogoPath);

    private static Model_LabelElement Element(string name) =>
        Layout().Elements.Single(element => element.Name == name);

    private static string Text(string name) => ((Model_LabelTextElement)Element(name)).Text;

    private static string TextOf(Model_LabelLayout layout, string name) =>
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == name)).Text;

    private static Model_DunnageLabelContent Sample() =>
        new()
        {
            PartId = "Pro Puramax R&O 32-55",
            DunnageTypeName = "Plastic Dunnage",
            Quantity = 55m,
            QuantityTypeName = "Gallons",
            PoNumber = "Customer Supplied",
            CreatedAt = new DateTime(2026, 12, 3, 7, 25, 51),
            EmployeeNumber = 6229,
            Location = "U-A0-00",
            LabelSequence = 1,
            LabelTotal = 2,
            PartInventoryStatus = "Stock",
        };
}
