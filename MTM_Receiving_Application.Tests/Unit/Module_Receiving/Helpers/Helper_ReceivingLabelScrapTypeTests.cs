using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public sealed class Helper_ReceivingLabelScrapTypeTests
{
    [Fact]
    public async Task ApplyAsync_ShouldFillTheScrapType_WhenThePartCarriesOne()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync("961614"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart { PartID = "961614", ScrapType = "No Lube Oil" }
                )
            );

        var tags = await Helper_ReceivingLabelScrapType.ApplyAsync(
            inforVisual.Object,
            (Model_ReceivingLabelContent[])[Tag("961614")]
        );

        tags[0].ScrapType.Should().Be("No Lube Oil");
    }

    [Fact]
    public async Task ApplyAsync_ShouldAskOncePerPart_WhenSeveralTagsShareIt()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync(It.IsAny<string>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart { ScrapType = "No Lube Oil" }
                )
            );

        var tags = await Helper_ReceivingLabelScrapType.ApplyAsync(
            inforVisual.Object,
            (Model_ReceivingLabelContent[])[Tag("961614"), Tag("961614"), Tag("961614")]
        );

        tags.Should().OnlyContain(tag => tag.ScrapType == "No Lube Oil");
        inforVisual.Verify(service => service.GetPartByIDAsync("961614"), Times.Once);
    }

    [Fact]
    public async Task ApplyAsync_ShouldLeaveTheTagAlone_WhenThePartsRecordHasNoScrapType()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync(It.IsAny<string>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart { ScrapType = "  " }
                )
            );

        var tags = await Helper_ReceivingLabelScrapType.ApplyAsync(
            inforVisual.Object,
            (Model_ReceivingLabelContent[])[Tag("961614")]
        );

        tags[0].ScrapType.Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyAsync_ShouldStillPrint_WhenTheLookupFails()
    {
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetPartByIDAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("Infor Visual is unavailable."));

        var tags = await Helper_ReceivingLabelScrapType.ApplyAsync(
            inforVisual.Object,
            (Model_ReceivingLabelContent[])[Tag("TEST-961614")]
        );

        tags.Should().ContainSingle();
        tags[0].ScrapType.Should().BeEmpty();
    }

    [Fact]
    public async Task ApplyAsync_ShouldReturnTheTagsUntouched_WhenThereIsNoInforVisualService()
    {
        var tags = new List<Model_ReceivingLabelContent> { Tag("961614") };

        var filled = await Helper_ReceivingLabelScrapType.ApplyAsync(null, tags);

        filled.Should().BeSameAs(tags);
    }

    private static Model_ReceivingLabelContent Tag(string partId) =>
        new()
        {
            PartId = partId,
            Quantity = 2400,
            TransactionDate = new DateTime(2026, 12, 8),
        };
}
