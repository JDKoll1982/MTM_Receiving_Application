using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

public sealed class ViewModel_Tool_ReceivingAnalyticsTests
{
    private static ViewModel_Tool_ReceivingAnalytics CreateViewModel(
        Mock<IService_Tool_ReceivingAnalytics> serviceMock,
        Mock<IService_SharedPrintPreviewLauncher>? printPreviewLauncher = null
    ) =>
        new(
            serviceMock.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            (printPreviewLauncher ?? new Mock<IService_SharedPrintPreviewLauncher>()).Object
        );

    private static int AxisLabelCount(ViewModel_Tool_ReceivingAnalytics viewModel) =>
        viewModel.XAxes.Cast<LiveChartsCore.SkiaSharpView.Axis>().Single().Labels?.Count ?? 0;

    private static Mock<IService_Tool_ReceivingAnalytics> CreateServiceMock()
    {
        var mock = new Mock<IService_Tool_ReceivingAnalytics>();
        mock.Setup(service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_Tool_ReceivingAnalytics
                    {
                        History =
                        [
                            new() { Date = new System.DateTime(2026, 8, 31), Category = "Parts", LineCount = 5 },
                            new() { Date = new System.DateTime(2026, 8, 31), Category = "MMC Coils", LineCount = 10 },
                            new() { Date = new System.DateTime(2026, 9, 1), Category = "Parts", LineCount = 7 },
                        ],
                        Forecast =
                        [
                            new() { Date = new System.DateTime(2026, 9, 4), Category = "Parts", LineCount = 9 },
                            new() { Date = new System.DateTime(2026, 9, 5), Category = "MMC Coils", LineCount = 14 },
                        ],
                    }
                )
            );
        mock.Setup(service => service.ComputeStatsAsync(It.IsAny<IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint>>()))
            .ReturnsAsync(
                new Model_Tool_ReceivingAnalyticsStats
                {
                    TotalLines = 22,
                    AvgPerDay = 11.0,
                    PeakDay = 15,
                }
            );
        return mock;
    }

    [Fact]
    public async Task LoadAsync_ShouldBuildSeriesAndStats_FromHistory()
    {
        var viewModel = CreateViewModel(CreateServiceMock());
        viewModel.ViewMode = "History";

        await viewModel.LoadCommand.ExecuteAsync(null);

        viewModel.TotalLines.Should().Be(22);
        viewModel.AvgPerDay.Should().Be(11.0);
        viewModel.PeakDay.Should().Be(15);
        viewModel.Series.Should().NotBeEmpty();
        viewModel.XAxes.Should().NotBeEmpty();
        viewModel.YAxes.Should().NotBeEmpty();
    }

    [Fact]
    public async Task LoadAsync_ShouldRequestSingleDataset_WhenTheLoadCommandRuns()
    {
        var serviceMock = CreateServiceMock();
        var viewModel = CreateViewModel(serviceMock);

        await viewModel.LoadCommand.ExecuteAsync(null);

        serviceMock.Verify(
            service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()),
            Times.Once
        );
    }

    [Fact]
    public async Task LoadAsync_ShouldSwitchDataset_WhenViewModeChanges()
    {
        var viewModel = CreateViewModel(CreateServiceMock());
        viewModel.ViewMode = "Incoming";

        await viewModel.LoadCommand.ExecuteAsync(null);

        // Incoming uses the forecast dataset; with the mock the series still builds.
        viewModel.ViewModeLabel.Should().Be("Incoming");
        viewModel.Series.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ToggleViewMode_ShouldRerenderFromCachedData_WithoutRequery()
    {
        var serviceMock = CreateServiceMock();
        var viewModel = CreateViewModel(serviceMock);
        viewModel.ViewMode = "History";

        await viewModel.LoadCommand.ExecuteAsync(null);
        serviceMock.Verify(
            service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()),
            Times.Once
        );

        // Toggle History -> Incoming: must re-render client-side and NOT re-query.
        viewModel.SelectedViewModeIndex = 1;

        viewModel.ViewModeLabel.Should().Be("Incoming");
        viewModel.Series.Should().NotBeEmpty();
        serviceMock.Verify(
            service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()),
            Times.Once
        );
    }

    [Fact]
    public async Task SelectedPeriod_ShouldRebucketChartWithoutRequery_WhenPeriodChanges()
    {
        var serviceMock = new Mock<IService_Tool_ReceivingAnalytics>();
        serviceMock
            .Setup(service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_Tool_ReceivingAnalytics
                    {
                        History =
                        [
                            new() { Date = new System.DateTime(2026, 8, 5), Category = "Parts", LineCount = 3 },
                            new() { Date = new System.DateTime(2026, 8, 20), Category = "Parts", LineCount = 4 },
                            new() { Date = new System.DateTime(2026, 9, 1), Category = "Parts", LineCount = 5 },
                        ],
                        Forecast = [],
                    }
                )
            );
        serviceMock
            .Setup(service => service.ComputeStatsAsync(It.IsAny<IReadOnlyList<Model_Tool_ReceivingAnalyticsPoint>>()))
            .ReturnsAsync(new Model_Tool_ReceivingAnalyticsStats());

        var viewModel = CreateViewModel(serviceMock);
        viewModel.ViewMode = "History";

        await viewModel.LoadCommand.ExecuteAsync(null);

        // Day keeps one point per received date.
        AxisLabelCount(viewModel).Should().Be(3);

        // Month collapses to one bucket per calendar month.
        viewModel.SelectedPeriodIndex = 2;

        AxisLabelCount(viewModel).Should().Be(2);
        serviceMock.Verify(
            service => service.GetAnalyticsAsync(It.IsAny<Model_InforVisualReceivingAnalyticsFilter>()),
            Times.Once
        );
    }

    [Fact]
    public void DefaultDateWindow_ShouldCoverHistoryAnd_Incoming()
    {
        var viewModel = CreateViewModel(CreateServiceMock());

        // Mirrors the WIP analytics queue window: -1 year (history) to +6 months (incoming).
        viewModel.FromDate.Date.Should().Be(DateTime.Today.AddYears(-1));
        viewModel.ToDate.Date.Should().Be(DateTime.Today.AddMonths(6));
    }

    [Fact]
    public async Task PrintAsync_ShouldBuildDocumentWithChart_WhenSeriesExist()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(CreateServiceMock(), launcher);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Title.Should().Be("Receiving Analytics");
        seen[0].Document.Blocks!.Select(block => block.Text ?? string.Empty)
            .Should()
            .Contain(text => text.Contains("Total Lines"));

        // The chart is drawn headlessly straight to a PNG block, not embedded in HTML.
        var image = seen[0].Document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Image);
        image.Image.Should().NotBeNull(viewModel.LastChartRenderError);
    }

    [Fact]
    public async Task PrintAsync_ShouldOfferNoTableControls_WhenTheDocumentHoldsNoTableBlock()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(CreateServiceMock(), launcher);
        await viewModel.LoadCommand.ExecuteAsync(null);

        await viewModel.PrintCommand.ExecuteAsync(null);

        // SC-004: the analytics sheet is a chart and four summary lines, so the preview must not offer
        // a column list, a sort, corrections or an Excel export for it.
        seen[0]
            .Document.Blocks!.Should()
            .NotContain(
                block => block.Kind == Enum_PrintBlockKind.Table,
                "a chart is not a table and must not be treated as one"
            );
    }

    [Fact]
    public async Task PrintAsync_ShouldSendNothing_WhenNoSeries()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(CreateServiceMock(), launcher);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().BeEmpty("there is nothing to print until the chart is loaded");
    }
}