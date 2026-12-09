using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The cut-out lot code card sheet: eight cards on a Letter page, four across and two down, each naming the
/// part, showing the lot's marking and carrying the lot number, with cut lines between them.
/// </summary>
public sealed class LabelLotCodeCardTemplateTests
{
    [Fact]
    public void Create_ShouldLayOutEightCards_WhenACardIsBuilt()
    {
        var layout = CreateCard();

        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Count(element => element.Name.StartsWith("Part", System.StringComparison.Ordinal))
            .Should()
            .Be(8);
        layout
            .Elements.OfType<Model_LabelTextElement>()
            .Count(element => element.Name.StartsWith("Lot", System.StringComparison.Ordinal))
            .Should()
            .Be(8);
    }

    [Fact]
    public void Create_ShouldDrawTheMarkingOnEveryCard_WhenTheLotHasOne()
    {
        var layout = CreateCard();

        layout.Elements.OfType<Model_LabelLotMarkElement>().Should().HaveCount(8);
        layout
            .Elements.OfType<Model_LabelLotMarkElement>()
            .Should()
            .OnlyContain(mark => mark.Heading.Length == 0, "a card has no room for a heading above the circle");
    }

    [Fact]
    public void Create_ShouldLeaveTheCircleOff_WhenTheLotHasNoMarkingYet()
    {
        var layout = Label_LotCodeCardTemplate.Create(
            new Model_LotCodeCardContent { PartId = "MMC0000848", LotNumber = "XRC123" }
        );

        layout.Elements.OfType<Model_LabelLotMarkElement>().Should().BeEmpty();
        layout.Elements.OfType<Model_LabelTextElement>().Should().HaveCount(16);
    }

    [Fact]
    public void Create_ShouldKeepEveryCardInsideThePage_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        layout.Page.WidthMillimeters.Should().Be(215.9);
        layout.Page.HeightMillimeters.Should().Be(279.4);

        layout
            .Elements.Should()
            .OnlyContain(element =>
                element.LeftMillimeters >= 0
                && element.TopMillimeters >= 0
                && element.RightMillimeters <= layout.Page.WidthMillimeters
                && element.BottomMillimeters <= layout.Page.HeightMillimeters
            );
    }

    [Fact]
    public void Create_ShouldDrawTheCutLines_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        var cutLines = layout.Elements.OfType<Model_LabelLineElement>().ToList();

        cutLines.Should().HaveCount(8, "four uprights, three between the columns and the outer box");
        cutLines.Should().OnlyContain(line => line.IsDashed, "a cut line is a guide, not a rule");
    }

    private static Model_LabelLayout CreateCard() =>
        Label_LotCodeCardTemplate.Create(
            new Model_LotCodeCardContent
            {
                PartId = "MMC0000848",
                LotNumber = "XRC123",
                LotMarkGlyph = "\u25CF",
                LotMarkFillColor = Color.Blue,
                LotMarkCaption = "Blue Circle",
            }
        );
}
