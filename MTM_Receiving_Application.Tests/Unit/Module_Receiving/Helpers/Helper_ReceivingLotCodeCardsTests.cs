using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// The cards a run of marked lots needs: one per lot number rather than one per label, carrying the part
/// numbers the lot covers and the marking the tag itself prints.
/// </summary>
public sealed class Helper_ReceivingLotCodeCardsTests
{
    [Fact]
    public void Build_ShouldMakeOneCardPerLot_WhenTwoSkidsShareOneHeat()
    {
        var loads = new List<Model_ReceivingLoad>
        {
            CreateLoad("MMC0000848", "XRC123"),
            CreateLoad("MMC0000848", "XRC123"),
            CreateLoad("MMC0000900", "XRC999"),
        };

        var cards = Helper_ReceivingLotCodeCards.Build(loads);

        cards.Should().HaveCount(2);
        cards[0].LotNumber.Should().Be("XRC123");
        cards[1].LotNumber.Should().Be("XRC999");
    }

    [Fact]
    public void Build_ShouldNameEveryPart_WhenOneLotCoversTwoParts()
    {
        var cards = Helper_ReceivingLotCodeCards.Build(
            (Model_ReceivingLoad[])[CreateLoad("AAA111", "XRC123"), CreateLoad("BBB222", "XRC123")]
        );

        cards.Should().ContainSingle();
        cards[0].PartId.Should().Be("AAA111, BBB222");
    }

    [Fact]
    public void Build_ShouldCarryTheMarking_WhenTheLotHasOne()
    {
        var load = CreateLoad("MMC0000848", "XRC123");
        load.HeatShapeCode = "\u25CF";
        load.HeatColorCode = "BLUE";

        var card = Helper_ReceivingLotCodeCards.Build((Model_ReceivingLoad[])[load]).Single();

        card.HasLotMark.Should().BeTrue();
        card.LotMarkGlyph.Should().Be("\u25CF");
        card.LotMarkCaption.Should().Contain("Blue");
    }

    [Fact]
    public void Build_ShouldLeaveTheLotOut_WhenTheRowCarriesNoLotNumber()
    {
        var cards = Helper_ReceivingLotCodeCards.Build((Model_ReceivingLoad[])[CreateLoad("MMC0000848", "  ")]);

        cards.Should().BeEmpty("a card without a lot number names nothing");
    }

    private static Model_ReceivingLoad CreateLoad(string partId, string heatLotNumber) =>
        new()
        {
            PartID = partId,
            WeightQuantity = 100m,
            ReceivedDate = new DateTime(2026, 12, 9, 8, 0, 0),
            UnitOfMeasure = "LBS",
            HeatLotNumber = heatLotNumber,
        };
}
