using System;
using System.Drawing;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Blank;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

public sealed class Label_BlankTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Theory]
    [InlineData("Receiving", "Receiving Label", 279.4, 215.9)]
    [InlineData("Mini Receiving", "Mini Receiving Label", 152.4, 101.6)]
    [InlineData("Master Receiving", "Master Receiving Label", 279.4, 215.9)]
    [InlineData("Dunnage", "Dunnage Label", 279.4, 215.9)]
    [InlineData("Mini Dunnage", "Mini Dunnage Label", 152.4, 101.6)]
    [InlineData("Volvo", "Volvo Label", 279.4, 215.9)]
    public void Create_ShouldUseTheSelectedPageAndTitle_ForEachKnownType(
        string requestedType,
        string expectedTitle,
        double expectedWidth,
        double expectedHeight
    )
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve(requestedType),
            s_missingLogoPath
        );

        layout.Name.Should().Be(expectedTitle);
        layout.Page.WidthMillimeters.Should().Be(expectedWidth);
        layout.Page.HeightMillimeters.Should().Be(expectedHeight);
        layout.Elements.OfType<Model_LabelTextElement>().Should().Contain(text => text.Text == expectedTitle);
        layout.Elements.OfType<Model_LabelLineElement>().Should().NotBeEmpty();
        layout.Elements.OfType<Model_LabelBarcodeElement>().Should().BeEmpty();
        layout
            .Elements.Should()
            .OnlyContain(element =>
                element.LeftMillimeters >= 0
                && element.TopMillimeters >= 0
                && element.RightMillimeters <= expectedWidth + 0.01
                && element.BottomMillimeters <= expectedHeight + 0.01
            );
    }

    [Fact]
    public void Create_ShouldDrawOnlyTheRequestedFieldsAndWritingLines_WhenTypeIsReceiving()
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve("Receiving"),
            s_missingLogoPath
        );

        var lines = layout.Elements.OfType<Model_LabelLineElement>().ToList();
        var captions = layout.Elements.OfType<Model_LabelTextElement>().Select(text => text.Text).ToList();

        lines.Should().HaveCountGreaterThanOrEqualTo(7);
        captions.Should().Contain("Material ID");
        captions.Should().Contain("Quantity");
        captions.Should().Contain("Transaction Date:");
        captions.Should().Contain("PO Number:");
        captions.Should().Contain("Lot/Heat:");
        captions.Should().Contain("Employee Number:");
        captions.Should().Contain("Required: Enter the employee # completing this label.");
        captions.Should().NotContain("Description");
        captions.Should().NotContain("Scrap Type");
        captions.Should().NotContain("Location");
        captions.Should().NotContain("Created By");
        captions.Should().NotContain("Packages");
        captions.Should().NotContain("Label Number");
        captions.Should().NotContain("Vendor");
    }

    [Fact]
    public void Create_ShouldPrintEmployeeNumberNoteInSmallItalics_WhenTypeIsReceiving()
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve("Receiving"),
            s_missingLogoPath
        );

        var note = layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(text => text.Name == "EmployeeNumberNote");
        var label = layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(text => text.Name == "EmployeeNumberLabel");
        var lowerDivider = layout
            .Elements.OfType<Model_LabelLineElement>()
            .Single(line => line.Name == "LowerDivider");
        var fullDivider = layout
            .Elements.OfType<Model_LabelLineElement>()
            .Single(line => line.Name == "Line2");
        var employeeLine = layout
            .Elements.OfType<Model_LabelLineElement>()
            .Single(line => line.Name == "EmployeeNumberLine");
        var transactionDate = layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(text => text.Name == "TransactionDateLabel");
        var poNumber = layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(text => text.Name == "PoNumberLabel");
        var lotHeat = layout
            .Elements.OfType<Model_LabelTextElement>()
            .Single(text => text.Name == "LotHeatLabel");

        note.Style.Italic.Should().BeTrue();
        note.Style.Colour.Should().Be(Color.FromArgb(185, 40, 40));
        note.Style.Alignment.Should().Be(Enum_LabelAlignment.Center);
        note.Style.CapHeightMillimeters.Should().BeLessThan(label.Style.CapHeightMillimeters);
        label.Style.CapHeightMillimeters.Should().BeGreaterThan(4.5);
        transactionDate.Style.Bold.Should().BeTrue();
        poNumber.Style.Bold.Should().BeTrue();
        lotHeat.Style.Bold.Should().BeTrue();
        fullDivider.LeftMillimeters.Should().Be(0);
        fullDivider.RightMillimeters.Should().Be(279.4);
        lowerDivider.TopMillimeters.Should().BeGreaterThan(fullDivider.BottomMillimeters);
        lowerDivider.BottomMillimeters.Should().BeGreaterThan(fullDivider.BottomMillimeters);
        transactionDate.RightMillimeters.Should().BeLessThan(lowerDivider.LeftMillimeters);
        employeeLine.LeftMillimeters.Should().BeGreaterThan(lowerDivider.RightMillimeters);
    }

    [Fact]
    public void Create_ShouldUseReceivingLayoutAndCustomTitle_WhenTypeIsFreeHand()
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve("Loose Part"),
            s_missingLogoPath
        );

        layout.Name.Should().Be("Loose Part Label");
        layout.Page.WidthMillimeters.Should().Be(279.4);
        layout.Page.HeightMillimeters.Should().Be(215.9);
        layout.Elements.OfType<Model_LabelTextElement>().Should().Contain(text => text.Text == "Material ID");
    }

    [Fact]
    public void BuildLayouts_ShouldRepeatTheLayout_WhenLabelCountIsChosen()
    {
        var layouts = Label_BlankTemplate.BuildLayouts(
            Helper_BlankLabelCatalog.Resolve("Receiving"),
            3,
            s_missingLogoPath
        );

        layouts.Should().HaveCount(3);
        layouts.Should().OnlyContain(layout => layout.Name == "Receiving Label");
    }

    [Fact]
    public void Create_ShouldPassBlankValidation_WhenDocumentIsMarkedBlank()
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve("Receiving"),
            s_missingLogoPath
        );
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Blank Receiving Label",
            PrintTypeCatalog.NormalLabelsKey,
            Pages: (Model_LabelLayout[])[layout],
            IsBlankLabel: true
        );

        PrintValidationRules
            .Check(PrintTypeCatalog.NormalLabelsKey, document, 1)
            .Should()
            .BeNull();
    }

    [Fact]
    public void Create_ShouldRefuseBlankPage_WhenDocumentIsNotMarkedBlank()
    {
        var layout = Label_BlankTemplate.Create(
            Helper_BlankLabelCatalog.Resolve("Receiving"),
            s_missingLogoPath
        );
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            "Receiving labels",
            PrintTypeCatalog.NormalLabelsKey,
            Pages: (Model_LabelLayout[])[layout]
        );

        PrintValidationRules
            .Check(PrintTypeCatalog.NormalLabelsKey, document, 1)
            .Should()
            .Contain("Part ID");
    }
}
