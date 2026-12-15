using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Master;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The master receiving label against its decoded definition: the 11 x 8.5 inch sheet, every control's own
/// frame, the title and revision colours, the red operator number, the two bar codes, the vendor line's
/// two states and what the label does not carry (FR-020, FR-021, FR-074).
/// </summary>
/// <remarks>
/// There is no stored reference image for this label. Its decoded resolved-text table prints empty for
/// <c>Part ID</c> and <c>Material Barcode</c> while the designer's thumbnail prints a sample part type in
/// both, so a picture comparison would either certify our own guess or compare against a value the parser
/// never bound. What is asserted instead is everything the decode does state: the geometry, the colours,
/// the underline flags, and the text of every control the parser did bind.
/// </remarks>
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
    [InlineData("MaterialIDLabel", 5.49, 51.79, 209.05, 62.31)]
    [InlineData("Part ID", 5.49, 64.03, 209.05, 102.46)]
    [InlineData("Material Barcode", 216.76, 64.03, 266.45, 102.46)]
    [InlineData("Quantity/WeightLabel", 5.49, 117.5, 209.05, 128.02)]
    [InlineData("Quantity", 5.49, 128.73, 209.05, 167.16)]
    [InlineData("Barcode2", 216.16, 128.75, 266.45, 167.18)]
    [InlineData("Left1TextBox", 5.49, 175.34, 138.84, 188.04)]
    [InlineData("Left2Textbox", 5.49, 188.04, 173.77, 200.74)]
    [InlineData("Text1", 172.69, 175.34, 272.13, 188.83)]
    [InlineData("Right3TextBox", 172.7, 188.82, 272.14, 213.43)]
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
    public void Create_ShouldDrawTheOneBarLine_WhenTheSampleIsBuilt()
    {
        var line = Element("Line2");

        line.LeftMillimeters.Should().Be(0.0);
        line.TopMillimeters.Should().Be(173.99);
        line.RightMillimeters.Should().Be(279.4);
    }

    [Fact]
    public void Create_ShouldEncodeThePartIdAndTheQuantity_WhenTheSampleIsBuilt()
    {
        var barcodes = Barcodes();

        barcodes.Should().HaveCount(2);
        barcodes
            .Single(barcode => barcode.Name == "Material Barcode")
            .Value.Should()
            .Be("TEST-961614", "the design's own value there is a sample part type, not a field name");
        barcodes.Single(barcode => barcode.Name == "Barcode2").Value.Should().Be("1250");
        barcodes.Should().OnlyContain(barcode => barcode.Symbology == Enum_LabelBarcodeSymbology.Code128);
    }

    [Fact]
    public void Create_ShouldRoundTheQuantityUp_WhenTheRowsDoNotTotalAWholePiece()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { PieceQuantity = 1249.2m },
            s_missingLogoPath
        );

        TextOf(layout, "Quantity").Should().Be("1250", "the label's own expression rounds up");
        BarcodesOf(layout)
            .Single(barcode => barcode.Name == "Barcode2")
            .Value.Should()
            .Be("1250");
    }

    [Fact]
    public void Create_ShouldSetTheTitleRevisionAndOperatorInTheDesignsColours_WhenTheSampleIsBuilt()
    {
        var title = (Model_LabelTextElement)Element("NormalLabelTagText");
        var revision = (Model_LabelTextElement)Element("RevisionNumberLabel");
        var createdBy = (Model_LabelTextElement)Element("Text1");
        var operatorNumber = (Model_LabelTextElement)Element("Right3TextBox");

        title.Style.Colour.Should().Be(Color.FromArgb(1, 6, 248));
        revision.Style.Colour.Should().Be(Color.FromArgb(5, 12, 100));
        operatorNumber.Style.Colour.Should().Be(Color.FromArgb(219, 32, 4));
        createdBy.Style.Colour.Should().Be(Color.Black);
    }

    [Fact]
    public void Create_ShouldUnderlineTheCaptionsAndTheTitle_WhenTheSampleIsBuilt()
    {
        string[] underlined = ["NormalLabelTagText", "MaterialIDLabel", "Quantity/WeightLabel"];

        foreach (var name in underlined)
        {
            ((Model_LabelTextElement)Element(name))
                .Style.Underlined.Should()
                .BeTrue($"{name} is underlined in the design's own rendering");
        }
    }

    [Fact]
    public void Create_ShouldPrintTheDesignsLiterals_WhenTheSampleIsBuilt()
    {
        Text("NormalLabelTagText").Should().Be("MASTER LABEL");
        Text("RevisionNumberLabel").Should().Be("QF840-3-1 Rev. B.");
        Text("MaterialIDLabel").Should().Be("Part ID");
        Text("Quantity/WeightLabel").Should().Be("Quantity / Weight");
        Text("Text1").Should().Be("Created By:");
    }

    [Fact]
    public void Create_ShouldPrintTheFooterLines_WhenTheSampleIsBuilt()
    {
        Text("Left1TextBox").Should().Be("Label Created on: 12/8/2026");
        Text("Left2Textbox").Should().Be("PO Number: PO-073424");
        Text("Right3TextBox").Should().Be("6229");
    }

    [Fact]
    public void Create_ShouldAddThePoPrefix_WhenTheNumberHasNone()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { PoNumber = "073424" },
            s_missingLogoPath
        );

        TextOf(layout, "Left2Textbox").Should().Be("PO Number: PO-073424");
    }

    [Fact]
    public void Create_ShouldPrintCustomerSuppliedWithoutCaption_WhenThePoIsAnAlternative()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { PoNumber = "Customer Supplied" },
            s_missingLogoPath
        );

        TextOf(layout, "Left2Textbox").Should().Be("Customer Supplied");
    }

    [Fact]
    public void Create_ShouldNameTheVendorInTheOrder_WhenThePoIsCustomerSupplied()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { PoNumber = "Customer Supplied", VendorName = "TEST-Somebody Else" },
            s_missingLogoPath
        );

        TextOf(layout, "Right2TextBox").Should().Be("Vendor: Customer Supplied");
    }

    [Fact]
    public void Create_ShouldPrintAReturnPoWithoutCaption_WhenThePoSaysSo()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { PoNumber = "Return to Vendor" },
            s_missingLogoPath
        );

        TextOf(layout, "Left2Textbox").Should().Be("Return to Vendor");
    }

    [Fact]
    public void Create_ShouldPrintTheVendorLine_WhenAVendorIsKnown()
    {
        var vendor = (Model_LabelTextElement)Element("Right2TextBox");

        vendor.Text.Should().Be("Vendor: TEST-Dalco Metals, Inc.");
        vendor.LeftMillimeters.Should().BeApproximately(5.48, 0.001);
        vendor.BottomMillimeters.Should().BeApproximately(213.44, 0.001);
    }

    [Fact]
    public void Create_ShouldCenterThePartAndQuantityBlocksAndRightAlignRevisionAndCreator_WhenTheSampleIsBuilt()
    {
        var layout = Layout();

        foreach (var name in (string[])["MaterialIDLabel", "Part ID", "Quantity/WeightLabel", "Quantity"])
        {
            TextElement(layout, name)
                .Style.Alignment.Should()
                .Be(Enum_LabelAlignment.Center, $"{name} shares the centered part/quantity column");
        }

        TextElement(layout, "RevisionNumberLabel")
            .Style.Alignment.Should()
            .Be(Enum_LabelAlignment.Right, "the QF revision stamp sits at the right edge");
        TextElement(layout, "Text1")
            .Style.Alignment.Should()
            .Be(Enum_LabelAlignment.Right, "Created By: is right justified with the operator number");
    }

    [Fact]
    public void Create_ShouldPrintThePackageSummaryUnderThePoNumber_WhenOneIsGiven()
    {
        var layout = Label_MasterTemplate.Create(
            Sample()
                with
                {
                    PackageSummary = "Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)",
                },
            s_missingLogoPath
        );

        var summary = TextElement(layout, "Left3TextBox");

        summary.Text.Should().Be("Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)");
        summary.Style.Alignment.Should().Be(Enum_LabelAlignment.Left);
        summary.LeftMillimeters.Should().BeApproximately(5.49, 0.001);
        summary.TopMillimeters.Should().BeApproximately(200.74, 0.001);
        summary.BottomMillimeters.Should().BeApproximately(213.44, 0.001);
    }

    [Fact]
    public void Create_ShouldNotPrintThePackageSummaryLine_WhenNoSummaryWasGiven()
    {
        Layout().Elements.Should().NotContain(element => element.Name == "Left3TextBox");
    }

    [Fact]
    public void Create_ShouldPrintNoVendorLine_WhenNoVendorIsKnown()
    {
        // A dangling "Vendor:" with nothing after it would be worse than no line, and this application
        // does not collect the field the design reads it from.
        var layout = Label_MasterTemplate.Create(
            Sample() with { VendorName = string.Empty },
            s_missingLogoPath
        );

        layout.Elements.Should().NotContain(element => element.Name == "Right2TextBox");
    }

    [Fact]
    public void Create_ShouldCarryNoLotMarking_WhenTheSampleIsBuilt()
    {
        // The master label states a part and a quantity, and the design puts no lot marking on it.
        var layout = Label_MasterTemplate.Create(Sample(), s_missingLogoPath);

        layout.Elements.Should().NotContain(element => element is Model_LabelLotMarkElement);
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
    public void Create_ShouldPrintWeldedBeneathTheWelder_WhenThePartMustBeWelded()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { RequiresWeld = true },
            s_missingLogoPath,
            s_missingWeldPath
        );

        var caption = (Model_LabelTextElement)layout.Elements.Single(e => e.Name == "WeldCaption");
        var welder = layout.Elements.OfType<Model_LabelImageElement>().Single(e => e.Name == "WeldImage");

        caption.Text.Should().Be("Requires Welding");
        caption.Style.Bold.Should().BeTrue();
        caption.TopMillimeters.Should().BeGreaterThanOrEqualTo(welder.BottomMillimeters);

        var captionCentreX = caption.LeftMillimeters + (caption.WidthMillimeters / 2d);
        var welderCentreX = welder.LeftMillimeters + (welder.WidthMillimeters / 2d);

        captionCentreX.Should().BeApproximately(
            welderCentreX,
            0.01,
            "the word sits under the middle of the welder"
        );
    }

    [Fact]
    public void Create_ShouldPrintAnEmptyTickBoxBeneathTheWord_WhenThePartMustBeWelded()
    {
        var layout = Label_MasterTemplate.Create(
            Sample() with { RequiresWeld = true },
            s_missingLogoPath,
            s_missingWeldPath
        );

        var caption = (Model_LabelTextElement)layout.Elements.Single(e => e.Name == "WeldCaption");
        var box = (Model_LabelTextElement)layout.Elements.Single(e => e.Name == "WeldCheckBox");

        box.Text.Should().BeEmpty("the handler ticks it once the coil has been welded");
        box.BorderColour.Should().NotBeNull("an unticked box is a printed outline");
        box.TopMillimeters.Should().BeGreaterThanOrEqualTo(caption.BottomMillimeters);

        var boxCentreX = box.LeftMillimeters + (box.WidthMillimeters / 2d);
        var captionCentreX = caption.LeftMillimeters + (caption.WidthMillimeters / 2d);

        boxCentreX.Should().BeApproximately(captionCentreX, 0.01, "the box sits under the middle of the word");
        box.WidthMillimeters.Should().BeApproximately(box.HeightMillimeters, 0.01);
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

    private static IReadOnlyList<Model_LabelBarcodeElement> Barcodes() => BarcodesOf(Layout());

    private static IReadOnlyList<Model_LabelBarcodeElement> BarcodesOf(Model_LabelLayout layout) =>
        layout.Elements.OfType<Model_LabelBarcodeElement>().ToList();

    private static Model_MasterLabelContent Sample() =>
        new()
        {
            PartId = "TEST-961614",
            PieceQuantity = 1250m,
            PoNumber = "073424",
            VendorName = "TEST-Dalco Metals, Inc.",
            OperatorEmployeeNumber = 6229,
            WorkDate = new DateOnly(2026, 12, 8),
        };
}
