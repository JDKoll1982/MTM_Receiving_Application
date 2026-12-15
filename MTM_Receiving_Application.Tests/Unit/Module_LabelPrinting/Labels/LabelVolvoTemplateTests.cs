using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Volvo;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Volvo.Helpers;
using MTM_Receiving_Application.Module_Volvo.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The Volvo label against its decoded definition: the 11 x 8.5 inch sheet, every control's own frame, the
/// red operator line, the two bar codes, the underlined captions, its own caption, and what the label does
/// not carry (FR-020, FR-021, FR-074).
/// </summary>
/// <remarks>
/// No stored reference image. The decode's own resolved-text table leaves <c>NormalLabel</c> empty while the
/// designer's rendering prints the company name there, which is the same decoder gap the miniature receiving
/// label's warning band showed, so a picture comparison would compare against a value the parser never bound.
/// The one place the renderer follows the designer's picture over the decode is recorded on its own test.
/// </remarks>
public sealed class LabelVolvoTemplateTests
{
    private static readonly string s_missingLogoPath = System.IO.Path.Combine(
        System.IO.Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void Create_ShouldProduceTheElevenByEightAndAHalfInchSheet_WhenTheSampleIsBuilt()
    {
        var layout = Label_VolvoTemplate.Create(Sample(), s_missingLogoPath);

        layout.Page.WidthMillimeters.Should().Be(279.4, "the label file declares the 11 x 8.5 inch sheet");
        layout.Page.HeightMillimeters.Should().Be(215.9);
        layout.Page.WidthMillimeters.Should().BeGreaterThan(layout.Page.HeightMillimeters);
    }

    [Theory]
    [InlineData("NormalLabel", 50.8, 11.84, 228.47, 25.4)]
    [InlineData("PartTypeTextbox", 50.01, 25.4, 227.68, 38.96)]
    [InlineData("Image1", 0.0, 12.7, 50.8, 38.1)]
    [InlineData("Image2", 228.47, 12.7, 279.27, 38.1)]
    [InlineData("RevisionNumberLabel", 241.96, 3.4, 273.92, 7.59)]
    [InlineData("MaterialIDLabel", 5.44, 45.42, 209.0, 55.94)]
    [InlineData("Part ID", 5.44, 59.74, 209.0, 101.65)]
    [InlineData("Material Barcode", 211.42, 57.05, 266.45, 98.95)]
    [InlineData("Quantity/WeightLabel", 5.44, 105.46, 209.0, 115.98)]
    [InlineData("Quantity", 5.44, 119.84, 209.0, 161.75)]
    [InlineData("Barcode2", 216.84, 119.84, 266.45, 161.74)]
    [InlineData("Description", 2.57, 176.45, 272.11, 188.92)]
    [InlineData("Left1TextBox", 2.57, 189.84, 135.92, 202.31)]
    [InlineData("Right3TextBox", 170.64, 189.84, 272.11, 202.31)]
    [InlineData("Text1", 2.57, 200.99, 272.11, 213.46)]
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
    public void Create_ShouldDrawTheOneRuleAcrossTheSheet_WhenTheSampleIsBuilt()
    {
        var line = Element("Line2");

        line.LeftMillimeters.Should().Be(0.0);
        line.TopMillimeters.Should().Be(173.99);
        line.RightMillimeters.Should().Be(279.4);
    }

    [Fact]
    public void Create_ShouldEncodeThePartNumberAndTheQuantity_WhenTheSampleIsBuilt()
    {
        var barcodes = Barcodes();

        barcodes.Should().HaveCount(2);
        barcodes.Single(barcode => barcode.Name == "Material Barcode").Value.Should().Be("TEST-23-12729-008");
        barcodes.Single(barcode => barcode.Name == "Barcode2").Value.Should().Be("1250");
        barcodes.Should().OnlyContain(barcode => barcode.Symbology == Enum_LabelBarcodeSymbology.Code128);
    }

    [Fact]
    public void Create_ShouldPrintEmpty_WhenThePartNumberIsBlank()
    {
        var layout = Label_VolvoTemplate.Create(
            Sample() with { PartNumber = string.Empty },
            s_missingLogoPath
        );

        // The design's own expression substitutes the word rather than leaving the tag blank.
        TextOf(layout, "Part ID").Should().Be("Empty");
        BarcodesOf(layout)
            .Single(barcode => barcode.Name == "Material Barcode")
            .Value.Should()
            .Be("Empty");
    }

    [Fact]
    public void Create_ShouldSetTheOperatorsLineInTheDesignsRed_WhenTheSampleIsBuilt()
    {
        var receivedBy = (Model_LabelTextElement)Element("Right3TextBox");
        var description = (Model_LabelTextElement)Element("Description");

        receivedBy.Style.Colour.Should().Be(Color.FromArgb(209, 44, 7));
        description.Style.Colour.Should().Be(Color.Black);
    }

    [Fact]
    public void Create_ShouldUnderlineTheTwoCaptions_WhenTheSampleIsBuilt()
    {
        foreach (var name in new[] { "MaterialIDLabel", "Quantity/WeightLabel" })
        {
            ((Model_LabelTextElement)Element(name))
                .Style.Underlined.Should()
                .BeTrue($"{name} is underlined in the design's own rendering");
        }
    }

    [Fact]
    public void Create_ShouldPrintTheDesignsLiterals_WhenTheSampleIsBuilt()
    {
        Text("NormalLabel").Should().Be("Manitowoc Tool and Manufacturing");
        Text("PartTypeTextbox").Should().Be("V-EMB Tag");
        Text("MaterialIDLabel").Should().Be("Dunnage ID");
        Text("Quantity/WeightLabel").Should().Be("Quantity");
        Text("RevisionNumberLabel").Should().Be("QF840-3-1 Rev. B.");
    }

    [Fact]
    public void Create_ShouldPrintTheFooterLines_WhenTheSampleIsBuilt()
    {
        Text("Description").Should().Be("Description: TEST-Coil, 18Ga X 18.600 X 60.000");
        Text("Right3TextBox").Should().Be("Received By: 6229");
        Text("Text1").Should().Be("Label Number: 1 of 2");
        Text("Left1TextBox").Should().Be("Date: 12/8/2026 8:15:00 AM");
    }

    [Fact]
    public void Create_ShouldCenterTheLabelNumberLine_WhenTheDesignDrawsItCentered()
    {
        // The decode records this control as right-aligned, and the designer's own rendering centres it in
        // the full-width line. The picture wins, as it did on the dunnage tag's three misaligned controls.
        var labelNumber = (Model_LabelTextElement)Element("Text1");

        labelNumber.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
    }

    [Theory]
    [InlineData("NormalLabel")]
    [InlineData("PartTypeTextbox")]
    [InlineData("MaterialIDLabel")]
    [InlineData("Part ID")]
    [InlineData("Quantity/WeightLabel")]
    [InlineData("Quantity")]
    public void Create_ShouldCenterTheControl_WhenTheDesignDrawsItCentered(string name)
    {
        // The decode records these as left-aligned; the designer's own rendering centres them.
        var element = (Model_LabelTextElement)Element(name);

        element.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
    }

    [Fact]
    public void Create_ShouldPrintTheDateTheRowWasWritten_WhenTheDesignFallsBackOnIt()
    {
        const string expectedText = "Date: 6/9/2026 4:05:00 PM";

        var layout = Label_VolvoTemplate.Create(
            Sample() with { CreatedAt = new DateTime(2026, 6, 9, 16, 5, 0, DateTimeKind.Unspecified) },
            s_missingLogoPath
        );

        TextOf(layout, "Left1TextBox").Should().Be(expectedText);
    }

    [Fact]
    public void Create_ShouldPrintTodaysDate_WhenTheRowHasNoTimestamp()
    {
        var expectedText =
            $"Date: {DateTime.Today.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)}";

        var layout = Label_VolvoTemplate.Create(
            Sample() with { CreatedAt = null },
            s_missingLogoPath
        );

        TextOf(layout, "Left1TextBox").Should().Be(expectedText);
    }

    [Fact]
    public void Create_ShouldPrintTheBareDescriptionCaption_WhenTheDescriptionIsBlank()
    {
        var layout = Label_VolvoTemplate.Create(
            Sample() with { PartDescription = string.Empty },
            s_missingLogoPath
        );

        TextOf(layout, "Description").Should().Be("Description: ");
    }

    [Fact]
    public void Create_ShouldKeepThePartNumberAsWritten_WhenItCarriesSurroundingSpaces()
    {
        const string part = " TEST-23-12729-008 ";

        var layout = Label_VolvoTemplate.Create(
            Sample() with { PartNumber = part },
            s_missingLogoPath
        );

        TextOf(layout, "Part ID").Should().Be(part);
        BarcodesOf(layout)
            .Single(barcode => barcode.Name == "Material Barcode")
            .Value.Should()
            .Be(part);
    }

    [Fact]
    public void Create_ShouldRotateNothing_WhenTheSampleIsBuilt()
    {
        var layout = Label_VolvoTemplate.Create(Sample(), s_missingLogoPath);

        layout.Elements.Should().OnlyContain(element => element.RotationDegrees == 0);
    }

    [Fact]
    public void Create_ShouldCarryNoLotMarking_WhenTheSampleIsBuilt()
    {
        // The Volvo tag states a part and a quantity; the design puts no lot marking on it.
        var layout = Label_VolvoTemplate.Create(Sample(), s_missingLogoPath);

        layout.Elements.Should().NotContain(element => element is Model_LabelLotMarkElement);
    }

    [Fact]
    public void Build_ShouldCarryEveryColumnTheLabelReads_WhenTheRowIsFullyFilled()
    {
        var content = Helper_VolvoLabelContent.Build(Row());

        content.PartNumber.Should().Be("TEST-23-12729-008");
        content.Quantity.Should().Be(1250);
        content.SkidNumber.Should().Be(1);
        content.TotalSkids.Should().Be(2);
        content.PartDescription.Should().Be("TEST-Coil, 18Ga X 18.600 X 60.000");
        content.EmployeeNumber.Should().Be(6229);
        content.CreatedAt.Should().Be(new DateTime(2026, 12, 8, 8, 15, 0));
    }

    [Fact]
    public void Build_ShouldLeaveTheOperatorsNumberEmpty_WhenTheRowRecordsNone()
    {
        var row = Row();
        row.EmployeeNumber = null;

        var content = Helper_VolvoLabelContent.Build(row);

        content.EmployeeNumber.Should().Be(0);
    }

    [Fact]
    public void Build_ShouldLeaveTheCreatedAtEmpty_WhenTheRowHasNoTimestamp()
    {
        var row = Row();
        row.CreatedAt = default;

        var content = Helper_VolvoLabelContent.Build(row);

        content.CreatedAt.Should().BeNull();
    }

    [Fact]
    public void BuildAll_ShouldKeepTheRowsInPrintOrder_WhenSeveralLabelsAreQueued()
    {
        var second = Row();
        second.SkidNumber = 2;

        var contents = Helper_VolvoLabelContent.BuildAll((Model_VolvoGeneratedLabelData[])[Row(), second]);

        contents.Should().HaveCount(2);
        contents[0].SkidNumber.Should().Be(1);
        contents[1].SkidNumber.Should().Be(2);
    }

    private static Model_LabelLayout Layout() => Label_VolvoTemplate.Create(Sample(), s_missingLogoPath);

    private static Model_LabelElement Element(string name) =>
        Layout().Elements.Single(element => element.Name == name);

    private static string Text(string name) => ((Model_LabelTextElement)Element(name)).Text;

    private static string TextOf(Model_LabelLayout layout, string name) =>
        ((Model_LabelTextElement)layout.Elements.Single(element => element.Name == name)).Text;

    private static IReadOnlyList<Model_LabelBarcodeElement> Barcodes() => BarcodesOf(Layout());

    private static IReadOnlyList<Model_LabelBarcodeElement> BarcodesOf(Model_LabelLayout layout) =>
        layout.Elements.OfType<Model_LabelBarcodeElement>().ToList();

    private static Model_VolvoLabelContent Sample() =>
        new()
        {
            PartNumber = "TEST-23-12729-008",
            Quantity = 1250,
            SkidNumber = 1,
            TotalSkids = 2,
            PartDescription = "TEST-Coil, 18Ga X 18.600 X 60.000",
            EmployeeNumber = 6229,
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0, DateTimeKind.Unspecified),
        };

    private static Model_VolvoGeneratedLabelData Row() =>
        new()
        {
            Id = 1,
            ShipmentId = 7,
            ShipmentNumber = 40021,
            ShipmentDate = new DateTime(2026, 12, 7),
            PartNumber = "TEST-23-12729-008",
            Quantity = 1250,
            SkidNumber = 1,
            TotalSkids = 2,
            PartDescription = "TEST-Coil, 18Ga X 18.600 X 60.000",
            EmployeeNumber = 6229,
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
            UpdatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
        };
}
