using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Reconciliation.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.ViewModels;

/// <summary>
/// The review cycle pre-fills the destination, writes on accept, counts a skip
/// without writing, and resumes where it stopped (FR-039, FR-040, FR-044, FR-045).
/// </summary>
public sealed class ViewModel_ReconciliationMainReviewTests
{
    private static readonly DateOnly s_today = DateOnly.FromDateTime(DateTime.Today);

    private readonly Mock<IService_ReconciliationPreview> _preview = new();
    private readonly Mock<IService_ReconciliationWriteService> _writeService = new();

    public ViewModel_ReconciliationMainReviewTests()
    {
        _writeService
            .Setup(service =>
                service.AcceptAsync(
                    It.IsAny<Model_ReconciliationFinding>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                )
            )
            .ReturnsAsync(
                (Model_ReconciliationFinding finding, string _, string _) =>
                {
                    finding.State = Enum_ReconciliationFindingState.Written;

                    return Model_Dao_Result_Factory.Success(finding);
                }
            );
    }

    [Fact]
    public async Task Load_ShouldPreFillTheDestination_FromTheProposal()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();

        viewModel.SelectedFinding.Should().NotBeNull();
        viewModel.DestinationField.Should().Be("SHIP");
    }

    [Fact]
    public async Task Accept_ShouldWriteOnceAndClearTheSelection_WhenNoWritableLinesRemain()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();
        Model_ReconciliationFinding first = viewModel.SelectedFinding!;

        await viewModel.AcceptCommand.ExecuteAsync(null);

        _writeService.Verify(
            service => service.AcceptAsync(first, "SHIP", It.IsAny<string>()),
            Times.Once
        );
        viewModel.AcceptedCount.Should().Be(1);
        viewModel.SelectedFinding.Should().BeNull();
    }

    [Fact]
    public async Task AcceptAll_ShouldWriteEveryWritableLineUsingItsProposal_WhenSeveralAreWritable()
    {
        Model_ReconciliationDay day = Day();
        Model_ReconciliationFinding second = Finding(
            Enum_ReconciliationOutcome.Updated,
            "R-04",
            null,
            Enum_ReconciliationFindingState.Writable
        );
        day.Findings = (Model_ReconciliationFinding[])[.. day.Findings, second];
        day.Rows = (Model_ReconciliationRow[])[.. day.Rows, second.Row];
        _preview.Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();
        await viewModel.LoadSelectedDateAsync();
        Model_ReconciliationFinding first = viewModel.SelectedFinding!;

        await viewModel.AcceptAllCommand.ExecuteAsync(null);

        _writeService.Verify(
            service => service.AcceptAsync(first, "SHIP", It.IsAny<string>()),
            Times.Once
        );
        _writeService.Verify(
            service => service.AcceptAsync(second, "R-04", It.IsAny<string>()),
            Times.Once
        );
        viewModel.AcceptedCount.Should().Be(2);
        viewModel.SelectedFinding.Should().BeNull();
    }

    [Fact]
    public async Task AcceptAll_ShouldStopAndKeepTheFailedLineSelected_WhenAWriteFails()
    {
        Model_ReconciliationDay day = Day();
        Model_ReconciliationFinding second = Finding(
            Enum_ReconciliationOutcome.Updated,
            "R-04",
            null,
            Enum_ReconciliationFindingState.Writable
        );
        day.Findings = (Model_ReconciliationFinding[])[.. day.Findings, second];
        day.Rows = (Model_ReconciliationRow[])[.. day.Rows, second.Row];
        _preview.Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));
        _writeService
            .Setup(service =>
                service.AcceptAsync(
                    It.Is<Model_ReconciliationFinding>(finding => ReferenceEquals(finding, second)),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReconciliationFinding>(
                    "The write failed."
                )
            );

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();
        await viewModel.LoadSelectedDateAsync();

        await viewModel.AcceptAllCommand.ExecuteAsync(null);

        viewModel.AcceptedCount.Should().Be(1);
        viewModel.SelectedFinding.Should().BeSameAs(second);
        viewModel.DestinationField.Should().Be("R-04");
        second.State.Should().Be(Enum_ReconciliationFindingState.Writable);
    }

    [Fact]
    public async Task Skip_ShouldCount_WithoutWritingAnything()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();

        viewModel.SkipCommand.Execute(null);

        _writeService.Verify(
            service =>
                service.AcceptAsync(
                    It.IsAny<Model_ReconciliationFinding>(),
                    It.IsAny<string>(),
                    It.IsAny<string>()
                ),
            Times.Never
        );
        viewModel.SkippedCount.Should().Be(1);
        viewModel.SelectedFinding.Should().BeNull();
    }

    [Fact]
    public async Task TheCycle_ShouldStateItsPosition_TogetherWithTheAcceptedAndSkippedCounts()
    {
        Model_ReconciliationDay day = Day();
        Model_ReconciliationFinding extra = Finding(
            Enum_ReconciliationOutcome.Updated,
            "R-04",
            null,
            Enum_ReconciliationFindingState.Writable
        );
        day.Findings = (Model_ReconciliationFinding[])[.. day.Findings, extra];
        day.Rows = (Model_ReconciliationRow[])[.. day.Rows, extra.Row];

        _preview.Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();
        await viewModel.LoadSelectedDateAsync();

        viewModel.CyclePositionText.Should().Contain("0 accepted, 0 skipped");
        viewModel.RunProvenanceText.Should().Contain("0 accepted, 0 skipped");

        // The counters must raise the phrase themselves. Asserting only the getter would pass
        // with the notification removed, and the operator would read a stale tally.
        var raised = new List<string?>();
        viewModel.PropertyChanged += (_, e) => raised.Add(e.PropertyName);

        await viewModel.AcceptCommand.ExecuteAsync(null);

        viewModel.CyclePositionText.Should().Contain("1 accepted, 0 skipped");
        viewModel.RunProvenanceText.Should().Contain("1 accepted, 0 skipped");
        raised
            .Should()
            .Contain(
                nameof(ViewModel_ReconciliationMain.CyclePositionText),
                "the tally rides on the cycle phrase, so a moved counter has to re-raise it"
            );

        raised.Clear();
        viewModel.SkipCommand.Execute(null);

        viewModel.CyclePositionText.Should().Contain("1 accepted, 1 skipped");
        viewModel.RunProvenanceText.Should().Contain("1 accepted, 1 skipped");
        raised.Should().Contain(nameof(ViewModel_ReconciliationMain.CyclePositionText));
    }

    [Fact]
    public async Task UnresolvedLines_Should_NotEnterTheCycleButShouldStayReachableAsNeedsAttention()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();

        viewModel.SelectedFinding!.State.Should().Be(Enum_ReconciliationFindingState.Writable);
        viewModel.SelectedFinding!.Outcome.Should().NotBe(Enum_ReconciliationOutcome.NotEnough);

        await viewModel.AcceptCommand.ExecuteAsync(null);

        viewModel.SelectedFinding.Should().BeNull();
        viewModel.UnresolvedCount.Should().Be(1);
        viewModel.OpenNeedsAttentionCommand.CanExecute(null).Should().BeTrue();
    }

    [Fact]
    public async Task Accept_ShouldResume_AtTheFirstReviewableLineWithinTheSession()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();
        Model_ReconciliationFinding first = viewModel.SelectedFinding!;

        viewModel.SelectFirstReviewableLine();

        viewModel.SelectedFinding.Should().BeSameAs(first);
    }

    [Fact]
    public async Task Accept_ShouldRemoveTheRow_FromTheGrid()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();
        Model_ReconciliationFinding accepted = viewModel.SelectedFinding!;

        await viewModel.AcceptCommand.ExecuteAsync(null);

        viewModel.VisibleFindings.Should().NotContain(accepted);
    }

    [Fact]
    public async Task Accept_ShouldRemoveTheGroup_WhenItsLastRowIsAccepted()
    {
        _preview
            .Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(TodayWithOneWritableLine()));

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();
        await viewModel.LoadSelectedDateAsync();

        viewModel.GroupedFindings.Should().ContainSingle();

        await viewModel.AcceptCommand.ExecuteAsync(null);

        // The grid is grouped from the rows that remain, so the header cannot outlive
        // its last row.
        viewModel.GroupedFindings.Should().BeEmpty();
        viewModel.VisibleFindings.Should().BeEmpty();
        viewModel.EmptyStateMessage.Should().Contain("is done");
    }

    [Fact]
    public async Task Accept_ShouldKeepTheGroup_WhenItsOtherRowsAreStillOpen()
    {
        ViewModel_ReconciliationMain viewModel = await Loaded();

        await viewModel.AcceptCommand.ExecuteAsync(null);

        viewModel.GroupedFindings.Should().ContainSingle();
        viewModel.VisibleFindings.Should()
            .OnlyContain(finding => finding.Outcome == Enum_ReconciliationOutcome.NotEnough);
    }

    [Fact]
    public async Task Counts_ShouldSurviveAReload_WhenTheDayIsLoadedAgain()
    {
        Model_ReconciliationDay day = Day();
        Model_ReconciliationFinding extra = Finding(
            Enum_ReconciliationOutcome.Updated,
            "R-04",
            null,
            Enum_ReconciliationFindingState.Writable
        );
        day.Findings = (Model_ReconciliationFinding[])[.. day.Findings, extra];
        day.Rows = (Model_ReconciliationRow[])[.. day.Rows, extra.Row];

        _preview.Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();
        await viewModel.LoadSelectedDateAsync();

        await viewModel.AcceptCommand.ExecuteAsync(null);
        viewModel.SkipCommand.Execute(null);
        await viewModel.LoadSelectedDateAsync();

        viewModel.AcceptedCount.Should().Be(1);
        viewModel.SkippedCount.Should().Be(1);
    }

    private async Task<ViewModel_ReconciliationMain> Loaded()
    {
        Model_ReconciliationDay day = Day();

        _preview.Setup(preview => preview.PreviewDayAsync(s_today))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));

        ViewModel_ReconciliationMain viewModel = LoadedViewModel();

        await viewModel.LoadSelectedDateAsync();

        return viewModel;
    }

    private ViewModel_ReconciliationMain LoadedViewModel() =>
        new(
            _preview.Object,
            new Mock<IService_ReconciliationDayReader>().Object,
            _writeService.Object,
            new Mock<IService_ReconciliationSettings>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

    private static Model_ReconciliationDay Day()
    {
        var findings = new List<Model_ReconciliationFinding>
        {
            Finding(Enum_ReconciliationOutcome.Updated, "SHIP", null, Enum_ReconciliationFindingState.Writable),
            Finding(Enum_ReconciliationOutcome.NotEnough, string.Empty, 40m, Enum_ReconciliationFindingState.Unresolved),
            Finding(Enum_ReconciliationOutcome.Unchanged, "RECV", null, Enum_ReconciliationFindingState.Proven),
        };

        return new Model_ReconciliationDay
        {
            Date = s_today,
            HasActivity = true,
            Rows = findings.Select(finding => finding.Row).ToList(),
            Findings = findings,
            State = Enum_ReconciliationDayState.Previewed,
            Summary = new Model_ReconciliationDaySummary { Scanned = findings.Count },
        };
    }

    private static Model_ReconciliationDay TodayWithOneWritableLine()
    {
        Model_ReconciliationFinding finding = Finding(
            Enum_ReconciliationOutcome.Updated,
            "SHIP",
            null,
            Enum_ReconciliationFindingState.Writable
        );

        return new Model_ReconciliationDay
        {
            Date = s_today,
            HasActivity = true,
            Rows = (Model_ReconciliationRow[])[finding.Row],
            Findings = (Model_ReconciliationFinding[])[finding],
            State = Enum_ReconciliationDayState.Previewed,
            Summary = new Model_ReconciliationDaySummary { Scanned = 1 },
        };
    }

    private static Model_ReconciliationFinding Finding(
        Enum_ReconciliationOutcome outcome,
        string proposedLocation,
        decimal? difference,
        Enum_ReconciliationFindingState state
    )
    {
        var row = new Model_ReconciliationRow
        {
            PartId = "MMC0001000",
            PurchaseOrderNumber = "PO-066868",
            PurchaseOrderLineNumber = "1",
            TransactionDate = s_today,
            Quantity = 100,
            SavedLocation = "RECV",
            UnitOfMeasure = "EA",
        };

        return new Model_ReconciliationFinding(
            row,
            outcome,
            "RECV",
            proposedLocation,
            Enum_ReconciliationDestinationSource.Derived,
            $"Reason for {outcome}.",
            difference,
            null
        )
        {
            State = state,
        };
    }
}
