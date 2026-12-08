using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reprint.Models;
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

/// <summary>
/// Covers the Reprint side of a saved batch: the banner and the ticks, the fallback when the batch
/// has no history row yet, and the three separate outcomes of queueing.
/// </summary>
public sealed class ViewModel_Reprint_BatchTests
{
    [Fact]
    public async Task ActivateAsync_ShouldTickTheAffectedRowsAndShowTheBanner_WhenAHandoffIsPresent()
    {
        var handoff = Handoff();
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.IsBatchFilterActive.Should().BeTrue();
        viewModel.SearchText.Should().BeEmpty();
        viewModel.BatchBannerTitle.Should().Be("Current batch (2)");
        viewModel.BatchBannerDetail.Should().Be("MMC000659 \u2192 MMC000767 \u00b7 42 \u00b7 2 skids");
        viewModel.BatchBannerReconciliation.Should().Contain("Expected");
        viewModel.HistoryRows.Where(row => row.IsSelected).Select(row => row.HistoryId)
            .Should().BeEquivalentTo("1", "2");
        viewModel.SelectedCount.Should().Be(2);
    }

    [Fact]
    public async Task ActivateAsync_ShouldEscalateTheBannerToAWarning_WhenTheBatchDoesNotBalance()
    {
        var handoff = Handoff();
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.IsBatchOutOfBalance.Should().BeTrue();
        viewModel.BatchBannerSeverity.Should().Be(Microsoft.UI.Xaml.Controls.InfoBarSeverity.Warning);
        viewModel.Batch!.SelectedTotal.Should().Be(136500m);
        viewModel.Batch.ExpectedTotal.Should().Be(154540m);
        viewModel.Batch.Variance.Should().Be(-18040m);
        viewModel.Batch.AffectedLocations.Should().BeEquivalentTo("V-F0-07", "V-F0-09", "V-F1-02");
    }

    [Fact]
    public async Task ActivateAsync_ShouldShowTheBatchIdOnTheBanner_WhenABatchIsActive()
    {
        var handoff = Handoff();
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.BatchBannerId.Should().Be("Batch B-20261204-001");
    }

    [Fact]
    public async Task ActivateAsync_ShouldTickTheBatchRows_WhenTheHandoffCarriesOnlyLoadIdentifiers()
    {
        var handoff = Handoff(affectedHistoryIds: [], affectedLoadIds: ["L1", "L2"]);
        var rows = new List<Model_ReprintHistoryRow>
        {
            Row("11", 1000m, loadId: "L1"),
            Row("12", 2000m, loadId: "L2"),
            Row("13", 3000m, loadId: "L3"),
        };
        var viewModel = CreateViewModel(handoff, _ => LoadResult(rows));

        await viewModel.ActivateAsync();

        viewModel.HistoryRows.Where(row => row.IsSelected).Select(row => row.HistoryId)
            .Should().BeEquivalentTo("11", "12");
        viewModel.SelectedCount.Should().Be(2);
        viewModel.BatchNotice.Should().BeEmpty();
    }

    [Fact]
    public async Task ActivateAsync_ShouldNotEscalateTheBanner_WhenTheVarianceIsInsideTheBatchTolerance()
    {
        var handoff = Handoff();
        handoff.SelectedTotal = 154530m;
        handoff.Variance = -10m;
        handoff.Tolerance = 25m;

        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.IsBatchOutOfBalance.Should().BeFalse();
        viewModel.BatchBannerSeverity.Should().Be(
            Microsoft.UI.Xaml.Controls.InfoBarSeverity.Informational
        );
    }

    [Fact]
    public async Task ActivateAsync_ShouldKeepTheBannerAndFallBackTo24Hours_WhenTheBatchHasNoHistoryRow()
    {
        var handoff = Handoff(affectedHistoryIds: []);
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.IsBatchFilterActive.Should().BeTrue();
        viewModel.BatchBannerTitle.Should().Be("Current batch (2)");
        viewModel.BatchNotice.Should().Be(
            ReprintSettingsKeys.StringDefaults[ReprintSettingsKeys.UiText.NoHistoryRowYet]
        );
        viewModel.StartDate!.Value.Date.Should().Be(DateTime.Today.AddDays(-1));
        viewModel.EndDate!.Value.Date.Should().Be(DateTime.Today);
        viewModel.HistoryRows.Should().NotBeEmpty();
    }

    [Fact]
    public async Task ClearBatchFilterAsync_ShouldRestoreOrdinaryDateSearch_WhenInvoked()
    {
        var handoff = Handoff();
        Model_ReprintHistoryFilter? lastFilter = null;
        var viewModel = CreateViewModel(
            handoff,
            filter =>
            {
                lastFilter = filter;
                return LoadResult(Rows());
            }
        );
        await viewModel.ActivateAsync();

        await viewModel.ClearBatchFilterCommand.ExecuteAsync(null);

        viewModel.IsBatchFilterActive.Should().BeFalse();
        viewModel.BatchNotice.Should().BeEmpty();
        viewModel.ClearBatchFilterText.Should().Be("Clear batch filter");
        lastFilter!.StartDate.Should().Be(DateTime.Today);
        lastFilter.EndDate.Should().Be(DateTime.Today);
    }

    [Fact]
    public async Task ReprintButtonLabel_ShouldCarryTheBatchSkidCount_WhenABatchIsActive()
    {
        var handoff = Handoff();
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.PrintBatchLabel.Should().Be("Print Batch (2)");
        viewModel.ReprintButtonLabel.Should().Be("Print Batch (2)");
    }

    [Fact]
    public async Task BuildConfirmationContent_ShouldNameTheTransferTotalsAndTheBalance_WhenTheBatchDoesNotBalance()
    {
        var handoff = Handoff();
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));
        await viewModel.ActivateAsync();

        var content = viewModel.BuildConfirmationContent();

        viewModel.ConfirmationTitleText.Should().Be("Queue 2 labels?");
        viewModel.ConfirmationPrimaryText.Should().Be("Queue labels");
        viewModel.ConfirmationCancelText.Should().Be("Cancel");
        content.Should().Contain("2 label(s) will be queued.");
        content.Should().Contain("MMC000659 \u2192 MMC000767");
        content.Should().Contain("Locations: V-F0-07, V-F0-09, V-F1-02");
        content.Should().Contain("Selected total: 136,500");
        content.Should().Contain("Expected total: 154,540");
        content.Should().Contain("Variance: -18040");
        content.Should().Contain("This batch does not balance.");
    }

    [Fact]
    public async Task BuildSummaryContent_ShouldReportQueuedAlreadyQueuedAndFailedSeparately_WhenTheQueueMixedOutcomes()
    {
        var handoff = Handoff();
        var result = new Model_ReprintBatchResult();
        result.Queued.Add("1");
        result.AlreadyQueued.Add("2");
        result.Failed.Add("3");

        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));
        await viewModel.ActivateAsync();

        viewModel.SummaryTitleText.Should().Be("Reprint Summary");
        viewModel
            .BuildSummaryContent(result)
            .Should()
            .Be(
                $"1 label(s) queued for reprint.{Environment.NewLine}"
                    + $"1 already queued.{Environment.NewLine}"
                    + "1 failed."
            );
        viewModel.SummaryPrimaryText(result).Should().Be("Retry failed rows");
        viewModel.SummaryStartOverText.Should().Be("Start Over");
        viewModel.SummaryCloseText.Should().Be("Close");
    }

    [Fact]
    public async Task ReprintAsync_ShouldReportQueuedAlreadyQueuedAndFailedSeparately_WhenTheQueueMixedOutcomes()
    {
        var handoff = Handoff();
        var result = new Model_ReprintBatchResult();
        result.Queued.Add("1");
        result.AlreadyQueued.Add("2");
        result.Failed.Add("3");

        Model_ReprintBatchResult? completed = null;
        var viewModel = CreateViewModel(
            handoff,
            _ => LoadResult(Rows()),
            _ => Task.FromResult(Model_Dao_Result_Factory.Success(result))
        );
        viewModel.ReprintCompleted += (_, batchResult) => completed = batchResult;

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        completed.Should().NotBeNull();
        completed!.QueuedCount.Should().Be(1);
        completed.AlreadyQueuedCount.Should().Be(1);
        completed.FailedCount.Should().Be(1);

        viewModel.QueueSummary.Should().Be("1 queued \u00b7 1 already queued \u00b7 1 failed");
        viewModel.QueueSummary.Should().NotContainEquivalentOf("printed");
    }

    [Fact]
    public async Task QueueAnywayAsync_ShouldQueueTheAlreadyQueuedRows_WhenEveryRowIsAlreadyQueued()
    {
        var handoff = Handoff();
        IReadOnlyList<string>? requested = null;
        var result = new Model_ReprintBatchResult();
        result.AlreadyQueued.AddRange(["1", "2"]);

        var viewModel = CreateViewModel(
            handoff,
            _ => LoadResult(Rows(alreadyQueued: true)),
            ids =>
            {
                requested = ids;
                return Task.FromResult(Model_Dao_Result_Factory.Success(result));
            }
        );

        await viewModel.ActivateAsync();

        viewModel.HistoryRows.Should().OnlyContain(row => !row.CanSelect);
        viewModel.SelectedCount.Should().Be(0);
        viewModel.CanReprint.Should().BeFalse();
        viewModel.HasAlreadyQueuedRows.Should().BeTrue();
        viewModel.QueueAnywayText.Should().Be("Queue anyway");

        await viewModel.QueueAnywayCommand.ExecuteAsync(null);

        requested.Should().BeEquivalentTo("1", "2");
        viewModel.QueueSummary.Should().Be("0 queued \u00b7 2 already queued \u00b7 0 failed");
    }

    [Fact]
    public async Task ReprintAsync_ShouldKeepFailedRowsTickedForARetry_WhenTheQueuePartiallyFails()
    {
        var handoff = Handoff(affectedHistoryIds: ["1", "2"], affectedLoadIds: ["L1", "L2"]);
        var history = new List<Model_ReprintHistoryRow>
        {
            new()
            {
                HistoryId = "1",
                RecordDate = DateTime.Today,
                Part = "MMC000767",
                Quantity = 1000m,
            },
            new()
            {
                HistoryId = "2",
                RecordDate = DateTime.Today,
                Part = "MMC000767",
                Quantity = 2000m,
            },
        };

        IReadOnlyList<string>? retryRequested = null;
        var calls = 0;
        var viewModel = CreateViewModel(
            handoff,
            _ => LoadResult(history.Select(row => Clone(row)).ToList()),
            ids =>
            {
                calls++;
                if (calls == 1)
                {
                    history[0] = Clone(history[0]);
                    history[0].AlreadyQueued = true;
                    var first = new Model_ReprintBatchResult();
                    first.Queued.Add("1");
                    first.Failed.Add("2");
                    return Task.FromResult(Model_Dao_Result_Factory.Success(first));
                }

                retryRequested = ids;
                var retry = new Model_ReprintBatchResult();
                retry.Queued.Add("2");
                return Task.FromResult(Model_Dao_Result_Factory.Success(retry));
            }
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        viewModel.HistoryRows.Single(row => row.HistoryId == "1").IsSelected.Should().BeFalse();
        viewModel.HistoryRows.Single(row => row.HistoryId == "2").IsSelected.Should().BeTrue();
        viewModel.SelectedCount.Should().Be(1);
        viewModel.CanReprint.Should().BeTrue();

        await viewModel.ReprintCommand.ExecuteAsync(null);

        retryRequested.Should().BeEquivalentTo("2");
    }

    [Fact]
    public async Task ReprintAsync_ShouldSendEveryRowInOnePass_WhenOneRowFails()
    {
        var handoff = Handoff(affectedHistoryIds: ["1", "2", "3"], affectedLoadIds: ["L1", "L2", "L3"]);
        IReadOnlyList<string>? requested = null;
        var result = new Model_ReprintBatchResult();
        result.Queued.AddRange(["1", "3"]);
        result.Failed.Add("2");

        var viewModel = CreateViewModel(
            handoff,
            _ =>
                LoadResult(
                    [
                        Row("1", 1000m),
                        Row("2", 2000m),
                        Row("3", 3000m),
                    ]
                ),
            ids =>
            {
                requested = ids;
                return Task.FromResult(Model_Dao_Result_Factory.Success(result));
            }
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        requested.Should().BeEquivalentTo("1", "2", "3");
        viewModel.QueueSummary.Should().Be("2 queued \u00b7 0 already queued \u00b7 1 failed");
    }

    [Fact]
    public async Task ReprintAsync_ShouldLogTheBatchId_WhenABatchIsBeingQueued()
    {
        var handoff = Handoff();
        var messages = new List<string>();
        var logger = new Mock<IService_LoggingUtility>();
        logger
            .Setup(service => service.LogInfo(It.IsAny<string>(), It.IsAny<string?>()))
            .Callback<string, string?>((message, _) => messages.Add(message));

        var result = new Model_ReprintBatchResult();
        result.Queued.Add("1");

        var viewModel = CreateViewModel(
            handoff,
            _ => LoadResult(Rows()),
            _ => Task.FromResult(Model_Dao_Result_Factory.Success(result)),
            logger.Object
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        messages.Should().Contain(message => message.Contains(handoff.BatchId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task BatchBannerDetail_ShouldNameTheOperator_WhenTheSessionCarriedTheirName()
    {
        var handoff = Handoff();
        handoff.CreatedByDisplayName = "TEST OPERATOR";
        var viewModel = CreateViewModel(handoff, _ => LoadResult(Rows()));

        await viewModel.ActivateAsync();

        viewModel.BatchBannerDetail.Should().Contain("TEST OPERATOR");
        viewModel.BatchBannerDetail.Should().NotContain("\u00b7 42 \u00b7");
    }

    [Fact]
    public async Task ReprintAsync_ShouldOpenTheQueuedLabel_WhenTheQueuePutAtLeastOneLabelIn()
    {
        var labelPath = @"C:\labels\receiving.lbl";
        var launcher = new Mock<IService_LabelViewLauncher>();
        launcher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\LabelView\LabelView.exe");
        launcher.Setup(service => service.IsLabelFilePathValid(labelPath)).Returns(true);
        launcher
            .Setup(service => service.LaunchOrFocusLabelAsync(labelPath))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var labelPathResolver = new Mock<IService_ReceivingLabelPathResolver>();
        labelPathResolver.Setup(service => service.ResolveAsync()).ReturnsAsync(labelPath);

        var result = new Model_ReprintBatchResult();
        result.Queued.Add("1");

        var viewModel = CreateViewModel(
            Handoff(),
            _ => LoadResult(Rows()),
            _ => Task.FromResult(Model_Dao_Result_Factory.Success(result)),
            labelViewLauncher: launcher,
            labelPathResolver: labelPathResolver
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        launcher.Verify(service => service.LaunchOrFocusLabelAsync(labelPath), Times.Once);
    }

    [Fact]
    public async Task ReprintAsync_ShouldOpenNothing_WhenEveryRowWasAlreadyQueued()
    {
        var launcher = new Mock<IService_LabelViewLauncher>();
        var result = new Model_ReprintBatchResult();
        result.AlreadyQueued.AddRange(["1", "2"]);

        var viewModel = CreateViewModel(
            Handoff(),
            _ => LoadResult(Rows()),
            _ => Task.FromResult(Model_Dao_Result_Factory.Success(result)),
            labelViewLauncher: launcher
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        launcher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task ReprintAsync_ShouldOpenNothing_WhenNoReceivingLabelPathResolves()
    {
        var launcher = new Mock<IService_LabelViewLauncher>();
        launcher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\LabelView\LabelView.exe");

        var labelPathResolver = new Mock<IService_ReceivingLabelPathResolver>();
        labelPathResolver.Setup(service => service.ResolveAsync()).ReturnsAsync(string.Empty);

        var result = new Model_ReprintBatchResult();
        result.Queued.Add("1");

        var viewModel = CreateViewModel(
            Handoff(),
            _ => LoadResult(Rows()),
            _ => Task.FromResult(Model_Dao_Result_Factory.Success(result)),
            labelViewLauncher: launcher,
            labelPathResolver: labelPathResolver
        );

        await viewModel.ActivateAsync();
        await viewModel.ReprintCommand.ExecuteAsync(null);

        launcher.Verify(service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()), Times.Never);
    }

    [Fact]
    public async Task ReprintAsync_ShouldReportProgress_WhileTheQueueIsStillRunning()
    {
        var gate = new TaskCompletionSource<Model_Dao_Result<Model_ReprintBatchResult>>();

        var viewModel = CreateViewModel(
            Handoff(),
            _ => LoadResult(Rows()),
            _ => gate.Task
        );

        await viewModel.ActivateAsync();

        var running = viewModel.ReprintCommand.ExecuteAsync(null);

        viewModel.IsBusy.Should().BeTrue();
        viewModel.QueueProgressText.Should().Contain("2");

        gate.SetResult(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()));
        await running;

        viewModel.QueueProgressText.Should().BeEmpty();
    }

    private static Model_ReprintBatchHandoff Handoff(
        List<string>? affectedHistoryIds = null,
        List<string>? affectedLoadIds = null
    ) =>
        new()
        {
            BatchId = "B-20261204-001",
            SourceModule = "Module_Receiving",
            SourcePartId = "MMC000659",
            TargetPartId = "MMC000767",
            AffectedHistoryIds = affectedHistoryIds ?? ["1", "2"],
            AffectedLoadIds = affectedLoadIds ?? ["L1", "L2"],
            AffectedLocations = ["V-F0-07", "V-F0-09", "V-F1-02"],
            SelectedTotal = 136500m,
            ExpectedTotal = 154540m,
            Variance = -18040m,
            CreatedUtc = DateTime.UtcNow,
            CreatedByUserId = 42,
        };

    private static List<Model_ReprintHistoryRow> Rows(bool alreadyQueued = false) =>
    [
        Row("1", 1000m, alreadyQueued),
        Row("2", 2000m, alreadyQueued),
        Row("3", 3000m, alreadyQueued),
    ];

    private static Model_ReprintHistoryRow Row(
        string historyId,
        decimal quantity,
        bool alreadyQueued = false,
        string loadId = ""
    ) =>
        new()
        {
            HistoryId = historyId,
            RecordDate = DateTime.Today,
            Part = "MMC000767",
            Quantity = quantity,
            AlreadyQueued = alreadyQueued,
            LoadId = loadId,
        };

    private static Model_ReprintHistoryRow Clone(Model_ReprintHistoryRow row) =>
        new()
        {
            HistoryId = row.HistoryId,
            RecordDate = row.RecordDate,            Part = row.Part,
            Quantity = row.Quantity,
            Reference = row.Reference,
            LoadId = row.LoadId,
            Location = row.Location,
            HeatLot = row.HeatLot,
            QueuedBy = row.QueuedBy,
            QueuedAt = row.QueuedAt,
            AlreadyQueued = row.AlreadyQueued,
        };

    private static Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadResult(
        List<Model_ReprintHistoryRow> rows
    ) => Task.FromResult(Model_Dao_Result_Factory.Success(rows));

    private static TestReprintViewModel CreateViewModel(
        Model_ReprintBatchHandoff handoff,
        Func<Model_ReprintHistoryFilter, Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>>> load,
        Func<IReadOnlyList<string>, Task<Model_Dao_Result<Model_ReprintBatchResult>>>? reprint = null,
        IService_LoggingUtility? logger = null,
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        Mock<IService_ReceivingLabelPathResolver>? labelPathResolver = null
    )
    {
        var handoffService = new Service_ReprintBatchHandoff();
        handoffService.Set(handoff);

        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not configured"));
        settingsCore
            .Setup(service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var sessionManager = new Mock<IService_UserSessionManager>();

        return new TestReprintViewModel(
            new Mock<IService_ErrorHandler>().Object,
            logger ?? new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            settingsCore.Object,
            sessionManager.Object,
            handoffService,
            load,
            reprint
                ?? (_ =>
                    Task.FromResult(Model_Dao_Result_Factory.Success(new Model_ReprintBatchResult()))
                ),
            labelViewLauncher,
            labelPathResolver
        );
    }

    private sealed class TestReprintViewModel : ViewModel_Reprint_ModuleBase
    {
        private readonly Func<
            Model_ReprintHistoryFilter,
            Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>>
        > _load;
        private readonly Func<
            IReadOnlyList<string>,
            Task<Model_Dao_Result<Model_ReprintBatchResult>>
        > _reprint;

        protected override string SearchBySettingsKey => "UserPreferences.TestSearchBy";

        protected override string ColumnOptionsSettingsKey => "UserPreferences.TestColumns";

        protected override string ModuleDisplayName => "Test";

        protected override IReadOnlyList<Model_ReprintSearchByOption> BuildSearchByOptions() =>
            [
                new() { Key = "part", Label = "Part Number" },
                new() { Key = "heat", Label = "Heat / Lot" },
            ];

        protected override Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadHistoryAsync(
            Model_ReprintHistoryFilter filter
        ) => _load(filter);

        protected override Task<Model_Dao_Result<Model_ReprintBatchResult>> ExecuteReprintAsync(
            IReadOnlyList<string> historyIds
        ) => _reprint(historyIds);

        public TestReprintViewModel(
            IService_ErrorHandler errorHandler,
            IService_LoggingUtility logger,
            IService_Notification notificationService,
            IService_SettingsCoreFacade settingsCore,
            IService_UserSessionManager sessionManager,
            IService_ReprintBatchHandoff batchHandoff,
            Func<Model_ReprintHistoryFilter, Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>>> load,
            Func<IReadOnlyList<string>, Task<Model_Dao_Result<Model_ReprintBatchResult>>> reprint,
            Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
            Mock<IService_ReceivingLabelPathResolver>? labelPathResolver = null
        )
            : base(
                errorHandler,
                logger,
                notificationService,
                settingsCore,
                sessionManager,
                batchHandoff,
                (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object,
                (labelPathResolver ?? new Mock<IService_ReceivingLabelPathResolver>()).Object
            )
        {
            _load = load;
            _reprint = reprint;
        }
    }
}
