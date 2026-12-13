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
using MTM_Receiving_Application.Module_Reprint.Settings;
using MTM_Receiving_Application.Module_Reprint.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reprint.ViewModels;

/// <summary>
/// Covers what Reprint Labels offers when there is no live handoff: the columns and search options
/// the operator can reach, the two recency presets that cut on the time each history record was
/// written, the way clearing a batch filter returns the page to date search, and the statement an
/// already-queued row makes about who queued it and when.
/// </summary>
public sealed class ViewModel_Reprint_RecencyTests
{
    [Fact]
    public async Task LoadRecent24HoursCommand_ShouldFindThePreviousDaysBatch_WhenThePageStartsWithoutAHandoff()
    {
        var viewModel = CreateReceivingViewModel(
            load: _ =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            new()
                            {
                                HistoryId = "1",
                                RecordDate = DateTime.Today.AddDays(-1),
                                Part = "MMC000767",
                                Quantity = 1000m,
                                CreatedAt = DateTime.Now.AddHours(-20),
                            },
                            new()
                            {
                                HistoryId = "2",
                                RecordDate = DateTime.Today.AddDays(-3),
                                Part = "MMC000659",
                                Quantity = 500m,
                                CreatedAt = DateTime.Now.AddDays(-3),
                            },
                        }
                    )
                )
        );
        await viewModel.ActivateAsync();
        viewModel.HistoryRows.Should().HaveCount(2);

        await viewModel.LoadRecent24HoursCommand.ExecuteAsync(null);

        viewModel.IsRecencyFilterActive.Should().BeTrue();
        viewModel.HistoryRows.Should().ContainSingle().Which.HistoryId.Should().Be("1");
    }

    [Fact]
    public async Task LoadRecent7DaysCommand_ShouldKeepARowWrittenThreeDaysAgo_WhenTheWindowIsSevenDays()
    {
        var viewModel = CreateReceivingViewModel(
            load: _ =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            new()
                            {
                                HistoryId = "1",
                                RecordDate = DateTime.Today.AddDays(-3),
                                Part = "MMC000767",
                                Quantity = 1000m,
                                CreatedAt = DateTime.Now.AddDays(-3),
                            },
                            new()
                            {
                                HistoryId = "2",
                                RecordDate = DateTime.Today.AddDays(-9),
                                Part = "MMC000659",
                                Quantity = 500m,
                                CreatedAt = DateTime.Now.AddDays(-9),
                            },
                        }
                    )
                )
        );
        await viewModel.ActivateAsync();

        await viewModel.LoadRecent7DaysCommand.ExecuteAsync(null);

        viewModel.HistoryRows.Should().ContainSingle().Which.HistoryId.Should().Be("1");
        viewModel.Recent7DaysText.Should().Be(
            ReprintSettingsKeys.StringDefaults[ReprintSettingsKeys.UiText.RecentlyModified7d]
        );
    }

    [Fact]
    public async Task LoadTodayCommand_ShouldDropTheRecencyWindow_WhenADatePresetIsChosen()
    {
        var viewModel = CreateReceivingViewModel();
        await viewModel.ActivateAsync();
        await viewModel.LoadRecent24HoursCommand.ExecuteAsync(null);
        viewModel.IsRecencyFilterActive.Should().BeTrue();

        await viewModel.LoadTodayCommand.ExecuteAsync(null);

        viewModel.IsRecencyFilterActive.Should().BeFalse();
    }

    [Fact]
    public async Task ActivateAsync_ShouldOfferHeatLotAsASearchOption_WhenTheReceivingPageOpens()
    {
        var viewModel = CreateReceivingViewModel();

        await viewModel.ActivateAsync();

        viewModel.SearchByOptions.Should().Contain(option => option.Key == "heat");
    }

    [Fact]
    public async Task ActivateAsync_ShouldOfferLocationAsASearchOption_WhenTheReceivingPageOpens()
    {
        var viewModel = CreateReceivingViewModel();

        await viewModel.ActivateAsync();

        viewModel.SearchByOptions.Should().Contain(option => option.Key == "location");
    }

    [Fact]
    public async Task ActivateAsync_ShouldOfferLocationVisibleAndHeatLotHidden_WhenNoPreferenceIsStored()
    {
        var viewModel = CreateReceivingViewModel(load: _ => LoadOneRow());

        await viewModel.ActivateAsync();

        viewModel.ColumnOptions.Single(option => option.Key == "Location").IsVisible.Should().BeTrue();
        viewModel.ColumnOptions.Single(option => option.Key == "HeatLot").IsVisible.Should().BeFalse();
        viewModel.HistoryRows.Should().OnlyContain(row => row.ShowLocationColumn);
        viewModel.HistoryRows.Should().OnlyContain(row => !row.ShowHeatLotColumn);
        viewModel.LocationColumnHeader.Should().Be("Location");
        viewModel.HeatLotColumnHeader.Should().Be("Heat / Lot");
    }

    [Fact]
    public async Task ActivateAsync_ShouldMatchTheStoredPreference_WhenTheColumnChoiceIsReloaded()
    {
        var viewModel = CreateReceivingViewModel(
            storedColumnPreference: "Date,Part,Qty,Reference,HeatLot",
            load: _ => LoadOneRow()
        );

        await viewModel.ActivateAsync();

        viewModel.ColumnOptions.Should().ContainSingle(option => option.Key == "Location" && !option.IsVisible);
        viewModel.ColumnOptions.Should().ContainSingle(option => option.Key == "HeatLot" && option.IsVisible);
        viewModel.HistoryRows.Should().OnlyContain(row => !row.ShowLocationColumn && row.ShowHeatLotColumn);
    }

    [Fact]
    public async Task ActivateAsync_ShouldStateWhoQueuedAnAlreadyQueuedRowAndWhen_WhenNoBatchIsActive()
    {
        var queuedAt = new DateTime(2026, 12, 4, 9, 30, 0);
        var viewModel = CreateReceivingViewModel(
            load: _ =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            new()
                            {
                                HistoryId = "1",
                                RecordDate = DateTime.Today,
                                Part = "MMC000767",
                                Quantity = 1000m,
                                CreatedAt = DateTime.Now,
                                AlreadyQueued = true,
                                QueuedBy = "TEST-QUEUER",
                                QueuedAt = queuedAt,
                            },
                        }
                    )
                )
        );

        await viewModel.ActivateAsync();

        var row = viewModel.HistoryRows.Should().ContainSingle().Subject;
        row.IsQueuedByCurrentBatch.Should().BeFalse();
        row.QueuedDetailText.Should().Contain("TEST-QUEUER");
        row.QueuedDetailText.Should().Contain(queuedAt.ToString("g"));
        row.QueuedDetailText.Should().NotContain("this batch");
    }

    [Fact]
    public async Task ActivateAsync_ShouldDistinguishThisBatchesQueueRecordFromAnEarlierRun_WhenTheBatchHasRowsFromBoth()
    {
        var handoff = new Service_ReprintBatchHandoff();
        handoff.Set(
            new Model_ReprintBatchHandoff
            {
                BatchId = "B-20261204-001",
                SourcePartId = "MMC000659",
                TargetPartId = "MMC000767",
                AffectedHistoryIds = ["1", "2"],
                AffectedLoadIds = ["L1", "L2"],
                CreatedUtc = DateTime.UtcNow.AddMinutes(-5),
                CreatedByUserId = 42,
            }
        );

        var queuedByThisBatch = DateTime.Now.AddMinutes(-1);
        var queuedByAnEarlierRun = DateTime.Now.AddHours(-3);
        var viewModel = CreateReceivingViewModel(
            handoff: handoff,
            load: _ =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            QueuedRow("1", "L1", "TEST-THIS-RUN", queuedByThisBatch),
                            QueuedRow("2", "L2", "TEST-EARLIER-RUN", queuedByAnEarlierRun),
                        }
                    )
                )
        );

        await viewModel.ActivateAsync();

        var thisBatch = viewModel.HistoryRows.Single(row => row.HistoryId == "1");
        var earlier = viewModel.HistoryRows.Single(row => row.HistoryId == "2");
        thisBatch.IsQueuedByCurrentBatch.Should().BeTrue();
        earlier.IsQueuedByCurrentBatch.Should().BeFalse();
        thisBatch.QueuedDetailText.Should().Contain("this batch");
        earlier.QueuedDetailText.Should().Contain("earlier run");
        thisBatch.QueuedDetailText.Should().NotBe(earlier.QueuedDetailText);
    }

    [Fact]
    public async Task ActivateAsync_ShouldNarrowTheGridToTheBatchesRows_WhenAHandoffIsPresent()
    {
        var handoff = new Service_ReprintBatchHandoff();
        handoff.Set(
            new Model_ReprintBatchHandoff
            {
                BatchId = "B-20261204-001",
                SourcePartId = "MMC000659",
                TargetPartId = "MMC000767",
                AffectedHistoryIds = ["1"],
                AffectedLoadIds = ["L1"],
                CreatedUtc = DateTime.UtcNow,
                CreatedByUserId = 42,
            }
        );

        var viewModel = CreateReceivingViewModel(
            handoff: handoff,
            load: _ =>
                Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            QueuedRow("1", "L1", "TEST-USER", DateTime.Now),
                            QueuedRow("2", "L2", "TEST-USER", DateTime.Now),
                        }
                    )
                )
        );

        await viewModel.ActivateAsync();

        viewModel.IsBatchFilterActive.Should().BeTrue();
        viewModel.HistoryRows.Should().ContainSingle().Which.HistoryId.Should().Be("1");

        await viewModel.ClearBatchFilterCommand.ExecuteAsync(null);

        viewModel.HistoryRows.Should().HaveCount(2);
    }

    [Fact]
    public async Task ActivateAsync_ShouldKeepHeatLotVisible_WhenTheStoredPreferenceIncludesIt()
    {
        var viewModel = CreateReceivingViewModel(storedColumnPreference: "Date,Part,Qty,Reference,HeatLot");

        await viewModel.ActivateAsync();

        viewModel.ColumnOptions.Should().ContainSingle(option => option.Key == "HeatLot" && option.IsVisible);
        viewModel.HistoryRows.Should().OnlyContain(row => row.ShowHeatLotColumn);
    }

    [Fact]
    public async Task ActivateAsync_ShouldHideHeatLot_WhenTheStoredPreferenceLeavesItOut()
    {
        var viewModel = CreateReceivingViewModel(storedColumnPreference: "Date,Part,Qty,Reference");

        await viewModel.ActivateAsync();

        viewModel.ColumnOptions.Should().ContainSingle(option => option.Key == "HeatLot" && !option.IsVisible);
        viewModel.HistoryRows.Should().OnlyContain(row => !row.ShowHeatLotColumn);
    }

    [Fact]
    public async Task ApplyAndPersistColumnVisibilityAsync_ShouldSaveTheLocationChoice_WhenItIsTurnedOff()
    {
        string? savedValue = null;
        var viewModel = CreateReceivingViewModel(
            onColumnPreferenceSaved: value => savedValue = value
        );
        await viewModel.ActivateAsync();

        viewModel.ColumnOptions.Single(option => option.Key == "Location").IsVisible = false;
        await viewModel.ApplyAndPersistColumnVisibilityAsync();

        savedValue.Should().Be("Date,Part,Qty,Reference");
    }

    [Fact]
    public async Task ClearBatchFilterAsync_ShouldRestoreDateSearch_WhenABatchFilterIsActive()
    {
        var handoff = new Service_ReprintBatchHandoff();
        handoff.Set(
            new Model_ReprintBatchHandoff
            {
                BatchId = "B-20261204-001",
                SourcePartId = "MMC000659",
                TargetPartId = "MMC000767",
                AffectedHistoryIds = ["1"],
                AffectedLoadIds = ["L1"],
                CreatedByUserId = 42,
            }
        );

        Model_ReprintHistoryFilter? lastFilter = null;
        var viewModel = CreateReceivingViewModel(
            handoff: handoff,
            load: filter =>
            {
                lastFilter = filter;
                return Task.FromResult(
                    Model_Dao_Result_Factory.Success(
                        new List<Model_ReprintHistoryRow>
                        {
                            new()
                            {
                                HistoryId = "1",
                                RecordDate = DateTime.Today,
                                Part = "MMC000767",
                                Quantity = 1000m,
                                CreatedAt = DateTime.Now,
                            },
                        }
                    )
                );
            }
        );

        await viewModel.ActivateAsync();
        viewModel.IsBatchFilterActive.Should().BeTrue();

        await viewModel.ClearBatchFilterCommand.ExecuteAsync(null);

        viewModel.IsBatchFilterActive.Should().BeFalse();
        viewModel.IsRecencyFilterActive.Should().BeFalse();
        lastFilter!.StartDate.Should().Be(DateTime.Today);
        lastFilter.EndDate.Should().Be(DateTime.Today);
        lastFilter.SearchBy.Should().Be("part");
    }

    private static Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> LoadOneRow() =>
        Task.FromResult(
            Model_Dao_Result_Factory.Success(
                new List<Model_ReprintHistoryRow>
                {
                    new()
                    {
                        HistoryId = "1",
                        RecordDate = DateTime.Today,
                        Part = "MMC000767",
                        Quantity = 1000m,
                        Location = "V-F0-07",
                        CreatedAt = DateTime.Now,
                    },
                }
            )
        );

    private static Model_ReprintHistoryRow QueuedRow(
        string historyId,
        string loadId,
        string queuedBy,
        DateTime queuedAt
    ) =>
        new()
        {
            HistoryId = historyId,
            LoadId = loadId,
            RecordDate = DateTime.Today,
            Part = "MMC000767",
            Quantity = 1000m,
            CreatedAt = DateTime.Now,
            AlreadyQueued = true,
            QueuedBy = queuedBy,
            QueuedAt = queuedAt,
        };

    private static ViewModel_Reprint_Receiving CreateReceivingViewModel(
        string? storedColumnPreference = null,
        Action<string>? onColumnPreferenceSaved = null,
        Service_ReprintBatchHandoff? handoff = null,
        Func<Model_ReprintHistoryFilter, Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>>>? load = null
    )
    {
        var settingsCore = new Mock<IService_SettingsCoreFacade>();
        settingsCore
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                (string _, string key, int? _) =>
                    storedColumnPreference is not null
                    && key == ReprintSettingsKeys.UserPreferences.ReceivingColumns
                        ? Model_Dao_Result_Factory.Success(
                            new Model_SettingsValue { Value = storedColumnPreference }
                        )
                        : Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not configured")
            );
        settingsCore
            .Setup(service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                (string _, string _, string value, int? _) =>
                {
                    onColumnPreferenceSaved?.Invoke(value);
                    return Model_Dao_Result_Factory.Success();
                }
            );

        var reprintService = new Mock<IService_Reprint_Receiving>();
        reprintService
            .Setup(service => service.GetReprintHistoryAsync(It.IsAny<Model_ReprintHistoryFilter>()))
            .Returns(
                (Model_ReprintHistoryFilter filter) =>
                    load?.Invoke(filter)
                    ?? Task.FromResult(
                        Model_Dao_Result_Factory.Success(new List<Model_ReprintHistoryRow>())
                    )
            );
        reprintService
            .Setup(service => service.GetEnabledLotMarkingPartsAsync())
            .ReturnsAsync(new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        return new ViewModel_Reprint_Receiving(
            reprintService.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            settingsCore.Object,
            new Mock<IService_UserSessionManager>().Object,
            handoff ?? new Service_ReprintBatchHandoff()
        );
    }
}
