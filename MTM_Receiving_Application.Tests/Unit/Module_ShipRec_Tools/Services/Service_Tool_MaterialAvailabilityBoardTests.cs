using System.Globalization;
using System.Text.RegularExpressions;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_ShipRec_Tools.Data;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Settings;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Services;

public sealed class Service_Tool_MaterialAvailabilityBoardTests
{
    [Fact]
    public async Task GetBoardByLocationAsync_ShouldGroupCardsAndSortByEarliest_IncomingDate()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetMaterialAvailabilityCurrentStockAsync("RECV", null, "002"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualMaterialLocationRow>
                    {
                        new()
                        {
                            PartId = "PART-A",
                            PartDescription = "Part A",
                            WarehouseCode = "002",
                            LocationId = "RECV",
                            Quantity = 10,
                        },
                        new()
                        {
                            PartId = "PART-A",
                            PartDescription = "Part A",
                            WarehouseCode = "002",
                            LocationId = "A-02",
                            Quantity = 5,
                        },
                        new()
                        {
                            PartId = "PART-B",
                            PartDescription = "Part B",
                            WarehouseCode = "002",
                            LocationId = "RECV",
                            Quantity = 4,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync("RECV", null, "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-A",
                            PartDescription = "Part A",
                            WarehouseCode = "002",
                            PONumber = "PO-1001",
                            POLineNumber = "1",
                            OrderedQty = 100,
                            ReceivedQty = 40,
                            RemainingQty = 60,
                            LineDesiredReceiveDate = today.AddDays(12),
                        },
                        new()
                        {
                            PartId = "PART-B",
                            PartDescription = "Part B",
                            WarehouseCode = "002",
                            PONumber = "PO-1002",
                            POLineNumber = "2",
                            OrderedQty = 20,
                            ReceivedQty = 10,
                            RemainingQty = 10,
                            LinePromiseDate = today.AddDays(4),
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync("RECV", null, "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByLocationAsync("RECV", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().NotBeNull();
        result.Data.Should().HaveCount(2);
        result.Data![0].PartId.Should().Be("PART-B");
        result.Data[1].PartId.Should().Be("PART-A");
        result.Data[1].QuantityInSearchLocation.Should().Be(10);
        result.Data[1].CurrentLocations.Should().HaveCount(2);
        result.Data[1].IncomingRollup.OrderedQty.Should().Be(100);
        result.Data[1].IncomingRollup.ReceivedQty.Should().Be(40);
    }

    [Fact]
    public async Task GetBoardByLocationAsync_ShouldProjectOnHandAfterEachJob_InRunDateOrder()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetMaterialAvailabilityCurrentStockAsync("RECV", null, "002"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualMaterialLocationRow>
                    {
                        new() { PartId = "PART-A", LocationId = "RECV", WarehouseCode = "002", Quantity = 100 },
                        new() { PartId = "PART-A", LocationId = "A-02", WarehouseCode = "002", Quantity = 50 },
                        // Shipping and non-conforming material cannot be issued to a job.
                        new() { PartId = "PART-A", LocationId = "SHIP", WarehouseCode = "002", Quantity = 40 },
                        new() { PartId = "PART-A", LocationId = "NCM-HOLD", WarehouseCode = "002", Quantity = 30 },
                    }
                )
            );
        inforVisualMock
            .Setup(service => service.GetMaterialAvailabilityIncomingSupplyAsync("RECV", null, "002"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service => service.GetMaterialAvailabilityAssociatedPartRunsAsync("RECV", null, "002"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        // History: consumes nothing and carries no balance.
                        new()
                        {
                            InputPartNumber = "PART-A",
                            ComponentPartNumber = "PART-A",
                            AssociatedPartNumber = "PARENT-PAST",
                            IsPastJob = true,
                            CalcQty = 500,
                            NextDueToRunDate = today.AddDays(-30),
                            ScheduledStartDate = today.AddDays(-30),
                            UsageUm = "LB",
                        },
                        // Later job, listed first here so the ordering is what puts it last.
                        new()
                        {
                            InputPartNumber = "PART-A",
                            ComponentPartNumber = "PART-A",
                            AssociatedPartNumber = "PARENT-LATER",
                            CalcQty = 200,
                            NextDueToRunDate = today.AddDays(10),
                            ScheduledStartDate = today.AddDays(10),
                            UsageUm = "LB",
                        },
                        // Earlier job at 100 plus 10% scrap = 110 required.
                        new()
                        {
                            InputPartNumber = "PART-A",
                            ComponentPartNumber = "PART-A",
                            AssociatedPartNumber = "PARENT-SOON",
                            CalcQty = 100,
                            ScrapPercent = 10,
                            NextDueToRunDate = today.AddDays(5),
                            ScheduledStartDate = today.AddDays(5),
                            UsageUm = "LB",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByLocationAsync("RECV", "002", 30);

        result.IsSuccess.Should().BeTrue();
        var card = result.Data!.Single();
        var runs = card.AssociatedPartRuns;

        // Sorted by run date, oldest first.
        runs.Select(run => run.AssociatedPartNumber)
            .Should()
            .ContainInOrder("PARENT-PAST", "PARENT-SOON", "PARENT-LATER");

        // 150 usable on hand: the SHIP and NCM locations are excluded from the 220 total.
        runs[1].JobMaterialRequirement.Should().Be(110m);
        runs[1].RemainingOnHandAfterRun.Should().Be(40m);
        runs[1].IsRemainingOnHandNegative.Should().BeFalse();

        // The later job runs the remainder dry.
        runs[2].JobMaterialRequirement.Should().Be(200m);
        runs[2].RemainingOnHandAfterRun.Should().Be(-160m);
        runs[2].IsRemainingOnHandNegative.Should().BeTrue();

        // The past job is history: no requirement, no balance, and it does not consume.
        runs[0].HasJobMaterialRequirement.Should().BeFalse();
        runs[0].RemainingOnHandAfterRun.Should().BeNull();
        runs[0].JobMaterialRequirementDisplay.Should().BeEmpty();
        runs[0].RemainingOnHandAfterRunDisplay.Should().BeEmpty();
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldCreateCard_WhenPositiveLocationsDoNotExist()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-ZERO"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-ZERO",
                        Description = "Zero Quantity Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-ZERO", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-ZERO", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-ZERO", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-ZERO", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].PartId.Should().Be("PART-ZERO");
        result.Data[0].PartDescription.Should().Be("Zero Quantity Part");
        result.Data[0].CurrentLocations.Should().BeEmpty();
        result.Data[0].TotalPositiveQuantity.Should().Be(0);
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldUseBlanketLastReceivedDate_InUpcomingDates()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var blanketDate = DateTime.Today.AddDays(-2);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-BLANKET"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-BLANKET",
                        Description = "Blanket Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-BLANKET", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-BLANKET", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-BLANKET",
                            PartDescription = "Blanket Part",
                            WarehouseCode = "002",
                            PONumber = "PO-BLK-1",
                            POLineNumber = "1",
                            OrderedQty = 50,
                            ReceivedQty = 30,
                            RemainingQty = 20,
                            FreeOnBoard = "Blanket",
                            IsBlanketOrder = true,
                            LineLastReceivedDate = blanketDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-BLANKET", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-BLANKET", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].UpcomingDates.Should().ContainSingle();
        result.Data[0].UpcomingDates[0].Label.Should().Be("Last received on");
        result.Data[0].UpcomingDates[0].Date.Should().Be(blanketDate.Date);
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldUseBlanketPromiseDate_WhenNoReceiptExists()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var promiseDate = DateTime.Today.AddDays(12);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-BLANKET-NORECEIPT"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-BLANKET-NORECEIPT",
                        Description = "Blanket Part Without Receipt",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(
                    null,
                    "PART-BLANKET-NORECEIPT",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(
                    null,
                    "PART-BLANKET-NORECEIPT",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-BLANKET-NORECEIPT",
                            PartDescription = "Blanket Part Without Receipt",
                            WarehouseCode = "002",
                            PONumber = "PO-BLK-2",
                            POLineNumber = "1",
                            OrderedQty = 100,
                            ReceivedQty = 0,
                            RemainingQty = 100,
                            FreeOnBoard = "Blanket",
                            IsBlanketOrder = true,
                            HeaderPromiseDate = promiseDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(
                    null,
                    "PART-BLANKET-NORECEIPT",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-BLANKET-NORECEIPT", "002", 30);

        result.IsSuccess.Should().BeTrue();
        var card = result.Data![0];

        card.HasIncomingSupply.Should().BeTrue();
        card.UpcomingDates.Should().ContainSingle();
        card.UpcomingDates[0].Label.Should().Be("PO promise delivery");
        card.UpcomingDates[0].Date.Should().Be(promiseDate.Date);
        card.HasConfirmedDelivery.Should().BeTrue();
        card.ConfirmedDeliveryDisplay.Should().Be($"Confirmed: {promiseDate:MM/dd/yyyy}");
        card.IncomingLines.Should().ContainSingle();
        card.IncomingLines[0].Date.Should().Be(promiseDate.Date);
        card.IncomingLines[0].DeliveryConfidence.Should().Be("Confirmed");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldKeep_IncomingRollupWithoutUsingOrderDateAsDelivery()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var orderDate = DateTime.Today.AddDays(-10);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-NODATE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-NODATE",
                        Description = "Undated Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-NODATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-NODATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-NODATE",
                            PartDescription = "Undated Part",
                            WarehouseCode = "002",
                            PONumber = "PO-2001",
                            POLineNumber = "1",
                            OrderedQty = 30,
                            ReceivedQty = 5,
                            RemainingQty = 25,
                            OrderDate = orderDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-NODATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-NODATE", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].HasIncomingSupply.Should().BeTrue();
        result.Data[0].IncomingRollup.POLineCount.Should().Be(1);
        result.Data[0].UpcomingDates.Should().BeEmpty();
        result.Data[0].HasDeliveryDate.Should().BeFalse();
        result.Data[0].IncomingLines.Should().ContainSingle();
        result.Data[0].IncomingLines[0].Date.Should().BeNull();
        result.Data[0].IncomingLines[0].DateDisplay.Should().Be("No delivery date on the PO");
        result.Data[0].IncomingLines[0].DateLabel.Should().Be("No delivery date");
        result.Data[0].NextDateSummary.Should().Contain("no qualifying due dates");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldShowConfirmedAndRequestedDeliverySeparately_WhenBothDatesArePresent()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;
        var confirmedDate = today.AddDays(10);
        var requestedDate = today.AddDays(45);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-DUALDATE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-DUALDATE",
                        Description = "Dual Date Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-DUALDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-DUALDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-DUALDATE",
                            PartDescription = "Dual Date Part",
                            WarehouseCode = "002",
                            PONumber = "PO-4001",
                            POLineNumber = "1",
                            OrderedQty = 12,
                            ReceivedQty = 0,
                            RemainingQty = 12,
                            LinePromiseDate = confirmedDate,
                        },
                        new()
                        {
                            PartId = "PART-DUALDATE",
                            PartDescription = "Dual Date Part",
                            WarehouseCode = "002",
                            PONumber = "PO-4002",
                            POLineNumber = "1",
                            OrderedQty = 8,
                            ReceivedQty = 0,
                            RemainingQty = 8,
                            HeaderDesiredReceiveDate = requestedDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-DUALDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-DUALDATE", "002", 30);

        result.IsSuccess.Should().BeTrue();
        var card = result.Data![0];

        card.HasConfirmedDelivery.Should().BeTrue();
        card.ConfirmedDeliveryDisplay.Should().Be($"Confirmed: {confirmedDate:MM/dd/yyyy}");
        card.HasRequestedDelivery.Should().BeTrue();
        card.RequestedDeliveryDisplay.Should()
            .Be($"Requested: {requestedDate:MM/dd/yyyy} (beyond 30-day highlight)");
        card.HasDeliveryDate.Should().BeTrue();

        card.IncomingLines.Should().HaveCount(2);
        card.IncomingLines[0].DeliveryConfidence.Should().Be("Confirmed");
        card.IncomingLines[0].IsOutsideHighlightWindow.Should().BeFalse();
        card.IncomingLines[0].HasStatusNote.Should().BeFalse();
        card.IncomingLines[1].DeliveryConfidence.Should().Be("Requested");
        card.IncomingLines[1].IsOutsideHighlightWindow.Should().BeTrue();
        card.IncomingLines[1].StatusNoteDisplay.Should().Be("Beyond highlight window");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldMarkPastRequestedDelivery_AsOverdue()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;
        var overdueDate = today.AddDays(-3);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-LATEDELIVERY"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-LATEDELIVERY",
                        Description = "Late Delivery Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-LATEDELIVERY", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-LATEDELIVERY", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-LATEDELIVERY",
                            PartDescription = "Late Delivery Part",
                            WarehouseCode = "002",
                            PONumber = "PO-4101",
                            POLineNumber = "1",
                            OrderedQty = 5,
                            ReceivedQty = 0,
                            RemainingQty = 5,
                            LineDesiredReceiveDate = overdueDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(
                    null,
                    "PART-LATEDELIVERY",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-LATEDELIVERY", "002", 30);

        result.IsSuccess.Should().BeTrue();
        var card = result.Data![0];

        card.HasConfirmedDelivery.Should().BeFalse();
        card.HasRequestedDelivery.Should().BeTrue();
        card.RequestedDeliveryDisplay.Should()
            .Be($"Requested: {overdueDate:MM/dd/yyyy} (overdue 3 days)");
        card.IncomingLines.Should().ContainSingle();
        card.IncomingLines[0].IsOverdue.Should().BeTrue();
        card.IncomingLines[0].StatusNoteDisplay.Should().Be("Overdue by 3 days");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldUseOpenPoDateEven_WhenItFallsOutsideSelectedWindow()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var lastShipmentDate = DateTime.Today.AddDays(-14);
        var futurePromiseDate = DateTime.Today.AddDays(45);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-LASTSHIP"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-LASTSHIP",
                        Description = "Recent Shipment Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-LASTSHIP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-LASTSHIP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-LASTSHIP",
                            PartDescription = "Recent Shipment Part",
                            WarehouseCode = "002",
                            PONumber = "PO-3001",
                            POLineNumber = "1",
                            OrderedQty = 40,
                            ReceivedQty = 15,
                            RemainingQty = 25,
                            LinePromiseDate = futurePromiseDate,
                            LineLastReceivedDate = lastShipmentDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-LASTSHIP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-LASTSHIP", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].HasIncomingSupply.Should().BeTrue();
        result.Data[0].IncomingRollup.POLineCount.Should().Be(1);
        result.Data[0].UpcomingDates.Should().ContainSingle();
        result.Data[0].UpcomingDates[0].Label.Should().Be("Line promise delivery");
        result.Data[0].UpcomingDates[0].Date.Should().Be(futurePromiseDate.Date);
        result.Data[0].NextDateSummary.Should().Contain("Line promise delivery");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldUseLinePromiseShip_WhenLinePromiseDeliveryIsMissing()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var promiseShipDate = DateTime.Today.AddDays(8);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-SHIPDATE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-SHIPDATE",
                        Description = "Ship Date Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-SHIPDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-SHIPDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-SHIPDATE",
                            PartDescription = "Ship Date Part",
                            WarehouseCode = "002",
                            PONumber = "PO-3010",
                            POLineNumber = "1",
                            OrderedQty = 20,
                            ReceivedQty = 0,
                            RemainingQty = 20,
                            LinePromiseShipDate = promiseShipDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-SHIPDATE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-SHIPDATE", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].UpcomingDates.Should().ContainSingle();
        result.Data[0].UpcomingDates[0].Label.Should().Be("Line promise ship");
        result.Data[0].UpcomingDates[0].Date.Should().Be(promiseShipDate.Date);
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldKeepThreeOpenPosVisible_ForMmc000744()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var firstPromiseDeliveryDate = new DateTime(2026, 04, 22);
        var secondPromiseShipDate = new DateTime(2026, 04, 24);
        var thirdOrderDate = new DateTime(2026, 04, 28);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("MMC000744"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "MMC000744",
                        Description = "MMC000744 Regression Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "MMC000744", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "MMC000744", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "MMC000744",
                            PartDescription = "MMC000744 Regression Part",
                            WarehouseCode = "002",
                            PONumber = "PO-74401",
                            POLineNumber = "1",
                            OrderedQty = 10,
                            ReceivedQty = 0,
                            RemainingQty = 10,
                            LinePromiseDate = firstPromiseDeliveryDate,
                        },
                        new()
                        {
                            PartId = "MMC000744",
                            PartDescription = "MMC000744 Regression Part",
                            WarehouseCode = "002",
                            PONumber = "PO-74402",
                            POLineNumber = "2",
                            OrderedQty = 20,
                            ReceivedQty = 0,
                            RemainingQty = 20,
                            LinePromiseShipDate = secondPromiseShipDate,
                        },
                        new()
                        {
                            PartId = "MMC000744",
                            PartDescription = "MMC000744 Regression Part",
                            WarehouseCode = "002",
                            PONumber = "PO-74403",
                            POLineNumber = "3",
                            OrderedQty = 30,
                            ReceivedQty = 0,
                            RemainingQty = 30,
                            OrderDate = thirdOrderDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "MMC000744", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("MMC000744", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();

        var card = result.Data![0];
        card.HasIncomingSupply.Should().BeTrue();
        card.IncomingRollup.PurchaseOrderCount.Should().Be(3);
        card.IncomingRollup.POLineCount.Should().Be(3);
        card.IncomingLines.Should().HaveCount(3);
        card.UpcomingDates.Should().HaveCount(2);

        card.IncomingLines[0].PurchaseOrderLineDisplay.Should().Be("PO-74401 / Line 1");
        card.IncomingLines[0].DateLabel.Should().Be("Line promise delivery");
        card.IncomingLines[0].Date.Should().Be(firstPromiseDeliveryDate.Date);
        card.IncomingLines[0].DeliveryConfidence.Should().Be("Confirmed");

        card.IncomingLines[1].PurchaseOrderLineDisplay.Should().Be("PO-74402 / Line 2");
        card.IncomingLines[1].DateLabel.Should().Be("Line promise ship");
        card.IncomingLines[1].Date.Should().Be(secondPromiseShipDate.Date);
        card.IncomingLines[1].DeliveryConfidence.Should().Be("Confirmed");

        card.IncomingLines[2].PurchaseOrderLineDisplay.Should().Be("PO-74403 / Line 3");
        card.IncomingLines[2].DateLabel.Should().Be("No delivery date");
        card.IncomingLines[2].Date.Should().BeNull();
        card.IncomingLines[2].DateDisplay.Should().Be("No delivery date on the PO");

        card.HasConfirmedDelivery.Should().BeTrue();
        card.ConfirmedDeliveryDisplay.Should().Contain("Confirmed: 04/22/2026");
        card.HasRequestedDelivery.Should().BeFalse();

        card.NextDateSummary.Should().Contain("Line promise delivery");
        card.NextDateSummary.Should().Contain("04/22/2026");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldKeep_AssociatedPartRunsVisibleOutsideSelectedWindow()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-COMP"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-COMP",
                        Description = "Component Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-COMP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-COMP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-COMP", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-COMP",
                            AssociatedPartNumber = "ASSY-10",
                            AssociatedPartDescription = "Assembly 10",
                            NextDueToRunDate = today.AddDays(10),
                            ScheduledStartDate = today.AddDays(10),
                            ScheduledFinishDate = today.AddDays(12),
                            IsFutureOrTodayRun = true,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "M",
                            WorkOrderBaseId = "1001",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                        new()
                        {
                            InputPartNumber = "PART-COMP",
                            AssociatedPartNumber = "ASSY-45",
                            AssociatedPartDescription = "Assembly 45",
                            NextDueToRunDate = today.AddDays(45),
                            ScheduledStartDate = today.AddDays(45),
                            ScheduledFinishDate = today.AddDays(47),
                            IsFutureOrTodayRun = true,
                            NextDueDateSource = "WORK_ORDER.SCHED_START_DATE",
                            WorkOrderType = "M",
                            WorkOrderBaseId = "1002",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-COMP", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().HaveCount(2);
        result.Data[0].AssociatedPartRuns[0].AssociatedPartNumber.Should().Be("ASSY-10");
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("Future Run");
        result.Data[0].AssociatedPartRuns[0].HasOutsideWindowHint.Should().BeFalse();
        result.Data[0].AssociatedPartRuns[1].AssociatedPartNumber.Should().Be("ASSY-45");
        result.Data[0].AssociatedPartRuns[1].RunTimingLabel.Should().Be("Future Run");
        result.Data[0].AssociatedPartRuns[1].HasOutsideWindowHint.Should().BeTrue();
        result
            .Data[0]
            .AssociatedPartRuns[1]
            .OutsideWindowHintDisplay.Should()
            .Be("beyond 30-day highlight");
        result.Data[0].NextDateSummary.Should().Contain("ASSY-10");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldUseScheduledStartDateAndCurrentRunLabel_WhenJobIsRunning()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var startDate = DateTime.Today.AddDays(-1);
        var finishDate = DateTime.Today.AddDays(2);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-RUNNING"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-RUNNING",
                        Description = "Running Job Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-RUNNING", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-RUNNING", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-RUNNING", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-RUNNING",
                            AssociatedPartNumber = "ASSY-RUNNING",
                            AssociatedPartDescription = "Assembly Running",
                            NextDueToRunDate = startDate,
                            ScheduledStartDate = startDate,
                            ScheduledFinishDate = finishDate,
                            IsFutureOrTodayRun = false,
                            IsCurrentlyRunning = true,
                            IsPastJob = false,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "M",
                            WorkOrderBaseId = "70352",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-RUNNING", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("Currently Running");
        result
            .Data[0]
            .AssociatedPartRuns[0]
            .NextRunDateDisplay.Should()
            .Be(startDate.ToString("MM/dd/yyyy"));
        result
            .Data[0]
            .AssociatedPartRuns[0]
            .ScheduledFinishDateDisplay.Should()
            .Be(finishDate.ToString("MM/dd/yyyy"));
        result.Data[0].NextRunSummaryDisplay.Should().Contain("Currently Running:");
        result.Data[0].NextRunSummaryDisplay.Should().Contain(startDate.ToString("MM/dd/yyyy"));
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldKeepAssociatedPartsVisible_WhenNoScheduledRunDateExists()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-NOSCHEDULE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-NOSCHEDULE",
                        Description = "No Schedule Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-NOSCHEDULE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-NOSCHEDULE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(
                    null,
                    "PART-NOSCHEDULE",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-NOSCHEDULE",
                            AssociatedPartNumber = "ASSY-NOSCHEDULE",
                            AssociatedPartDescription = "Assembly Without Scheduled Run",
                            NextDueToRunDate = null,
                            ScheduledStartDate = null,
                            ScheduledFinishDate = null,
                            IsFutureOrTodayRun = false,
                            WorkOrderBaseId = "WO-WO-70352",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-NOSCHEDULE", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("No scheduled job");
        result.Data[0].AssociatedPartRuns[0].NextRunDateDisplay.Should().Be("No scheduled date");
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be("WO-070352");
        result.Data[0].NextDateSummary.Should().Contain("No scheduled job");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldFormatAssociatedWorkOrderUsing_InforVisualEntryFormat()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-WOFORMAT"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-WOFORMAT",
                        Description = "Work Order Format Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-WOFORMAT", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-WOFORMAT", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-WOFORMAT", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-WOFORMAT",
                            AssociatedPartNumber = "ASSY-WO",
                            AssociatedPartDescription = "Assembly Work Order",
                            NextDueToRunDate = today.AddDays(1),
                            ScheduledStartDate = today.AddDays(1),
                            ScheduledFinishDate = today.AddDays(3),
                            IsFutureOrTodayRun = true,
                            NextDueDateSource = "WORK_ORDER.SCHED_START_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = "WO-WO-70016",
                            WorkOrderLotId = "1",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-WOFORMAT", "002", null);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be("WO-070016");
    }

    [Theory]
    [InlineData("WO-CO-048999", "WO-048999")]
    [InlineData("CO-048999", "WO-048999")]
    [InlineData("PO-048999", "WO-048999")]
    public async Task GetBoardByPartAsync_ShouldStripMixedNonWorkOrderPrefixes_FromDisplayedWorkOrder(
        string rawWorkOrderBaseId,
        string expectedDisplay
    )
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-MIXEDPREFIX"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-MIXEDPREFIX",
                        Description = "Mixed Prefix Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-MIXEDPREFIX", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-MIXEDPREFIX", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(
                    null,
                    "PART-MIXEDPREFIX",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-MIXEDPREFIX",
                            AssociatedPartNumber = "ASSY-MIXED",
                            AssociatedPartDescription = "Assembly Mixed Prefix",
                            NextDueToRunDate = today.AddDays(1),
                            ScheduledStartDate = today.AddDays(1),
                            ScheduledFinishDate = today.AddDays(2),
                            IsFutureOrTodayRun = true,
                            NextDueDateSource = "WORK_ORDER.SCHED_START_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = rawWorkOrderBaseId,
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-MIXEDPREFIX", "002", null);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be(expectedDisplay);
        result.Data[0].NextDateSummary.Should().Contain(expectedDisplay);
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldPreferLatestHistoricalRun_WhenNoFutureRunExists()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var olderRunDate = new DateTime(2013, 11, 12);
        var latestRunDate = new DateTime(2025, 12, 08);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("MMC0001146"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "MMC0001146",
                        Description = "Pre-Build, Coil, 20Ga X 35.000",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "MMC0001146",
                            AssociatedPartNumber = "926544",
                            AssociatedPartDescription = "Panel, Back 36-39 NICS 3-3PT",
                            NextDueToRunDate = olderRunDate,
                            ScheduledStartDate = olderRunDate,
                            ScheduledFinishDate = olderRunDate.AddDays(2),
                            IsFutureOrTodayRun = false,
                            IsPastJob = true,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "M",
                            WorkOrderBaseId = "926544",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 10,
                            RequirementPieceNo = 1,
                        },
                        new()
                        {
                            InputPartNumber = "MMC0001146",
                            AssociatedPartNumber = "926544",
                            AssociatedPartDescription = "Panel, Back 36-39 NICS 3-3PT",
                            NextDueToRunDate = latestRunDate,
                            ScheduledStartDate = latestRunDate,
                            ScheduledFinishDate = latestRunDate.AddDays(1),
                            IsFutureOrTodayRun = false,
                            IsPastJob = true,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "M",
                            WorkOrderBaseId = "926544",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 20,
                            RequirementPieceNo = 1,
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("MMC0001146", "002", null);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].AssociatedPartNumber.Should().Be("926544");
        result.Data[0].AssociatedPartRuns[0].NextDueToRunDate.Should().Be(latestRunDate.Date);
        result.Data[0].AssociatedPartRuns[0].IsFutureOrTodayRun.Should().BeFalse();
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("Past Job");
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be("WO-926544");
        result.Data[0].NextDateSummary.Should().Contain("Past Job:");
        result.Data[0].NextDateSummary.Should().Contain("12/08/2025");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldPreferOpenDemand_WithoutScheduleOverClosedHistory()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-OPENDEMAND"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-OPENDEMAND",
                        Description = "Open Demand Component",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-OPENDEMAND", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-OPENDEMAND", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(
                    null,
                    "PART-OPENDEMAND",
                    "002"
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-OPENDEMAND",
                            AssociatedPartNumber = "ASSY-OPENDEMAND",
                            AssociatedPartDescription = "Open Demand Assembly",
                            NextDueToRunDate = today.AddDays(-200),
                            ScheduledStartDate = today.AddDays(-200),
                            ScheduledFinishDate = today.AddDays(-199),
                            IsFutureOrTodayRun = false,
                            IsOpenDemand = false,
                            IsPastJob = true,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = "WO-070001",
                            WorkOrderLotId = "1",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 10,
                            RequirementPieceNo = 1,
                        },
                        new()
                        {
                            InputPartNumber = "PART-OPENDEMAND",
                            AssociatedPartNumber = "ASSY-OPENDEMAND",
                            AssociatedPartDescription = "Open Demand Assembly",
                            NextDueToRunDate = today,
                            ScheduledStartDate = null,
                            ScheduledFinishDate = null,
                            IsFutureOrTodayRun = true,
                            IsOpenDemand = true,
                            IsPastJob = false,
                            NextDueDateSource = "REQUIREMENT.REQUIRED_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = "WO-075089",
                            WorkOrderLotId = "1",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 10,
                            RequirementPieceNo = 1,
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-OPENDEMAND", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be("WO-075089");
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("Due Today");
        result.Data[0].NextDateSummary.Should().Contain("Due Today:");
        result.Data[0].NextDateSummary.Should().NotContain("Past Job");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldLabelOpenPastDueDemand_AsOverdue()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var today = DateTime.Today;

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-OVERDUE"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-OVERDUE",
                        Description = "Overdue Demand Component",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-OVERDUE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-OVERDUE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-OVERDUE", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "PART-OVERDUE",
                            AssociatedPartNumber = "ASSY-OVERDUE",
                            AssociatedPartDescription = "Overdue Assembly",
                            NextDueToRunDate = today.AddDays(-1),
                            ScheduledStartDate = today.AddDays(-1),
                            ScheduledFinishDate = today.AddDays(-1),
                            IsFutureOrTodayRun = false,
                            IsOpenDemand = false,
                            IsPastJob = true,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = "WO-070002",
                            WorkOrderLotId = "1",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 10,
                            RequirementPieceNo = 1,
                        },
                        new()
                        {
                            InputPartNumber = "PART-OVERDUE",
                            AssociatedPartNumber = "ASSY-OVERDUE",
                            AssociatedPartDescription = "Overdue Assembly",
                            NextDueToRunDate = today.AddDays(-3),
                            ScheduledStartDate = today.AddDays(-3),
                            ScheduledFinishDate = today.AddDays(-2),
                            IsFutureOrTodayRun = false,
                            IsOpenDemand = true,
                            IsPastJob = false,
                            NextDueDateSource = "OPERATION.SCHED_START_DATE",
                            WorkOrderType = "W",
                            WorkOrderBaseId = "WO-074826",
                            WorkOrderLotId = "1",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            OperationSeqNo = 19,
                            RequirementPieceNo = 1,
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-OVERDUE", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].AssociatedPartRuns.Should().ContainSingle();
        result.Data[0].AssociatedPartRuns[0].WorkOrderDisplay.Should().Be("WO-074826");
        result.Data[0].AssociatedPartRuns[0].RunTimingLabel.Should().Be("Overdue");
        result.Data[0].NextDateSummary.Should().Contain("Overdue:");
        result.Data[0].NextDateSummary.Should().Contain(
            today.AddDays(-3).ToString("MM/dd/yyyy")
        );
    }














    [Fact]
    public async Task GetBoardByPartAsync_ShouldSeparateRequiredPartCount_FromEstimatedCoilUse()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var runDate = new DateTime(2026, 04, 20);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("MMC0001146"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart { PartID = "MMC0001146", Description = "Coil Stock" }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualMaterialLocationRow>
                    {
                        new()
                        {
                            PartId = "MMC0001146",
                            PartDescription = "Coil Stock",
                            WarehouseCode = "002",
                            LocationId = "RECV",
                            Quantity = 90,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualIncomingSupplyRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "MMC0001146", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualAssociatedPartRunRow>
                    {
                        new()
                        {
                            InputPartNumber = "MMC0001146",
                            InputPartDescription = "Coil Stock",
                            ComponentPartNumber = "MMC0001146",
                            AssociatedPartNumber = "A66-17608-000",
                            AssociatedPartDescription = "Parent Assembly",
                            WorkOrderType = "WO",
                            WorkOrderBaseId = "70016",
                            WorkOrderLotId = "0",
                            WorkOrderSplitId = "0",
                            WorkOrderSubId = "0",
                            WorkOrderStatus = "R",
                            WorkOrderStatusEffectiveDate = runDate.AddDays(-1),
                            OperationSeqNo = 20,
                            NextDueToRunDate = runDate,
                            IsFutureOrTodayRun = true,
                            NextDueDateSource = "Requirement required date",
                            RequiredDate = runDate,
                            QtyPer = 12.85M,
                            CalcQty = 57825,
                            ScrapPercent = 10,
                            UsageUm = "LBS",
                            OperationType = "STAMP",
                            ResourceId = "PRESS-01",
                        },
                    }
                )
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("MMC0001146", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        var card = result.Data![0];
        var primaryRun = card.PrimaryAssociatedPartRun;

        primaryRun.Should().NotBeNull();
        primaryRun!.RequiredPartsQuantity.Should().Be(4500);
        primaryRun.EstimatedCoilUse.Should().Be(63607.5M);
        primaryRun.NormalizedUsageUnitOfMeasure.Should().Be("Pounds");
        card.HasEstimatedCoilUseRisk.Should().BeTrue();
        card.EstimatedCoilUseRiskText.Should().Contain("exceeds on hand");
        card.NextRunSummaryDisplay.Should().Contain("WO-070016");
        card.NextRunSummaryDisplay.Should().Contain("Required Parts: 4,500");
        card.NextRunSummaryDisplay.Should().Contain("Estimated Coil Use: 63,608 Pounds");
    }

    [Fact]
    public async Task GetBoardByPartAsync_ShouldBuild_IncomingDetailLinesForModal()
    {
        var inforVisualMock = new Mock<IService_InforVisual>();
        var promiseDate = new DateTime(2026, 04, 18);

        inforVisualMock
            .Setup(service => service.GetPartByIDAsync("PART-DETAIL"))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<Model_InforVisualPart?>(
                    new Model_InforVisualPart
                    {
                        PartID = "PART-DETAIL",
                        Description = "Incoming Detail Part",
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityCurrentStockAsync(null, "PART-DETAIL", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualMaterialLocationRow>())
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityIncomingSupplyAsync(null, "PART-DETAIL", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualIncomingSupplyRow>
                    {
                        new()
                        {
                            PartId = "PART-DETAIL",
                            PartDescription = "Incoming Detail Part",
                            WarehouseCode = "002",
                            PONumber = "PO-777",
                            POLineNumber = "2",
                            VendorName = "Metro Steel",
                            OrderedQty = 150,
                            ReceivedQty = 60,
                            RemainingQty = 90,
                            LinePromiseDate = promiseDate,
                        },
                    }
                )
            );
        inforVisualMock
            .Setup(service =>
                service.GetMaterialAvailabilityAssociatedPartRunsAsync(null, "PART-DETAIL", "002")
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new List<Model_InforVisualAssociatedPartRunRow>())
            );

        var service = new Service_Tool_MaterialAvailabilityBoard(
            inforVisualMock.Object,
            new Mock<IService_LoggingUtility>().Object,
            CreateReceiptsDao()
        );

        var result = await service.GetBoardByPartAsync("PART-DETAIL", "002", 30);

        result.IsSuccess.Should().BeTrue();
        result.Data.Should().ContainSingle();
        result.Data![0].HasIncomingDetails.Should().BeTrue();
        result.Data[0].IncomingLines.Should().ContainSingle();
        result.Data[0].IncomingLines[0].VendorName.Should().Be("Metro Steel");
        result.Data[0].IncomingLines[0].PurchaseOrderLineDisplay.Should().Be("PO-777 / Line 2");
        result.Data[0].IncomingLines[0].DateDisplay.Should().Be("04/18/2026");
    }


    /// <summary>
    /// Receipt-count DAO stub. Tests that never print a transaction sheet get an empty lookup.
    /// </summary>
    private static Dao_Tool_MaterialAvailabilityReceipts CreateReceiptsDao(
        IReadOnlyDictionary<string, int>? counts = null,
        bool shouldFail = false
    )
    {
        var dao = new Mock<Dao_Tool_MaterialAvailabilityReceipts>("Server=172.16.1.104;Database=test;");
        dao.Setup(receipts =>
                receipts.GetReceivedLabelCountsAsync(It.IsAny<DateTime>(), It.IsAny<DateTime>())
            )
            .ReturnsAsync(() =>
                shouldFail
                    ? Model_Dao_Result_Factory.Failure<Dictionary<string, int>>("lookup failed")
                    : Model_Dao_Result_Factory.Success(
                        new Dictionary<string, int>(
                            counts ?? new Dictionary<string, int>(),
                            StringComparer.OrdinalIgnoreCase
                        )
                    )
            );

        return dao.Object;
    }
}
