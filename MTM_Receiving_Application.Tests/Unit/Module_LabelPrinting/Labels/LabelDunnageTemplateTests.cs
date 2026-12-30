using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Dunnage;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The dunnage tag against its decoded definition: the 11 x 8.5 inch sheet, every control's own frame, the
/// cross-referenced user-defined lines, the header's ten-slot fallback, the two mutually exclusive status
/// lines, and what the tag does not carry (FR-020, FR-021, FR-035, FR-074).
/// </summary>
/// <remarks>
/// The user-defined lines are asserted to print the slot the label's own expression names, which is not the
/// slot the control is named after: the first line prints slot 2 and the second prints slot 4. That mapping
/// came out of the label file and is pinned here so a later tidy-up cannot silently change what prints.
/// </remarks>
public sealed class LabelDunnageTemplateTests
{
    private static readonly string s_missingLogoPath = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void Create_ShouldProduceTheElevenByEightAndAHalfInchSheet_WhenTheSampleIsBuilt()
    {
        var layout = Label_DunnageTemplate.Create(Sample(), s_missingLogoPath);

        layout.Page.WidthMillimeters.Should().Be(279.4);
        layout.Page.HeightMillimeters.Should().Be(215.9);
    }

    [Theory]
    [InlineData("Image1", 0.0, 12.7, 50.8, 38.1)]
    [InlineData("WeldImage", 228.47, 12.6, 279.27, 38.0)]
    [InlineData("NormalLabelHeader", 50.8, 11.76, 228.47, 25.32)]
    [InlineData("NormalLabelTagText", 50.01, 25.3, 227.68, 50.93)]
    [InlineData("HeaderText", 0.0, 63.3, 279.27, 115.19)]
    [InlineData("Quantity Textbox", 0.74, 114.68, 279.4, 150.87)]
    [InlineData("Inventory Status Textbox", 3.15, 150.37, 276.68, 167.08)]
    [InlineData("Not Inventoried", 3.15, 150.37, 276.68, 167.08)]
    [InlineData("UDC1 Textbox", 4.45, 170.59, 134.42, 180.09)]
    [InlineData("ODC2 Textbox", 4.45, 181.2, 134.42, 190.7)]
    [InlineData("ODC3 Textbox", 4.45, 191.82, 134.42, 201.32)]
    [InlineData("ODC4 Textbox", 0.0, 167.07, 140.56, 215.9)]
    [InlineData("PO Textbox", 143.08, 170.59, 273.05, 179.48)]
    [InlineData("Date Textbox", 143.08, 181.2, 273.05, 190.09)]
    [InlineData("Employee Textbox", 143.08, 192.23, 273.05, 201.12)]
    [InlineData("Label Number Textbox", 143.08, 203.07, 273.05, 211.96)]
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
    public void Create_ShouldDrawTheFourRulesAndTheDivider_WhenTheSampleIsBuilt()
    {
        Layout().Elements.OfType<Model_LabelLineElement>().Select(line => line.Name)
            .Should()
            .BeEquivalentTo("Line1", "Line2", "Line3", "Line5");

        var divider = Element("Line5");
        divider.LeftMillimeters.Should().BeApproximately(140.56, 0.001);
        divider.BottomMillimeters.Should().BeApproximately(216.15, 0.001);

        Element("Line1").RightMillimeters.Should().BeApproximately(280.01, 0.001);
        Element("Line3").RightMillimeters.Should().BeApproximately(280.26, 0.001);
    }

    [Fact]
    public void Create_ShouldPrintEachSlotOnItsOwnLine_WhenTheFourSlotsHaveValues()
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

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "UDC1 Textbox").Should().Be("One: first");
        TextOf(layout, "ODC2 Textbox").Should().Be("Two: second");
        TextOf(layout, "ODC3 Textbox").Should().Be("Three: third");
        TextOf(layout, "ODC4 Textbox").Should().BeEmpty("the fourth line carries the walled notice");
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == "ODC2 Textbox"))
            .Style.Alignment.Should()
            .Be(Enum_LabelAlignment.Left, "the designer preview shows the line flush left");
    }

    [Fact]
    public void Create_ShouldPrintTheSlotLines_WhenOnlyASingleWallValueIsPresent()
    {
        var content = Sample() with
        {
            Udcs =
            (Model_DunnageUdc[])[
                new(1, "Shape", "Single Wall"),
                new(2, "Two", "second"),
            ],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "UDC1 Textbox").Should().Be("Shape: Single Wall");
        TextOf(layout, "ODC2 Textbox").Should().Be("Two: second");
        TextOf(layout, "ODC4 Textbox").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintNoUdcLines_WhenAnyOfTheFirstFourSlotsMentionsAWalledDunnage()
    {
        var content = Sample() with
        {
            Udcs =
            (Model_DunnageUdc[])[
                new(1, "Shape", "Double Walled"),
                new(2, "Two", "second"),
                new(3, "Three", "third"),
                new(4, "Four", "fourth"),
            ],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "UDC1 Textbox").Should().BeEmpty();
        TextOf(layout, "ODC2 Textbox").Should().BeEmpty();
        TextOf(layout, "ODC4 Textbox").Should().Be("Double\nWalled");

        var notice = (Model_LabelTextElement)layout.Elements.Single(element => element.Name == "ODC4 Textbox");
        notice.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        notice.Style.CapHeightMillimeters.Should().Be(14.0);
        notice.LeftMillimeters.Should().Be(0.0);
        notice.TopMillimeters.Should().Be(167.07);
        notice.RightMillimeters.Should().Be(140.56);
        notice.BottomMillimeters.Should().Be(215.9);
    }

    [Fact]
    public void Create_ShouldSaySingleWalled_WhenAWalledAndASingleWallDunnageAreBothMentioned()
    {
        var content = Sample() with
        {
            Udcs =
            (Model_DunnageUdc[])[
                new(1, "Shape", "Walled"),
                new(2, "Wall", "Single Wall"),
            ],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "ODC4 Textbox").Should().Be("Single\nWalled");
    }

    [Fact]
    public void Create_ShouldPrintNoWalledLine_WhenNoSlotMentionsWalling()
    {
        TextOf(Layout(), "ODC4 Textbox").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldPrintNoLine_WhenTheSlotBelongsToTheCustomer()
    {
        // The label suppresses a line whose field name is the customer's, because it is printed elsewhere.
        var content = Sample() with { Udcs = (Model_DunnageUdc[])[new(2, "Customer Part", "abc")] };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "ODC2 Textbox").Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldUseTheLabelTextSlotAsTheHeader_WhenOneIsNamed()
    {
        var content = Sample() with
        {
            PartId = "TEST-FALLBACK-PART",
            Udcs = (Model_DunnageUdc[])[new(7, "Label Text", "TEST-HEADER-FROM-SLOT")],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "HeaderText").Should().Be("TEST-HEADER-FROM-SLOT");
    }

    [Fact]
    public void Create_ShouldUseTheFirstLabelTextSlotInSlotOrder_WhenTwoSlotsAreNamed()
    {
        // The fallback is mechanical and runs from slot 1 to slot 10, so the earlier slot wins.
        var content = Sample() with
        {
            Udcs = (Model_DunnageUdc[])[new(9, "Label Text", "TEST-NINTH"), new(3, "Label Text", "TEST-THIRD")],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "HeaderText").Should().Be("TEST-THIRD");
    }

    [Fact]
    public void Create_ShouldFallBackToThePartId_WhenNoSlotIsNamedLabelText()
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { PartId = "TEST-FALLBACK-PART" },
            s_missingLogoPath
        );

        TextOf(layout, "HeaderText").Should().Be("TEST-FALLBACK-PART");
    }

    [Fact]
    public void Create_ShouldUseTheBlankFirstLabelTextSlot_WhenALaterLabelTextSlotHasAValue()
    {
        var content = Sample() with
        {
            Udcs = (Model_DunnageUdc[])[new(2, "Label Text", "  "), new(5, "Label Text", "TEST-FIFTH")],
        };

        var layout = Label_DunnageTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "HeaderText").Should().BeEmpty();
    }

    [Theory]
    [InlineData("Adjust In", "This MUST be Inventoried into VISUAL")]
    [InlineData("Receive In", "This MUST be Inventoried into VISUAL")]
    [InlineData("WIP", "This MUST be Inventoried into WIP")]
    public void Create_ShouldSayThePartMustBeInventoried_WhenItsStatusSaysSo(
        string status,
        string expected
    )
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { PartInventoryStatus = status },
            s_missingLogoPath
        );

        TextOf(layout, "Inventory Status Textbox").Should().Be(expected);
        TextOf(layout, "Not Inventoried").Should().BeEmpty("the two lines never both print");
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == "Inventory Status Textbox"))
            .Style.Colour.Should()
            .Be(Color.Red);
    }

    [Fact]
    public void Create_ShouldCenterTheCompanyTitleTagTitleAndPartNumber_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        foreach (var name in new[] { "NormalLabelHeader", "NormalLabelTagText", "HeaderText" })
        {
            var element = (Model_LabelTextElement)layout.Elements.Single(element => element.Name == name);
            element.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        }
    }

    [Theory]
    [InlineData("Stock")]
    [InlineData("")]
    [InlineData("Obsolete")]
    public void Create_ShouldSayThePartNeedNotBeInventoried_WhenItsStatusSaysSo(string status)
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { PartInventoryStatus = status },
            s_missingLogoPath
        );

        TextOf(layout, "Not Inventoried").Should().Be("This does NOT need to be Inventoried");
        TextOf(layout, "Inventory Status Textbox").Should().BeEmpty();
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == "Not Inventoried"))
            .Style.Colour.Should()
            .Be(Color.Black);
    }

    [Fact]
    public void Create_ShouldPrintTheTitleQuantityAndFooter_WhenTheSampleIsBuilt()
    {
        Text("NormalLabelTagText").Should().Be("Plastic Dunnage Tag");
        Text("Quantity Textbox").Should().Be("Crates: 6");
        Text("PO Textbox").Should().Be("Customer Supplied");
        Text("Date Textbox").Should().Be("Date: 12/4/2026 9:30:56 AM");
        Text("Employee Textbox").Should().Be("Tag Created By: 6229");
        Text("Label Number Textbox").Should().Be("Label: 1 of 2");
    }

    [Fact]
    public void Create_ShouldRoundTheQuantityUp_WhenTheLoadIsNotAWholePiece()
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { Quantity = 5.2m },
            s_missingLogoPath
        );

        TextOf(layout, "Quantity Textbox").Should().Be("Crates: 6");
    }

    [Fact]
    public void Create_ShouldPrintThePoPrefix_WhenThePurchaseOrderIsBlank()
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { PoNumber = string.Empty },
            s_missingLogoPath
        );

        TextOf(layout, "PO Textbox").Should().Be("PO Number: PO-");
    }

    [Fact]
    public void Create_ShouldCaptionAndPrefixThePo_WhenThePurchaseOrderIsNumeric()
    {
        var layout = Label_DunnageTemplate.Create(
            Sample() with { PoNumber = "073284" },
            s_missingLogoPath
        );

        TextOf(layout, "PO Textbox").Should().Be("PO Number: PO-073284");
    }

    [Fact]
    public void Create_ShouldCarryNoBarcodeAndNoRotationAndNoLotMark_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        layout.Elements.Should().NotContain(element => element is Model_LabelBarcodeElement);
        layout.Elements.Should().NotContain(element => element.RotationDegrees != 0);
        layout.Elements.Should().NotContain(element => element is Model_LabelLotMarkElement);
    }

    [Fact]
    public void Create_ShouldDrawNoThicknessBlock_WhenTheSampleIsBuilt()
    {
        // The design's Text1 overlaps the first contents line and is not drawn at print time, and its
        // ThicknessFormula has no definition in the decode.
        Layout().Elements.Should().NotContain(element => element.Name == "Text1");
    }

    private static Model_LabelLayout Layout() => Label_DunnageTemplate.Create(Sample(), s_missingLogoPath);

    private static Model_LabelElement Element(string name) =>
        Layout().Elements.Single(element => element.Name == name);

    private static string Text(string name) => ((Model_LabelTextElement)Element(name)).Text;

    private static string TextOf(Model_LabelLayout layout, string name) =>
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == name)).Text;

    private static Model_DunnageLabelContent Sample() =>
        new()
        {
            PartId = "TEST-Tall IM Foldable",
            DunnageTypeName = "Plastic Dunnage",
            Quantity = 6m,
            QuantityTypeName = "Crates",
            PoNumber = "Customer Supplied",
            CreatedAt = new DateTime(2026, 12, 4, 9, 30, 56),
            EmployeeNumber = 6229,
            Location = "CS-01",
            LabelSequence = 1,
            LabelTotal = 2,
            PartInventoryStatus = "Stock",
        };
}
