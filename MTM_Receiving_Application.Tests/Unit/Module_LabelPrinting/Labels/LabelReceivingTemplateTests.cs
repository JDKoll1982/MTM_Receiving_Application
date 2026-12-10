using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels.Fixtures;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The receiving tag the operator signs off on, held to the six attributes parity is judged on: its
/// geometry, the lot marking's place, the blue created-by line, the scrap line, the part-type caption and
/// the bar code's content and symbol (FR-020, FR-021, SC-003).
/// </summary>
/// <remarks>
/// The values below are the pre-change design, read from the label that
/// <c>LabelReceiving.Reference.png</c> was captured from. They are written out rather than read from the
/// template, because a test that asks the template what it expects cannot notice the template changing.
/// </remarks>
public sealed class LabelReceivingTemplateTests
{
    [Fact]
    public void Create_ShouldKeepTheSheetTheTagIsBuiltFor_WhenTheSampleIsBuilt()
    {
        var layout = Create();

        layout.Page.WidthMillimeters.Should().Be(279.4);
        layout.Page.HeightMillimeters.Should().Be(215.9);
        layout.Name.Should().Be(Label_ReceivingTemplate.LabelName);
    }

    [Fact]
    public void Create_ShouldPutTheLotMarkingWhereItWasVerified_WhenTheTagCarriesOne()
    {
        var mark = Create().Elements.OfType<Model_LabelLotMarkElement>().Single();

        mark.CentreXMillimeters.Should().Be(33.3);
        mark.CentreYMillimeters.Should().Be(108.1);
        mark.Glyph.Should().Be("⭕");
        mark.FillColor.Should().Be(ColorTranslator.FromHtml("#1E6FD9"));
        mark.Caption.Should().Be("Blue Circle");
    }

    [Fact]
    public void Create_ShouldKeepTheBlueCreatedByLine_WhenTheTagIsBuilt()
    {
        var line = Create()
            .Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "Right3TextBox");

        line.Text.Should().Be("Label Created By: 6229");
        line.Style.Colour.Should().Be(Color.FromArgb(255, 0, 84, 166), "the line is the brand blue");
        line.LeftMillimeters.Should().Be(173.3);
        line.TopMillimeters.Should().Be(160.2);
    }

    [Fact]
    public void Create_ShouldKeepTheScrapLine_WhenTheTagNamesOne()
    {
        var scrap = Create()
            .Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "ScrapType");

        scrap.Text.Should().Be("Scrap Type: TEST-No Lube Oil");
        scrap.LeftMillimeters.Should().Be(5.4);
        scrap.TopMillimeters.Should().Be(160.2);
    }

    [Fact]
    public void Create_ShouldKeepThePartTypeCaption_WhenTheTagNamesAType()
    {
        var caption = Create()
            .Elements.OfType<Model_LabelTextElement>()
            .Single(element => element.Name == "MaterialIDLabel");

        caption.Text.Should().Contain("Coil");
    }

    [Fact]
    public void Create_ShouldKeepBothBarCodesAndTheirSymbol_WhenTheTagIsBuilt()
    {
        var barcodes = Create().Elements.OfType<Model_LabelBarcodeElement>().ToList();

        barcodes.Should().HaveCount(2);
        barcodes[0].Name.Should().Be("Material Barcode");
        barcodes[0].Value.Should().Be("TEST-961614");
        barcodes[0].Symbology.Should().Be(Enum_LabelBarcodeSymbology.Code128);
        barcodes[1].Name.Should().Be("Barcode2");
        barcodes[1].Value.Should().Be("2400");
        barcodes[1].Symbology.Should().Be(Enum_LabelBarcodeSymbology.Code128);
    }

    private static Model_LabelLayout Create() =>
        Label_ReceivingTemplate.Create(ReceivingSample.Tag(), ReceivingSample.MissingLogoPath);
}
