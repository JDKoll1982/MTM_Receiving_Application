using System.Drawing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.LotCodeCard;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Labels;

/// <summary>
/// The cut-out lot code card sheet: eight cards on a landscape Letter page, four across and two down, each
/// naming the part, showing the lot's marking and carrying the lot number, with a cut line around every card.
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
    public void Create_ShouldSitTheCardOnALandscapeLetterSheet_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        // The overlay card sheet was 11 x 8.5 landscape; a portrait page shrank the grid to three quarters and
        // left the cards tall and thin.
        layout.Page.WidthMillimeters.Should().Be(279.4);
        layout.Page.HeightMillimeters.Should().Be(215.9);
    }

    [Fact]
    public void Create_ShouldSizeTheCircleFromTheCard_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        // Two fifths of the card's height, which is what let the shape be read across the shop floor. The
        // card's width allows a bigger circle, so the height is what sets it.
        const double cardHeight = (215.9 - 12.7) / 2.0;
        const double expected = cardHeight * 0.42;

        layout
            .Elements.OfType<Model_LabelLotMarkElement>()
            .Select(mark => mark.DiameterMillimeters)
            .Should()
            .OnlyContain(diameter => Math.Abs(diameter - expected) < 0.001);
    }

    [Fact]
    public void Create_ShouldSizeTheCaptionFromTheCard_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        // Five and a half percent of the card's width in em: a caption that reads under the circle without
        // competing with the part number above it.
        var cardWidth = (279.4 - 12.7) / 4.0;
        var expectedCapHeight = cardWidth * 0.055 * 1467d / 2048d;

        layout
            .Elements.OfType<Model_LabelLotMarkElement>()
            .Select(mark => mark.CaptionCapHeightMillimeters)
            .Should()
            .OnlyContain(capHeight => capHeight.HasValue && Math.Abs(capHeight.Value - expectedCapHeight) < 0.001);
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
    public void Create_ShouldBoxEveryCardInItsOwnCutLines_WhenTheSheetIsBuilt()
    {
        var layout = CreateCard();

        var cutLines = layout.Elements.OfType<Model_LabelLineElement>().ToList();

        cutLines.Should().HaveCount(32, "a box of four lines around each of the eight cards");
        cutLines.Should().OnlyContain(line => line.IsDashed, "a cut line is a guide, not a rule");
        cutLines
            .Should()
            .OnlyContain(line => line.WidthMillimeters > 0 && line.HeightMillimeters > 0, "a zero-length cut line draws nothing");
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
