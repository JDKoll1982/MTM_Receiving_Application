using System;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The multi-line master receiving label: the 11 x 8.5 inch sheet, the shared header, the part /
/// quantity / PO table, the grand total and the divided footer.
/// </summary>
public sealed class LabelMasterTemplateTests
{
    private static readonly string s_missingLogoPath = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    private static readonly string s_missingWeldPath = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "mtm-label-tests",
        "no-weld.png"
    );

    [Fact]
    public void Create_ShouldProduceTheElevenByEightAndAHalfInchSheet_WhenTheSampleIsBuilt()
    {
        var layout = Label_MasterTemplate.Create(Sample(), s_missingLogoPath);

        layout.Page.WidthMillimeters.Should().Be(279.4, "the label file declares the 11 x 8.5 inch sheet");
        layout.Page.HeightMillimeters.Should().Be(215.9);
        layout.Page.WidthMillimeters.Should().BeGreaterThan(layout.Page.HeightMillimeters);
    }

    [Theory]
    [InlineData("Image1", 0.0, 12.7, 50.8, 38.1)]
    [InlineData("WeldImage", 228.47, 12.6, 279.27, 38.0)]
    [InlineData("RevisionNumberLabel", 140.41, 0.0, 279.27, 11.73)]
    [InlineData("NormalLabelTagText", 50.01, 8.53, 227.68, 42.08)]
    public void Create_ShouldKeepTheDesignsHeaderFrames_WhenTheSampleIsBuilt(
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
    public void Create_ShouldPrintTheThreeColumnHeadings_WhenTheSampleIsBuilt()
    {
        Text("PartIdHeader").Should().Be("PART ID");
        Text("QuantityHeader").Should().Be("QUANTITY");
        Text("PoNumberHeader").Should().Be("PO NUMBER");

        foreach (var name in (string[])["PartIdHeader", "QuantityHeader", "PoNumberHeader"])
        {
            var header = (Model_LabelTextElement)Element(name);
            header.Style.Bold.Should().BeTrue();
            header.Style.Underlined.Should().BeTrue();
        }
    }

    [Fact]
    public void Create_ShouldAlignTheColumnsLeftCenterRight_WhenTheSampleIsBuilt()
    {
        foreach (var name in (string[])["PartIdHeader", "Row1PartId"])
        {
            TextElement(Layout(), name).Style.Alignment.Should().Be(Enum_LabelAlignment.Left);
        }

        foreach (var name in (string[])["QuantityHeader", "Row1Quantity"])
        {
            TextElement(Layout(), name).Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        }

        foreach (var name in (string[])["PoNumberHeader", "Row1PoNumber"])
        {
            TextElement(Layout(), name).Style.Alignment.Should().Be(Enum_LabelAlignment.Right);
        }
    }

    [Fact]
    public void Create_ShouldPrintOneRowPerLine_WhenTheSampleCoversThreePartAndPoPairs()
    {
        var layout = Layout();

        TextOf(layout, "Row1PartId").Should().Be("GENFOAM4");
        TextOf(layout, "Row1Quantity").Should().Be("48");
        TextOf(layout, "Row1PoNumber").Should().Be("PO-073424");

        TextOf(layout, "Row2PartId").Should().Be("GENFOAM3");
        TextOf(layout, "Row2Quantity").Should().Be("192");
        TextOf(layout, "Row2PoNumber").Should().Be("PO-073418");

        TextOf(layout, "Row3PartId").Should().Be("0L5741-Blank");
        TextOf(layout, "Row3Quantity").Should().Be("960");
        TextOf(layout, "Row3PoNumber").Should().Be("PO-073361");
    }

    [Fact]
    public void Create_ShouldPrintTheGrandTotal_WhenTheSampleIsBuilt()
    {
        TextOf(Layout(), "TotalLine").Should().Be("TOTAL: 3 PART NUMBERS · 1,200 PCS");
    }

    [Fact]
    public void Create_ShouldPrintTheSingularPartLabel_WhenTheLabelCoversOnePart()
    {
        var layout = Label_MasterTemplate.Create(SingleLine(), s_missingLogoPath);

        TextOf(layout, "TotalLine").Should().Be("TOTAL: 1 PART NUMBER · 1,250 PCS");
    }

    [Fact]
    public void Create_ShouldCountDistinctParts_WhenTheSamePartPrintsOnTwoPos()
    {
        var content = Sample() with
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-PART", PoNumber = "TEST-PO-1", PieceQuantity = 100m },
                new() { PartId = "TEST-PART", PoNumber = "TEST-PO-2", PieceQuantity = 200m },
            ],
        };

        var layout = Label_MasterTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "TotalLine").Should().Be("TOTAL: 1 PART NUMBER · 300 PCS");
        TextOf(layout, "Row1PoNumber").Should().Be("TEST-PO-1");
        TextOf(layout, "Row2PoNumber").Should().Be("TEST-PO-2");
    }

    [Fact]
    public void Create_ShouldRoundEachLineQuantityUp_WhenALineIsNotAWholePiece()
    {
        var content = Sample() with
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-PART", PoNumber = "073424", PieceQuantity = 1249.2m },
            ],
        };

        var layout = Label_MasterTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "Row1Quantity").Should().Be("1,250", "the label's own expression rounds up");
        TextOf(layout, "TotalLine").Should().Be("TOTAL: 1 PART NUMBER · 1,250 PCS");
    }

    [Fact]
    public void Create_ShouldPrefixANumericPoWithoutOne_WhenThePoCellIsPrinted()
    {
        var content = Sample() with
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-PART", PoNumber = "073424", PieceQuantity = 48m },
            ],
        };

        var layout = Label_MasterTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "Row1PoNumber").Should().Be("PO-073424");
    }

    [Fact]
    public void Create_ShouldPrintANonPoReferenceAsTyped_WhenThePoCellIsPrinted()
    {
        var content = Sample() with
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-PART", PoNumber = "Return to Vendor", PieceQuantity = 48m },
            ],
        };

        var layout = Label_MasterTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "Row1PoNumber").Should().Be("Return to Vendor");
    }

    [Fact]
    public void Create_ShouldDrawTheTableAndFooterRules_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        foreach (var name in (string[])["TableHeaderRule", "Row1Rule", "Row2Rule", "TableBottomRule", "Line2", "FooterDivider"])
        {
            layout.Elements.Should().Contain(element => element.Name == name);
        }
    }

    [Fact]
    public void Create_ShouldPlaceTheTableRulesBetweenTheRows_WhenTheSampleIsBuilt()
    {
        var headerRule = Element("TableHeaderRule");
        var rowOneRule = Element("Row1Rule");
        var rowTwoRule = Element("Row2Rule");
        var bottomRule = Element("TableBottomRule");

        headerRule.TopMillimeters.Should().BeApproximately(61.5, 0.001);
        headerRule.LeftMillimeters.Should().BeApproximately(5.49, 0.001);
        headerRule.RightMillimeters.Should().BeApproximately(272.13, 0.001);
        rowOneRule.TopMillimeters.Should().BeGreaterThan(headerRule.BottomMillimeters);
        rowTwoRule.TopMillimeters.Should().BeGreaterThan(rowOneRule.BottomMillimeters);
        bottomRule.BottomMillimeters.Should().BeApproximately(152.0, 0.001);
    }

    [Fact]
    public void Create_ShouldCenterTheFooterDividerOnTheSheet_WhenTheSampleIsBuilt()
    {
        var divider = Element("FooterDivider");

        ((divider.LeftMillimeters + divider.RightMillimeters) / 2d)
            .Should()
            .BeApproximately(139.7, 0.01, "the divider splits the footer halves at the sheet centre");
        divider.TopMillimeters.Should().BeApproximately(170.4, 0.001);
        divider.BottomMillimeters.Should().BeApproximately(215.9, 0.001, "the divider runs to the bottom edge");
    }

    [Fact]
    public void Create_ShouldSpreadTheLeftFooterLinesToTheBottom_WhenTheSampleIsBuilt()
    {
        var createdOn = (Model_LabelTextElement)Element("Left1TextBox");
        var vendor = (Model_LabelTextElement)Element("Left2Textbox");
        var createdBy = (Model_LabelTextElement)Element("Text1");
        var operatorNumber = (Model_LabelTextElement)Element("Right3TextBox");

        createdOn.Text.Should().Be("Label Created on: 12/8/2026");
        createdOn.TopMillimeters.Should().BeApproximately(170.4, 0.001);
        createdOn.BottomMillimeters.Should().BeApproximately(184.74, 0.001);
        createdOn.Style.Bold.Should().BeTrue();

        vendor.Text.Should().Be("Vendor: TEST-Dalco Metals, Inc.");
        vendor.BottomMillimeters.Should().BeApproximately(213.43, 0.001, "the vendor line reaches the bottom like the Created By block");
        vendor.Style.Bold.Should().BeTrue();

        createdOn.RightMillimeters.Should().BeLessThan(139.7, "the left block ends before the centred divider");
        vendor.RightMillimeters.Should().BeLessThan(139.7);
        createdBy.LeftMillimeters.Should().BeGreaterThan(139.7, "the right block starts after the centred divider");
        operatorNumber.LeftMillimeters.Should().BeGreaterThan(139.7);
    }

    [Fact]
    public void Create_ShouldCenterTheCreatedByBlock_WhenTheSampleIsBuilt()
    {
        var createdBy = (Model_LabelTextElement)Element("Text1");
        var operatorNumber = (Model_LabelTextElement)Element("Right3TextBox");

        createdBy.Text.Should().Be("Created By:");
        createdBy.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        createdBy.Style.Bold.Should().BeTrue();
        operatorNumber.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        operatorNumber.Text.Should().Be("6229");
    }

    [Fact]
    public void Create_ShouldSetTheTitleRevisionAndOperatorInTheDesignsColours_WhenTheSampleIsBuilt()
    {
        var title = (Model_LabelTextElement)Element("NormalLabelTagText");
        var revision = (Model_LabelTextElement)Element("RevisionNumberLabel");
        var operatorNumber = (Model_LabelTextElement)Element("Right3TextBox");

        title.Style.Colour.Should().Be(Color.FromArgb(1, 6, 248));
        revision.Style.Colour.Should().Be(Color.FromArgb(5, 12, 100));
        operatorNumber.Style.Colour.Should().Be(Color.FromArgb(219, 32, 4));
    }

    [Fact]
    public void Create_ShouldPrintTheDesignsTitleAndRevision_WhenTheSampleIsBuilt()
    {
        Text("NormalLabelTagText").Should().Be("MASTER LABEL");
        Text("RevisionNumberLabel").Should().Be("QF840-3-1 Rev. B.");
    }

    [Fact]
    public void Create_ShouldCarryNoBarCodes_WhenTheSampleIsBuilt()
    {
        Layout().Elements.Should().NotContain(element => element is Model_LabelBarcodeElement);
    }

    [Fact]
    public void Create_ShouldPrintThePackageSummaryBetweenCreatedOnAndVendor_WhenOneIsGiven()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with
            {
                PackageSummary = "Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)",
            },
            s_missingLogoPath
        );

        var summary = TextElement(layout, "Left3TextBox");
        var createdOn = TextElement(layout, "Left1TextBox");
        var vendor = TextElement(layout, "Left2Textbox");

        summary.Text.Should().Be("Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)");
        summary.Style.Alignment.Should().Be(Enum_LabelAlignment.Left);
        summary.TopMillimeters.Should().BeGreaterThanOrEqualTo(createdOn.BottomMillimeters);
        summary.BottomMillimeters.Should().BeLessThanOrEqualTo(vendor.TopMillimeters);
        summary.Style.CapHeightMillimeters.Should().Be(createdOn.Style.CapHeightMillimeters);
        summary.Style.CapHeightMillimeters.Should().Be(vendor.Style.CapHeightMillimeters);
        summary.Style.Bold.Should().BeTrue("all three left-footer lines share the same text formatting");
    }

    [Fact]
    public void Create_ShouldNotPrintThePackageSummaryLine_WhenNoSummaryWasGiven()
    {
        Layout().Elements.Should().NotContain(element => element.Name == "Left3TextBox");
    }

    [Fact]
    public void Create_ShouldPrintNoVendorLine_WhenNoVendorIsKnown()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { VendorName = string.Empty },
            s_missingLogoPath
        );

        layout.Elements.Should().NotContain(element => element.Name == "Left2Textbox");
    }

    [Fact]
    public void Create_ShouldNameTheVendorInTheOrder_WhenAnyPoIsCustomerSupplied()
    {
        var content = Sample() with
        {
            VendorName = "TEST-Somebody Else",
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-PART", PoNumber = "Customer Supplied", PieceQuantity = 48m },
                new() { PartId = "TEST-OTHER", PoNumber = "073424", PieceQuantity = 48m },
            ],
        };

        var layout = Label_MasterTemplate.Create(content, s_missingLogoPath);

        TextOf(layout, "Left2Textbox").Should().Be("Vendor: Customer Supplied");
    }

    [Fact]
    public void CreatePages_ShouldShrinkTheRows_WhenTheLabelCoversSixLines()
    {
        var content = Sample() with { Lines = Lines(6) };

        var pages = Label_MasterTemplate.CreatePages(content, s_missingLogoPath);

        var page = pages.Should().ContainSingle().Subject;
        page.Elements.Should().Contain(element => element.Name == "Row6PartId");
        page.Elements.Should().NotContain(element => element.Name == "Row7PartId");

        var threeLineCapHeight = TextElement(Layout(), "Row1PartId").Style.CapHeightMillimeters;
        var sixLineCapHeight = TextElement(page, "Row1PartId").Style.CapHeightMillimeters;

        sixLineCapHeight.Should().BeLessThan(threeLineCapHeight, "more rows share the same table height");
    }

    [Fact]
    public void CreatePages_ShouldKeepEveryRowInsideTheTable_WhenTheLabelCoversSixLines()
    {
        var page = Label_MasterTemplate
            .CreatePages(Sample() with { Lines = Lines(6) }, s_missingLogoPath)
            .Single();

        for (var row = 1; row <= 6; row++)
        {
            var element = page.Elements.Single(candidate => candidate.Name == $"Row{row}PartId");
            element.TopMillimeters.Should().BeGreaterThanOrEqualTo(61.7);
            element.BottomMillimeters.Should().BeLessThanOrEqualTo(151.8 + 0.001);
        }
    }

    [Fact]
    public void CreatePages_ShouldContinueOnAnotherSheet_WhenTheLinesExceedOneSheet()
    {
        var content = Sample() with
        {
            Lines = Lines(12),
        };

        var pages = Label_MasterTemplate.CreatePages(content, s_missingLogoPath);

        pages.Should().HaveCount(2);
        pages[0].Elements.Should().Contain(element => element.Name == "SheetMarker" && ((Model_LabelTextElement)element).Text == "Sheet 1 of 2");
        pages[1].Elements.Should().Contain(element => element.Name == "SheetMarker" && ((Model_LabelTextElement)element).Text == "Sheet 2 of 2");
        pages[0].Elements.Should().Contain(element => element.Name == "Row6PartId");
        pages[0].Elements.Should().NotContain(element => element.Name == "Row7PartId");
        pages[1].Elements.Should().Contain(element => element.Name == "Row6PartId");
        TextOf(pages[0], "TotalLine").Should().Be(TextOf(pages[1], "TotalLine"));
    }

    [Fact]
    public void Create_ShouldPrintNoSheetMarker_WhenTheLabelFitsOneSheet()
    {
        Layout().Elements.Should().NotContain(element => element.Name == "SheetMarker");
    }

    [Fact]
    public void Create_ShouldSwapTheRightLogoForTheWelder_WhenThePartMustBeWelded()
    {
        var images = Label_MasterTemplate
            .Create(Sample() with { RequiresWeld = true }, s_missingLogoPath, s_missingWeldPath)
            .Elements.OfType<Model_LabelImageElement>()
            .ToList();

        images.Select(image => image.Name).Should().Equal("Image1", "WeldImage");
        images.Single(image => image.Name == "WeldImage").ImagePath.Should().Be(s_missingWeldPath);
    }

    [Fact]
    public void Create_ShouldPrintWeldedBeneathTheWelderWithoutReachingTheTable_WhenThePartMustBeWelded()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { RequiresWeld = true },
            s_missingLogoPath,
            s_missingWeldPath
        );

        var caption = (Model_LabelTextElement)layout.Elements.Single(e => e.Name == "WeldCaption");
        var welder = layout.Elements.OfType<Model_LabelImageElement>().Single(e => e.Name == "WeldImage");
        var checkBox = (Model_LabelTextElement)layout.Elements.Single(e => e.Name == "WeldCheckBox");
        var header = layout.Elements.Single(e => e.Name == "PartIdHeader");

        caption.Text.Should().Be("Requires Welding");
        caption.Style.Bold.Should().BeTrue();
        caption.TopMillimeters.Should().BeGreaterThanOrEqualTo(welder.BottomMillimeters);
        checkBox.Text.Should().BeEmpty("the handler ticks it once the coil has been welded");
        checkBox.BottomMillimeters.Should().BeLessThanOrEqualTo(header.TopMillimeters);
    }

    [Fact]
    public void Create_ShouldPrintNoTickBox_WhenThePartNeedsNoWeld()
    {
        Layout().Elements.Should().NotContain(element => element.Name == "WeldCheckBox");
    }

    [Fact]
    public void Create_ShouldKeepBothLogos_WhenThePartNeedsNoWeld()
    {
        var layout = Layout();

        layout
            .Elements.OfType<Model_LabelImageElement>()
            .Select(image => image.Name)
            .Should()
            .Equal("Image1", "WeldImage");

        layout
            .Elements.OfType<Model_LabelImageElement>()
            .Single(image => image.Name == "WeldImage")
            .ImagePath.Should()
            .Be(s_missingLogoPath);

        layout.Elements.Should().NotContain(element => element.Name == "WeldCaption");
        layout.Elements.Should().NotContain(element => element.Name == "WeldCheckBox");
    }

    private static Model_LabelLayout Layout() =>
        Label_MasterTemplate.Create(Sample(), s_missingLogoPath);

    private static Model_LabelElement Element(string name) =>
        Layout().Elements.Single(element => element.Name == name);

    private static string Text(string name) => ((Model_LabelTextElement)Element(name)).Text;

    private static Model_LabelTextElement TextElement(Model_LabelLayout layout, string name) =>
        (Model_LabelTextElement)layout.Elements.Single(element => element.Name == name);

    private static string TextOf(Model_LabelLayout layout, string name) =>
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == name)).Text;

    private static Model_MasterLabelLine[] Lines(int count) =>
        Enumerable
            .Range(1, count)
            .Select(index => new Model_MasterLabelLine
            {
                PartId = $"TEST-PART-{index}",
                PoNumber = $"TEST-PO-{index}",
                PieceQuantity = 10m,
            })
            .ToArray();

    private static Model_MasterLabelContent Sample() =>
        new()
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "GENFOAM4", PoNumber = "073424", PieceQuantity = 48m },
                new() { PartId = "GENFOAM3", PoNumber = "073418", PieceQuantity = 192m },
                new() { PartId = "0L5741-Blank", PoNumber = "073361", PieceQuantity = 960m },
            ],
            VendorName = "TEST-Dalco Metals, Inc.",
            OperatorEmployeeNumber = 6229,
            WorkDate = new DateOnly(2026, 12, 8),
        };

    private static Model_MasterLabelContent SingleLine() =>
        new()
        {
            Lines =
            (Model_MasterLabelLine[])[
                new() { PartId = "TEST-961614", PoNumber = "073424", PieceQuantity = 1250m },
            ],
            VendorName = "TEST-Dalco Metals, Inc.",
            OperatorEmployeeNumber = 6229,
            WorkDate = new DateOnly(2026, 12, 8),
        };
}
