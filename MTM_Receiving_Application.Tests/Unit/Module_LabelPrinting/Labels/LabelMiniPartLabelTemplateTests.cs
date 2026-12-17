using System;
using System.IO;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.MiniPart;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The cut-apart miniature part label sheet: the 6 x 4 page, its two-by-two grid of 3 x 2 cut labels, the
/// cut guides and the four-per-sheet packing a line quantity asks for.
/// </summary>
public sealed class LabelMiniPartLabelTemplateTests
{
    private static readonly string s_missingLogoPath = Path.Combine(
        Path.GetTempPath(),
        "mtm-label-tests",
        "no-logo.png"
    );

    [Fact]
    public void Create_ShouldProduceTheSixByFourInchSheet_WhenTheSheetIsBuilt()
    {
        var layout = Label_MiniPartLabelTemplate.Create((string[])["TEST-40X48"], s_missingLogoPath);

        layout.Name.Should().Be("Mini Part Labels");
        layout.Page.WidthMillimeters.Should().Be(152.4);
        layout.Page.HeightMillimeters.Should().Be(101.6);
        layout.Page.WidthMillimeters.Should().BeGreaterThan(layout.Page.HeightMillimeters);
    }

    [Theory]
    [InlineData("HeaderText", 6.35, 28.5, 69.85, 45.0)]
    [InlineData("HeaderText 2", 82.55, 28.5, 146.05, 45.0)]
    [InlineData("HeaderText 3", 6.35, 79.3, 69.85, 95.8)]
    [InlineData("HeaderText 4", 82.55, 79.3, 146.05, 95.8)]
    public void Create_ShouldPlaceFourPartIdsInATwoByTwoGrid_WhenFourPartsAreGiven(
        string name,
        double left,
        double top,
        double right,
        double bottom
    )
    {
        var layout = Label_MiniPartLabelTemplate.Create(
            (string[])["TEST-40X48", "TEST-40X48", "TEST-40X48", "TEST-40X48"],
            s_missingLogoPath
        );

        var element = layout.Elements.Single(item => item.Name == name);

        element.LeftMillimeters.Should().BeApproximately(left, 0.001);
        element.TopMillimeters.Should().BeApproximately(top, 0.001);
        element.RightMillimeters.Should().BeApproximately(right, 0.001);
        element.BottomMillimeters.Should().BeApproximately(bottom, 0.001);
        ((Model_LabelTextElement)element).Text.Should().Be("TEST-40X48");
    }

    [Fact]
    public void Create_ShouldPlaceALogoCentredAboveEachPartId_WhenFourPartsAreGiven()
    {
        var layout = Label_MiniPartLabelTemplate.Create(
            (string[])["TEST-40X48", "TEST-40X48", "TEST-40X48", "TEST-40X48"],
            s_missingLogoPath
        );

        var logos = layout.Elements.OfType<Model_LabelImageElement>().ToList();

        logos.Should().HaveCount(4);
        logos.Select(logo => logo.Name)
            .Should()
            .Equal("Logo", "Logo 2", "Logo 3", "Logo 4");
        logos.Should().OnlyContain(logo => logo.ImagePath == s_missingLogoPath);
        logos.Should().OnlyContain(logo => logo.WidthMillimeters == 38.0);
        logos
            .Should()
            .OnlyContain(logo => Math.Abs(logo.HeightMillimeters - 19.94) < 0.001);

        var firstLogo = logos[0];
        var firstText = (Model_LabelTextElement)
            layout.Elements.Single(element => element.Name == "HeaderText");

        ((firstLogo.LeftMillimeters + firstLogo.RightMillimeters) / 2)
            .Should()
            .BeApproximately(38.1, 0.001);
        firstLogo.BottomMillimeters.Should().BeLessThan(firstText.TopMillimeters);
    }

    [Fact]
    public void Create_ShouldDrawBothDashedCutGuidesAcrossTheSheet_WhenTheSheetIsBuilt()
    {
        var layout = Label_MiniPartLabelTemplate.Create((string[])["TEST-40X48"], s_missingLogoPath);
        var guides = layout.Elements.OfType<Model_LabelLineElement>().ToList();

        guides.Should().HaveCount(2);
        guides.Should().OnlyContain(line => line.IsDashed);

        var vertical = guides.Single(line => line.Name == "CutVertical");
        var horizontal = guides.Single(line => line.Name == "CutHorizontal");

        ((vertical.LeftMillimeters + vertical.RightMillimeters) / 2)
            .Should()
            .BeApproximately(76.2, 0.001);
        vertical.TopMillimeters.Should().Be(0);
        vertical.BottomMillimeters.Should().Be(101.6);

        ((horizontal.TopMillimeters + horizontal.BottomMillimeters) / 2)
            .Should()
            .BeApproximately(50.8, 0.001);
        horizontal.LeftMillimeters.Should().Be(0);
        horizontal.RightMillimeters.Should().Be(152.4);
    }

    [Fact]
    public void Create_ShouldLeaveTheUnusedCellsBlank_WhenTwoPartsAreGiven()
    {
        var layout = Label_MiniPartLabelTemplate.Create(
            (string[])["TEST-40X48", "TEST-40X48"],
            s_missingLogoPath
        );

        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Select(text => text.Name)
            .Should()
            .Equal("HeaderText", "HeaderText 2");
        layout.Elements.OfType<Model_LabelImageElement>().Should().HaveCount(2);
        layout.Elements.OfType<Model_LabelLineElement>().Should().HaveCount(2);
    }

    [Fact]
    public void Create_ShouldRejectMoreThanFourParts_WhenTheSheetWouldOverflow()
    {
        var act = () =>
            Label_MiniPartLabelTemplate.Create(
                (string[])["A", "B", "C", "D", "E"],
                s_missingLogoPath
            );

        act.Should().Throw<ArgumentOutOfRangeException>();
    }

    [Fact]
    public void Create_ShouldRejectAnEmptyPartList_WhenTheSheetWouldBeBlank()
    {
        var act = () => Label_MiniPartLabelTemplate.Create((string[])[], s_missingLogoPath);

        act.Should().Throw<ArgumentException>();
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(-1, 0)]
    [InlineData(0.5, 1)]
    [InlineData(50, 50)]
    public void CutLabelCount_ShouldReturnTheRoundedCount_WhenTheQuantityIsGiven(
        decimal quantity,
        int expected
    )
    {
        Model_MiniPartLabelContent.CountCutLabels(quantity).Should().Be(expected);
    }

    [Fact]
    public void CreateSheets_ShouldPackTwelveFullSheetsAndOneTwoUp_WhenFiftyLabelsAreRequested()
    {
        var sheets = Label_MiniPartLabelTemplate.CreateSheets(
            (Model_MiniPartLabelContent[])[new() { PartId = "TEST-40X48", Quantity = 50m }],
            s_missingLogoPath
        );

        sheets.Should().HaveCount(13);
        sheets.Take(12).Should().OnlyContain(sheet => PartIds(sheet).Count() == 4);
        sheets.Take(12).Should().OnlyContain(sheet => PartIds(sheet).All(id => id == "TEST-40X48"));
        PartIds(sheets[12]).Should().Equal("TEST-40X48", "TEST-40X48");
    }

    [Fact]
    public void CreateSheets_ShouldContinueTheGridAcrossLines_WhenSeveralLinesAreTicked()
    {
        var sheets = Label_MiniPartLabelTemplate.CreateSheets(
            (Model_MiniPartLabelContent[])[
                new() { PartId = "TEST-A", Quantity = 2m },
                new() { PartId = "TEST-B", Quantity = 3m },
            ],
            s_missingLogoPath
        );

        sheets.Should().HaveCount(2);
        PartIds(sheets[0]).Should().Equal("TEST-A", "TEST-A", "TEST-B", "TEST-B");
        PartIds(sheets[1]).Should().Equal("TEST-B");
    }

    [Fact]
    public void CreateSheets_ShouldRoundAFractionalQuantityUp_WhenALineIsFractional()
    {
        var sheets = Label_MiniPartLabelTemplate.CreateSheets(
            (Model_MiniPartLabelContent[])[new() { PartId = "TEST-A", Quantity = 1.2m }],
            s_missingLogoPath
        );

        sheets.Should().ContainSingle();
        PartIds(sheets[0]).Should().Equal("TEST-A", "TEST-A");
    }

    [Fact]
    public void CreateSheets_ShouldReturnNoSheets_WhenNoLineCarriesALabel()
    {
        var sheets = Label_MiniPartLabelTemplate.CreateSheets(
            (Model_MiniPartLabelContent[])[
                new() { PartId = "  ", Quantity = 5m },
                new() { PartId = "TEST-A", Quantity = 0m },
            ],
            s_missingLogoPath
        );

        sheets.Should().BeEmpty();
    }

    [Fact]
    public void Create_ShouldSatisfyTheMiniLabelPartIdRule_WhenTheSheetIsCheckedByThePrePrintRules()
    {
        var layout = Label_MiniPartLabelTemplate.Create((string[])["TEST-40X48"], s_missingLogoPath);
        var document = new Model_PrintDocument(
            Enum_PrintDocumentKind.Label,
            Label_MiniPartLabelTemplate.LabelName,
            PrintTypeCatalog.MiniLabelsKey,
            Pages: (Model_LabelLayout[])[layout]
        );

        PrintValidationRules
            .Check(PrintTypeCatalog.MiniLabelsKey, document, 1)
            .Should()
            .BeNull();
    }

    private static string[] PartIds(Model_LabelLayout sheet) =>
        sheet.Elements.OfType<Model_LabelTextElement>().Select(text => text.Text).ToArray();
}
