using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The lot code card window turns the ticked labels into card sheets, one row per lot with its own sheet
/// count, and sends the Heat / Lot Markings report after them only when it is asked for and only when the
/// cards actually went out.
/// </summary>
public sealed class ViewModel_Receiving_LotCodeCardsTests
{
    [Fact]
    public void Initialize_ShouldMakeOneRowPerLot_WhenTwoLabelsShareAHeat()
    {
        var viewModel = CreateViewModel();

        viewModel.Initialize((Model_ReceivingLoad[])[Load("MMC0000848", "XRC123"), Load("MMC0000848", "XRC123"), Load("MMC0000900", "XRC999")]);

        viewModel.Rows.Should().HaveCount(2);
        viewModel.LotCountText.Should().Be("2 lot(s)");
        viewModel.SheetCountText.Should().Be("2 sheet(s)", "each lot opens on one sheet");
        viewModel.CanPrint.Should().BeTrue();
    }

    [Fact]
    public void Initialize_ShouldOpenTheReportRangeOnTheDaysTheLabelsCover_WhenTheRowsAreDated()
    {
        var viewModel = CreateViewModel();

        viewModel.Initialize((Model_ReceivingLoad[])[Load("MMC0000848", "XRC123")]);

        viewModel.ReportFromDate!.Value.Date.Should().Be(new DateTime(2026, 12, 9));
        viewModel.ReportToDate!.Value.Date.Should().Be(new DateTime(2026, 12, 9));
        viewModel.ReportRangeText.Should().Be("Date range: 12/09/2026 – 12/09/2026");
    }

    [Fact]
    public void Sheets_ShouldHoldBetweenOneAndTwenty_WhenTheOperatorTypesOutsideTheRange()
    {
        var row = new Model_ReceivingLotCodeCardRow(
            new Model_LotCodeCardContent { PartId = "MMC0000848", LotNumber = "XRC123" }
        );

        row.Sheets = 0;
        row.Sheets.Should().Be(Model_ReceivingLotCodeCardRow.MinimumSheets);

        row.Sheets = 99;
        row.Sheets.Should().Be(Model_ReceivingLotCodeCardRow.MaximumSheets);
    }

    [Fact]
    public void Sheets_ShouldFallBackToOne_WhenTheBoxIsLeftEmpty()
    {
        var row = new Model_ReceivingLotCodeCardRow(
            new Model_LotCodeCardContent { PartId = "MMC0000848", LotNumber = "XRC123" }
        )
        {
            Sheets = double.NaN,
        };

        row.Sheets.Should().Be(Model_ReceivingLotCodeCardRow.MinimumSheets);
        row.WholeSheets.Should().Be(1);
    }

    [Fact]
    public async Task PrintAsync_ShouldSendOneSheetPerCountedSheet_WhenTheOperatorPrints()
    {
        var printing = new Mock<IService_LabelPrinting>();
        IReadOnlyList<Model_LotCodeCardContent>? sent = null;

        printing
            .Setup(service =>
                service.PreviewLotCodeCardSheetsAsync(
                    It.IsAny<IReadOnlyList<Model_LotCodeCardContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback<IReadOnlyList<Model_LotCodeCardContent>, IntPtr, CancellationToken>(
                (sheets, _, _) => sent = sheets
            )
            .ReturnsAsync(Result(Enum_PrintJobOutcome.Sent));

        var viewModel = CreateViewModel(printing);
        viewModel.Initialize((Model_ReceivingLoad[])[Load("MMC0000848", "XRC123")]);
        viewModel.Rows[0].Sheets = 3;

        await viewModel.PrintAsync();

        sent.Should().HaveCount(3);
        sent!.Should().OnlyContain(card => card.LotNumber == "XRC123");
        viewModel.CardsWereSent.Should().BeTrue();
        viewModel.ReportWasSent.Should().BeFalse("the report was not asked for");
    }

    [Fact]
    public async Task PrintAsync_ShouldSendTheReportAfterTheCards_WhenItIsAskedFor()
    {
        var printing = new Mock<IService_LabelPrinting>();
        printing
            .Setup(service =>
                service.PreviewLotCodeCardSheetsAsync(
                    It.IsAny<IReadOnlyList<Model_LotCodeCardContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Result(Enum_PrintJobOutcome.Sent));

        var lotMarking = new Mock<IService_Tool_LotMarking>();
        lotMarking
            .Setup(service =>
                service.GetLedgerAsync(It.IsAny<string?>(), It.IsAny<string?>(), It.IsAny<Model_Tool_LotMarkingFilter?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_LotMarking>
                    {
                        new() { HeatNumber = "XRC123", ShapeCode = "\u25CF", ColorCode = "BLUE" },
                    }
                )
            );

        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        Model_PrintPreviewRequest? request = null;

        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(preview => request = preview)
            .ReturnsAsync(Result(Enum_PrintJobOutcome.Sent));

        var viewModel = CreateViewModel(printing, lotMarking, launcher);
        viewModel.Initialize((Model_ReceivingLoad[])[Load("MMC0000848", "XRC123")]);
        viewModel.PrintReport = true;

        await viewModel.PrintAsync();

        viewModel.CardsWereSent.Should().BeTrue();
        viewModel.ReportWasSent.Should().BeTrue();
        request.Should().NotBeNull();
        request!
            .Document.PrintTypeKey.Should()
            .Be(
                MTM_Receiving_Application.Module_Shared.Settings.PrintTypeCatalog.NormalPrintPaperKey,
                "the report prints on normal print paper, not on label stock"
            );
    }

    [Fact]
    public async Task PrintAsync_ShouldStopBeforeTheReport_WhenTheCardsWereRefused()
    {
        var printing = new Mock<IService_LabelPrinting>();
        printing
            .Setup(service =>
                service.PreviewLotCodeCardSheetsAsync(
                    It.IsAny<IReadOnlyList<Model_LotCodeCardContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Result(Enum_PrintJobOutcome.Refused));

        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();

        var viewModel = CreateViewModel(printing, launcher: launcher);
        viewModel.Initialize((Model_ReceivingLoad[])[Load("MMC0000848", "XRC123")]);
        viewModel.PrintReport = true;

        await viewModel.PrintAsync();

        viewModel.CardsWereSent.Should().BeFalse();
        launcher.Verify(
            service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()),
            Times.Never,
            "a report about cards that never printed would describe nothing"
        );
    }

    private static ViewModel_Receiving_LotCodeCards CreateViewModel(
        Mock<IService_LabelPrinting>? printing = null,
        Mock<IService_Tool_LotMarking>? lotMarking = null,
        Mock<IService_SharedPrintPreviewLauncher>? launcher = null
    ) =>
        new(
            (printing ?? new Mock<IService_LabelPrinting>()).Object,
            (lotMarking ?? new Mock<IService_Tool_LotMarking>()).Object,
            (launcher ?? new Mock<IService_SharedPrintPreviewLauncher>()).Object
        );

    private static Model_ReceivingLoad Load(string partId, string heatLotNumber) =>
        new()
        {
            PartID = partId,
            WeightQuantity = 100m,
            ReceivedDate = new DateTime(2026, 12, 9, 9, 30, 0),
            UnitOfMeasure = "LBS",
            HeatLotNumber = heatLotNumber,
            HeatShapeCode = "\u25CF",
            HeatColorCode = "BLUE",
        };

    private static Model_PrintJobResult Result(Enum_PrintJobOutcome outcome) =>
        new()
        {
            JobId = "job",
            PrintTypeKey = MTM_Receiving_Application.Module_Shared.Settings.PrintTypeCatalog.NormalLabelsKey,
            PrinterName = "Receiving Printer",
            PageCount = 1,
            Outcome = outcome,
        };
}
