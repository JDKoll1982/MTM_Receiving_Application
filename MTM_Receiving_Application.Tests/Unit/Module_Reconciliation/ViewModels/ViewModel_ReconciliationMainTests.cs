using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Reconciliation.Contracts;
using MTM_Receiving_Application.Module_Reconciliation.Converters;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Reconciliation.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.ViewModels;

/// <summary>
/// The working page opens on today, steps only between active days, filters by
/// outcome and text, and states an empty day explicitly (FR-008, FR-009, FR-010,
/// FR-043, FR-048).
/// </summary>
public sealed class ViewModel_ReconciliationMainTests
{
    private static readonly DateOnly s_today = DateOnly.FromDateTime(DateTime.Today);
    private static readonly DateOnly s_yesterday = s_today.AddDays(-1);

    private readonly Mock<IService_ReconciliationPreview> _preview = new();
    private readonly Mock<IService_ReconciliationDayReader> _dayReader = new();

    [Fact]
    public void ViewModel_ShouldOpen_OnToday()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        viewModel.SelectedDate.Should().Be(s_today);
    }

    [Fact]
    public void SelectedDateOffset_ShouldRoundTripToTheSameDay_InLocalTime()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        viewModel.SelectedDate = new DateOnly(2026, 11, 12);

        // A UTC offset would land midnight of the 12th on the 11th west of Greenwich,
        // so the picker showed the wrong day and every change walked it back one more.
        DateOnly.FromDateTime(viewModel.SelectedDateOffset.Date)
            .Should()
            .Be(new DateOnly(2026, 11, 12));
        viewModel.SelectedDateOffset.Offset.Should().Be(TimeZoneInfo.Local.GetUtcOffset(
            new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Local)));
    }

    [Fact]
    public void SweepOffsets_ShouldRoundTripToTheSameDay_InLocalTime()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        viewModel.SweepStartDate = new DateOnly(2026, 11, 1);
        viewModel.SweepEndDate = new DateOnly(2026, 11, 12);

        DateOnly.FromDateTime(viewModel.SweepStartDateOffset.Date)
            .Should()
            .Be(new DateOnly(2026, 11, 1));
        DateOnly.FromDateTime(viewModel.SweepEndDateOffset.Date)
            .Should()
            .Be(new DateOnly(2026, 11, 12));
    }

    [Fact]
    public void MovementTimeText_ShouldOmitTheTime_WhenVisualHeldOnlyADate()
    {
        var finding = new Model_ReconciliationFinding(
            new Model_ReconciliationRow { PartId = "MMC0000850" },
            Enum_ReconciliationOutcome.Updated,
            "RECV",
            "V-E0-03",
            Enum_ReconciliationDestinationSource.Derived,
            "Moved.",
            null,
            null
        )
        {
            MovementAt = new DateTime(2026, 11, 12, 0, 0, 0, DateTimeKind.Unspecified),
        };

        // A midnight value means Visual recorded no time of day. Showing 00:00 would be
        // a fabricated clock reading.
        finding.MovementTimeText.Should().Be("2026-11-12");
    }

    [Fact]
    public void MovementTimeText_ShouldShowTheTime_WhenVisualRecordedOne()
    {
        var finding = new Model_ReconciliationFinding(
            new Model_ReconciliationRow { PartId = "MMC0000850" },
            Enum_ReconciliationOutcome.Updated,
            "RECV",
            "V-E0-03",
            Enum_ReconciliationDestinationSource.Derived,
            "Moved.",
            null,
            null
        )
        {
            MovementAt = new DateTime(2026, 11, 12, 14, 32, 0, DateTimeKind.Unspecified),
        };

        finding.MovementTimeText.Should().Be("2026-11-12 14:32");
    }

    [Fact]
    public void Finding_ShouldNameTheMoveFromItsBucketEven_WhenTheLineIsNotWritable()
    {
        var bucket = new Model_ReconciliationDestinationBucket
        {
            LocationId = "V-C0-01",
            NetQuantity = 8640m,
            RemainingQuantity = 740m,
            LatestMovementAt = new DateTime(2026, 11, 13, 9, 47, 0, DateTimeKind.Unspecified),
            TransactionUserId = "MLAURIN",
        };

        var finding = new Model_ReconciliationFinding(
            new Model_ReconciliationRow { PartId = "MMC0000667" },
            Enum_ReconciliationOutcome.ExtraSurplus,
            "RECV",
            "V-C0-01",
            Enum_ReconciliationDestinationSource.Derived,
            "Destination V-C0-01 received 8640 but its rows account for 7900, leaving 740 unaccounted for.",
            740m,
            bucket
        );

        // A surplus line is evidence about a move, so the pane names that move even
        // though the line itself cannot be written.
        finding.MovementTimeText.Should().Be("2026-11-13 09:47");
        finding.MovementUserId.Should().Be("MLAURIN");
    }

    [Fact]
    public void Finding_ShouldClearBucketEvidence_WhenTheBucketIsRemoved()
    {
        var bucket = new Model_ReconciliationDestinationBucket
        {
            LocationId = "WC",
            NetQuantity = 100m,
            RemainingQuantity = 100m,
            MovementCount = 2,
            EvidenceLocations = "RECV -> WC",
            TransactionUserId = "JKOLL",
            LatestMovementAt = new DateTime(2026, 12, 30, 11, 55, 0, DateTimeKind.Unspecified),
        };
        var finding = new Model_ReconciliationFinding(
            new Model_ReconciliationRow { PartId = "MMC0000659" },
            Enum_ReconciliationOutcome.ExtraSurplus,
            "RECV",
            "WC",
            Enum_ReconciliationDestinationSource.Derived,
            "Surplus.",
            25m,
            bucket
        );

        finding.MovementCountText.Should().Be("2");
        finding.EvidenceLocationsText.Should().Be("RECV -> WC");

        finding.Bucket = null;

        finding.MovementCountText.Should().BeEmpty();
        finding.EvidenceLocationsText.Should().BeEmpty();
        finding.MovementUserId.Should().BeEmpty();
        finding.MovementTimeText.Should().BeEmpty();
    }

    [Fact]
    public void MovementTimeText_ShouldBeEmpty_WhenTheBucketCarriesNoTime()
    {
        var bucket = new Model_ReconciliationDestinationBucket
        {
            LocationId = "V-C0-01",
            NetQuantity = 8640m,
        };

        var finding = new Model_ReconciliationFinding(
            new Model_ReconciliationRow { PartId = "MMC0000667" },
            Enum_ReconciliationOutcome.NotEnough,
            "RECV",
            "V-C0-01",
            Enum_ReconciliationDestinationSource.Derived,
            "Destination V-C0-01 received less than its rows need.",
            740m,
            bucket
        );

        finding.MovementTimeText.Should().BeEmpty();
    }

    [Fact]
    public async Task GoToNextDay_ShouldMove_OnlyToADayThatHoldsRows()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(viewModel, YahooDay(s_today));
        StubDay(viewModel, YahooDay(s_yesterday.AddDays(-5)));
        _dayReader
            .Setup(reader => reader.FindNearestActiveDayAsync(s_today, 1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<DateOnly?>(s_yesterday.AddDays(-5)));

        await viewModel.GoToNextDayCommand.ExecuteAsync(null);

        viewModel.SelectedDate.Should().Be(s_yesterday.AddDays(-5));
        _preview.Verify(preview => preview.PreviewDayAsync(s_yesterday.AddDays(-5)), Times.Once);
    }

    [Fact]
    public async Task GoToNextDay_ShouldStayPut_WhenNoLaterDayHoldsRows()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(viewModel, YahooDay(s_today));
        _dayReader
            .Setup(reader => reader.FindNearestActiveDayAsync(s_today, 1))
            .ReturnsAsync(Model_Dao_Result_Factory.Success<DateOnly?>(null));

        await viewModel.GoToNextDayCommand.ExecuteAsync(null);

        viewModel.SelectedDate.Should().Be(s_today);
    }

    [Fact]
    public async Task GoToToday_ShouldReturnFromAnyPosition_InOneAction()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(viewModel, YahooDay(s_today));

        await viewModel.GoToTodayCommand.ExecuteAsync(null);

        viewModel.SelectedDate.Should().Be(s_today);
        _preview.Verify(preview => preview.PreviewDayAsync(s_today), Times.Once);
    }

    [Fact]
    public async Task Filters_ShouldNarrowTheVisibleGrid_ByOutcomeAndText()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated),
                Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.Unchanged),
                Finding("MMC0003000", "PO-066999", Enum_ReconciliationOutcome.NotEnough)
            )
        );

        await viewModel.LoadSelectedDateAsync();
        viewModel.VisibleFindings.Should().HaveCount(2);

        viewModel.OutcomeFilter = Enum_ReconciliationOutcome.NotEnough;
        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0003000");

        viewModel.OutcomeFilter = null;
        viewModel.TextFilter = "066868";
        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PurchaseOrderNumber.Should().Be("PO-066868");

        viewModel.TextFilter = "mmc0003";
        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0003000");
    }

    [Fact]
    public void OutcomeChoices_ShouldOfferEveryNamedOutcome_FromThePinnedText()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        viewModel.OutcomeFilterChoices.Should().HaveCount(
            Enum.GetValues<Enum_ReconciliationOutcome>().Length + 1
        );
        viewModel.OutcomeFilterChoices[0].Outcome.Should().BeNull();
        viewModel.OutcomeFilterChoices[0].DisplayText.Should().Be("All outcomes");
        viewModel
            .OutcomeFilterChoices.Skip(1)
            .Select(choice => choice.Outcome)
            .Should()
            .BeEquivalentTo(Enum.GetValues<Enum_ReconciliationOutcome>());
        viewModel
            .OutcomeFilterChoices.Should()
            .Contain(choice => choice.Outcome == Enum_ReconciliationOutcome.Unchanged);
        viewModel
            .OutcomeFilterChoices.Skip(1)
            .Should()
            .OnlyContain(choice =>
                choice.DisplayText
                == Converter_ReconciliationOutcomeText.GetDisplayText(choice.Outcome!.Value)
            );
    }

    [Fact]
    public async Task AGrid_ShouldHideMatchingLinesUntilTheUnchangedFilterAsks_ForThem()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated),
                Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.Unchanged)
            )
        );

        await viewModel.LoadSelectedDateAsync();

        viewModel.Findings.Should().HaveCount(2);
        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0001000");

        viewModel.OutcomeFilterChoice = viewModel
            .OutcomeFilterChoices.Single(choice =>
                choice.Outcome == Enum_ReconciliationOutcome.Unchanged
            );

        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0002000");
        viewModel.GroupedFindings.Should().ContainSingle();

        viewModel.OutcomeFilterChoice = viewModel.OutcomeFilterChoices[0];

        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0001000");
    }

    [Fact]
    public async Task AGroup_ShouldKeepItsRowsListed_UntilItsHeaderIsClickedShut()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated),
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.NotEnough),
                Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.Updated)
            )
        );

        await viewModel.LoadSelectedDateAsync();

        viewModel.GroupedFindings.Should().HaveCount(2);

        Model_ReconciliationFindingGroup first = viewModel.GroupedFindings[0];
        first.Should().HaveCount(2, "a group holds its own lines whether or not it is folded");
        viewModel.GridRows.Should().HaveCount(5, "two headers plus the three lines they hold");

        viewModel.ToggleGroupCommand.Execute(first.Key);

        viewModel
            .GroupedFindings[0]
            .Should()
            .HaveCount(2, "the row count stays readable while the group is folded shut");
        viewModel
            .GroupedFindings[0]
            .IsCollapsed.Should()
            .BeTrue("the header the grid lists is the same group, folded");
        viewModel.GridRows.Should().HaveCount(3, "the folded group lists its header and no lines");
        viewModel
            .GridRows[0]
            .Should()
            .BeSameAs(
                viewModel.GroupedFindings[0],
                "the folded group still lists its header first"
            );

        viewModel.ToggleGroupCommand.Execute(viewModel.GroupedFindings[0].Key);

        viewModel.GroupedFindings[0].IsCollapsed.Should().BeFalse();
        viewModel.GridRows.Should().HaveCount(5, "unfolding lists the group's lines again");
    }

    [Fact]
    public async Task SelectingAGroupHeader_ShouldLeaveTheSelectedLineAlone_WhenTheHeaderIsToggled()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated))
        );

        await viewModel.LoadSelectedDateAsync();

        viewModel.SelectedFinding = viewModel.VisibleFindings[0];
        Model_ReconciliationFinding selected = viewModel.SelectedFinding!;
        Model_ReconciliationFindingGroup header = viewModel.GroupedFindings[0];

        viewModel.SelectedGridRow = header;

        viewModel
            .SelectedFinding.Should()
            .BeSameAs(selected, "a group header is not a line the detail pane can show");
    }

    [Fact]
    public async Task OutcomeSelector_ShouldDriveTheFilterAndClearBack_ToEveryVisibleOutcome()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated),
                Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.NotEnough),
                Finding("MMC0003000", "PO-066999", Enum_ReconciliationOutcome.Unchanged)
            )
        );

        await viewModel.LoadSelectedDateAsync();
        viewModel.OutcomeFilterChoice!.Outcome.Should().BeNull();
        viewModel.VisibleFindings.Should().HaveCount(2);

        viewModel.OutcomeFilterChoice = viewModel.OutcomeFilterChoices.Single(choice =>
            choice.Outcome == Enum_ReconciliationOutcome.NotEnough
        );

        viewModel.OutcomeFilter.Should().Be(Enum_ReconciliationOutcome.NotEnough);
        viewModel.VisibleFindings.Should().ContainSingle()
            .Which.Row.PartId.Should().Be("MMC0002000");

        viewModel.OutcomeFilterChoice = viewModel.OutcomeFilterChoices[0];

        viewModel.OutcomeFilter.Should().BeNull();
        viewModel.VisibleFindings.Should().HaveCount(2);
    }

    [Fact]
    public async Task Load_ShouldShowTheRuns_InforVisualUserAttribution()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        Model_ReconciliationDay day = Day(
            Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated)
        );
        day.Run = new Model_ReconciliationRun
        {
            RunId = Guid.NewGuid(),
            Day = s_today,
            StartedAt = DateTime.Now,
            VisualUserId = "vuser, vuser2",
        };
        StubDay(viewModel, day);

        await viewModel.LoadSelectedDateAsync();

        viewModel.VisualUserText.Should().Be("vuser, vuser2");
    }

    [Fact]
    public async Task AFailedDay_ShouldClearTheWholePage_RatherThanShowThePreviousDay()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        Model_ReconciliationFinding moved = Finding(
            "MMC0001000",
            "PO-066868",
            Enum_ReconciliationOutcome.Updated
        );
        moved.State = Enum_ReconciliationFindingState.Writable;

        Model_ReconciliationDay good = Day(
            moved,
            Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.NotEnough),
            Finding("MMC0003000", "PO-066999", Enum_ReconciliationOutcome.Unchanged)
        );
        good.Run = new Model_ReconciliationRun
        {
            RunId = Guid.NewGuid(),
            Day = s_today,
            StartedAt = DateTime.Now,
            FinishedAt = DateTime.Now,
            VisualUserId = "vuser",
        };
        StubDay(viewModel, good);

        await viewModel.LoadSelectedDateAsync();
        viewModel.VisualUserText.Should().Be("vuser");
        viewModel.RunIdentifier.Should().NotBeEmpty();
        viewModel.GroupedFindings.Should().HaveCount(2);
        viewModel.SelectedFinding.Should().BeSameAs(moved);
        viewModel.DestinationField.Should().Be("SHIP");
        viewModel.UnresolvedCount.Should().Be(1);
        viewModel.TotalLineCount.Should().BeGreaterThan(0);
        viewModel.CurrentLineIndex.Should().BeGreaterThan(0);

        _preview
            .Setup(preview => preview.PreviewDayAsync(s_yesterday))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReconciliationDay>(
                    "The day could not be read."
                )
            );

        await viewModel.SelectDateAsync(s_yesterday);

        viewModel.DayState.Should().Be(Enum_ReconciliationDayState.Failed);
        viewModel.FailureMessage.Should().Be("The day could not be read.");
        viewModel.VisualUserText.Should().BeEmpty();
        viewModel.RunIdentifier.Should().BeEmpty();
        viewModel.RunDurationText.Should().BeEmpty();
        viewModel.Findings.Should().BeEmpty();
        viewModel.VisibleFindings.Should().BeEmpty();
        viewModel.GroupedFindings.Should().BeEmpty();
        viewModel.SelectedFinding.Should().BeNull();
        viewModel.DestinationField.Should().BeEmpty();
        viewModel.UnresolvedCount.Should().Be(0);
        viewModel.TotalLineCount.Should().Be(0);
        viewModel.CurrentLineIndex.Should().Be(0);
        viewModel.Summary.Scanned.Should().Be(0);
        viewModel.Summary.TotalAccounted.Should().Be(0);
        viewModel.EmptyStateMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task AFailedDay_ShouldClearTheEmptyStateMessageTheEarlierDaySet_WhenTheNextDayFails()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(viewModel, Day());

        await viewModel.LoadSelectedDateAsync();
        viewModel.EmptyStateMessage.Should().NotBeNullOrWhiteSpace();

        _preview
            .Setup(preview => preview.PreviewDayAsync(s_yesterday))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReconciliationDay>(
                    "The day could not be read."
                )
            );

        await viewModel.SelectDateAsync(s_yesterday);

        viewModel.EmptyStateMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task AnAllMatchingDay_ShouldPointAtTheFilter_UntilTheFilterIsChosen()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(
                Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Unchanged),
                Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.Unchanged)
            )
        );

        await viewModel.LoadSelectedDateAsync();

        viewModel.VisibleFindings.Should().BeEmpty();
        viewModel.EmptyStateMessage.Should().Contain("Choose the Unchanged outcome");

        viewModel.OutcomeFilterChoice = viewModel
            .OutcomeFilterChoices.Single(choice =>
                choice.Outcome == Enum_ReconciliationOutcome.Unchanged
            );

        viewModel.VisibleFindings.Should().HaveCount(2);
        viewModel.EmptyStateMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task Load_ShouldReportTheEmptyState_ForADayWithNoRows()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(viewModel, Day());

        await viewModel.LoadSelectedDateAsync();

        viewModel.Findings.Should().BeEmpty();
        viewModel.EmptyStateMessage.Should().NotBeNullOrWhiteSpace();
        viewModel.DayState.Should().Be(Enum_ReconciliationDayState.Previewed);
    }

    [Fact]
    public async Task ADayOfCandidacySkips_Should_NotClaimTheOperatorSkippedIt()
    {
        ViewModel_ReconciliationMain viewModel = Build();

        // The preview marks a row Skipped when it cannot be assessed at all, and leaves its
        // state Proposed. Those rows are still in the grid, so the page must not tell the
        // operator they skipped the day or send them to reload it.
        var rowWithoutPart = new Model_ReconciliationRow
        {
            PartId = string.Empty,
            PurchaseOrderNumber = string.Empty,
            PurchaseOrderLineNumber = "1",
            TransactionDate = s_today,
            Quantity = 10,
            SavedLocation = "RECV",
            UnitOfMeasure = "EA",
        };

        Model_ReconciliationDay day = Day(
            new Model_ReconciliationFinding(
                rowWithoutPart,
                Enum_ReconciliationOutcome.Skipped,
                "RECV",
                string.Empty,
                Enum_ReconciliationDestinationSource.Derived,
                "The row has no part, so it cannot be matched to a movement.",
                null,
                null
            )
        );
        StubDay(viewModel, day);

        await viewModel.LoadSelectedDateAsync();

        viewModel.EmptyStateMessage.Should().NotContain("skipped for this session");
        viewModel.EmptyStateMessage.Should().NotContain("Reload the day");
        viewModel.EmptyStateMessage.Should().NotContain("already matches");
    }

    [Fact]
    public async Task TheDaySummary_ShouldCarryTheDayReconciledAndItsRunId_WhenTheDayHasARun()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        Model_ReconciliationDay day = Day(
            Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated)
        );
        var runId = Guid.NewGuid();
        day.Run = new Model_ReconciliationRun
        {
            RunId = runId,
            Day = s_today,
            StartedAt = DateTime.Now,
            FinishedAt = DateTime.Now,
        };
        StubDay(viewModel, day);

        await viewModel.LoadSelectedDateAsync();

        // FR-049: the day reconciled and a copyable run id, on the page rather than in the log.
        viewModel.DayHeaderText.Should().Be(s_today.ToString("yyyy-MM-dd"));
        viewModel.RunIdentifier.Should().Be(runId.ToString("D"));
        viewModel.HasRunIdentifier.Should().BeTrue();
    }

    [Fact]
    public async Task AFailedDay_ShouldClearTheDayAndTheRunIdTheStripShows_WhenThePreviewFails()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        Model_ReconciliationDay good = Day(
            Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated)
        );
        good.Run = new Model_ReconciliationRun
        {
            RunId = Guid.NewGuid(),
            Day = s_today,
            StartedAt = DateTime.Now,
            FinishedAt = DateTime.Now,
        };
        StubDay(viewModel, good);

        await viewModel.LoadSelectedDateAsync();
        viewModel.HasRunIdentifier.Should().BeTrue();

        _preview
            .Setup(preview => preview.PreviewDayAsync(s_yesterday))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReconciliationDay>(
                    "The day could not be read."
                )
            );

        await viewModel.SelectDateAsync(s_yesterday);

        viewModel.RunIdentifier.Should().BeEmpty();
        viewModel.HasRunIdentifier.Should().BeFalse("the strip must not offer a copy action for no id");
    }

    [Fact]
    public async Task AnAllSkippedDay_ShouldSayItWasSkipped_RatherThanThatItMatches()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        Model_ReconciliationDay day = Day(
            Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Skipped),
            Finding("MMC0002000", "PO-066914", Enum_ReconciliationOutcome.Skipped)
        );

        foreach (Model_ReconciliationFinding finding in day.Findings)
        {
            finding.State = Enum_ReconciliationFindingState.SkippedForRun;
        }

        StubDay(viewModel, day);

        await viewModel.LoadSelectedDateAsync();

        // FR-048 names both states, and a skipped line did not match anything.
        viewModel.EmptyStateMessage.Should().Contain("skipped for this session");
        viewModel.EmptyStateMessage.Should().NotContain("already matches");
        viewModel.EmptyStateMessage.Should().NotContain("Choose the Unchanged outcome");
    }

    [Fact]
    public async Task ADisagreeingResidual_ShouldBeStatedOnThePageNotOnly_InALineReason()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        Model_ReconciliationDay day = Day(
            Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.NotEnough)
        );
        day.Summary.ResidualDisagreement = true;
        StubDay(viewModel, day);

        await viewModel.LoadSelectedDateAsync();

        // FR-024 and FR-048: a page-level state, so it does not depend on a line being read.
        viewModel.HasResidualDisagreement.Should().BeTrue();
        viewModel.ResidualDisagreementText.Should().NotBeNullOrWhiteSpace();
        viewModel.ResidualDisagreementText.Should().Contain("does not agree with live on-hand");
    }

    [Fact]
    public async Task AnAgreeingResidual_ShouldSay_NothingOnThePage()
    {
        ViewModel_ReconciliationMain viewModel = Build();
        StubDay(
            viewModel,
            Day(Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated))
        );

        await viewModel.LoadSelectedDateAsync();

        viewModel.HasResidualDisagreement.Should().BeFalse();
        viewModel.ResidualDisagreementText.Should().BeEmpty();
    }

    private static Model_ReconciliationDay YahooDay(DateOnly date) =>
        Day(date, Finding("MMC0001000", "PO-066868", Enum_ReconciliationOutcome.Updated));

    private void StubDay(ViewModel_ReconciliationMain viewModel, Model_ReconciliationDay day)
    {
        _preview.Setup(preview => preview.PreviewDayAsync(day.Date))
            .ReturnsAsync(Model_Dao_Result_Factory.Success(day));
    }

    private ViewModel_ReconciliationMain Build() =>
        new(
            _preview.Object,
            _dayReader.Object,
            new Mock<IService_ReconciliationWriteService>().Object,
            new Mock<IService_ReconciliationSettings>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

    private static Model_ReconciliationDay Day(params Model_ReconciliationFinding[] findings) =>
        Day(s_today, findings);

    private static Model_ReconciliationDay Day(
        DateOnly date,
        params Model_ReconciliationFinding[] findings
    ) =>
        new()
        {
            Date = date,
            HasActivity = findings.Length > 0,
            Rows = findings.Select(finding => finding.Row).ToList(),
            Findings = findings,
            State = Enum_ReconciliationDayState.Previewed,
            Summary = new Model_ReconciliationDaySummary
            {
                Scanned = findings.Length,
                Unchanged = findings.Count(finding =>
                    finding.Outcome is Enum_ReconciliationOutcome.Unchanged
                ),
                Written = findings.Count(finding =>
                    finding.Outcome is Enum_ReconciliationOutcome.Updated
                ),
                Unresolved = findings.Count(finding =>
                    finding.Outcome is Enum_ReconciliationOutcome.NotEnough
                ),
            },
        };

    private static Model_ReconciliationFinding Finding(
        string partId,
        string purchaseOrderNumber,
        Enum_ReconciliationOutcome outcome
    )
    {
        var row = new Model_ReconciliationRow
        {
            PartId = partId,
            PurchaseOrderNumber = purchaseOrderNumber,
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
            outcome is Enum_ReconciliationOutcome.Updated ? "SHIP" : string.Empty,
            Enum_ReconciliationDestinationSource.Derived,
            $"Reason for {outcome}.",
            outcome is Enum_ReconciliationOutcome.NotEnough ? 12m : null,
            null
        );
    }
}
