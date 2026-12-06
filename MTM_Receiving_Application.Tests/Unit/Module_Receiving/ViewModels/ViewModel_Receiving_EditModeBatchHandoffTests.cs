using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers the save seam: what a save publishes to Reprint, what a failed or short save publishes,
/// and the promise that saving never prints anything.
/// </summary>
public sealed class ViewModel_Receiving_EditModeBatchHandoffTests
{
    [Fact]
    public async Task SaveAsync_ShouldPublishOneBatchWithTheSkidsStorageAccepted_WhenTheSaveSucceeds()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var published = 0;
        handoff.HandoffChanged += (_, _) => published++;

        var loads = ThreeSkids();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            reprintHandoff: handoff
        );

        foreach (var load in loads)
        {
            load.IsSelected = true;
        }

        await viewModel.SaveCommand.ExecuteAsync(null);

        published.Should().Be(1);

        var batch = handoff.Current;
        batch.Should().NotBeNull();
        batch!.BatchId.Should().MatchRegex(@"^B-\d{8}-\d{3}$");
        batch.SourceModule.Should().Be("Module_Receiving");
        batch.SourcePartId.Should().Be("MMC000659");
        batch.TargetPartId.Should().Be("MMC000659");
        batch.AffectedLoadIds.Should().BeEquivalentTo(loads.Select(load => load.LoadID.ToString()));
        batch.AffectedLocations.Should().BeEquivalentTo("V-F0-07", "V-F0-09");
        batch.SelectedTotal.Should().Be(6000m);
        batch.ExpectedTotal.Should().BeNull();
        batch.Variance.Should().BeNull();
        batch.Tolerance.Should().Be(25m);
        batch.CreatedByUserId.Should().Be(42);
        batch.SourceMode.Should().Be(Enum_DataSourceType.Memory);
        batch.CreatedUtc.Should().BeCloseTo(DateTime.UtcNow, TimeSpan.FromMinutes(1));
    }

    [Fact]
    public async Task SaveAsync_ShouldPublishNothing_WhenValidationFails()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var published = 0;
        handoff.HandoffChanged += (_, _) => published++;

        var loads = ThreeSkids();
        loads[1].WeightQuantity = 0m;

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            reprintHandoff: handoff
        );

        await viewModel.SaveCommand.ExecuteAsync(null);

        published.Should().Be(0);
        handoff.Current.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_ShouldReportTheShortfallAndKeepUnpersistedRowsMarked_WhenStorageAcceptsFewerRows()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .Setup(service => service.DeleteCurrentLabelDataAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(0);
        mysql
            .Setup(service => service.UpdateCurrentLabelDataAsync(It.IsAny<List<Model_ReceivingLoad>>()))
            .ReturnsAsync(2);

        var loads = ThreeSkids();
        foreach (var load in loads)
        {
            load.HasPendingBatchChange = true;
        }

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            reprintHandoff: handoff,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.CurrentLabels;

        await viewModel.SaveCommand.ExecuteAsync(null);

        var batch = handoff.Current;
        batch.Should().NotBeNull();
        batch!.AffectedLoadIds.Should().HaveCount(2);
        viewModel.StatusMessage.Should().Contain("1 row did not save");
        viewModel.StatusMessage.Should().Contain(batch.BatchId);

        loads[0].HasPendingBatchChange.Should().BeFalse();
        loads[1].HasPendingBatchChange.Should().BeFalse();
        loads[2].HasPendingBatchChange.Should().BeTrue();
    }

    [Fact]
    public async Task BatchHandoff_ShouldLiveOnlyForTheSession_WhenABatchHasBeenPublished()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            ThreeSkids(),
            reprintHandoff: handoff
        );

        await viewModel.SaveCommand.ExecuteAsync(null);

        handoff.Current.Should().NotBeNull();
        new Service_ReprintBatchHandoff().Current.Should().BeNull();
    }

    [Fact]
    public async Task SaveAsync_ShouldNotPrintOrTouchLabels_WhenTheBatchIsPublished()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var labelData = new Mock<IService_ReceivingLabelData>();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            ThreeSkids(),
            reprintHandoff: handoff,
            labelDataService: labelData.Object
        );

        var reportRequested = false;
        viewModel.BatchReportRequested += (_, _) => reportRequested = true;

        await viewModel.SaveCommand.ExecuteAsync(null);

        handoff.Current.Should().NotBeNull();
        labelData.Invocations.Should().BeEmpty();
        reportRequested.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_ShouldCarryTheBatchIdOnEveryLogLine_WhenTheBatchIsSaved()
    {
        var messages = new List<string>();
        var logger = new Mock<IService_LoggingUtility>();
        logger
            .Setup(service => service.LogInfo(It.IsAny<string>(), It.IsAny<string?>()))
            .Callback<string, string?>((message, _) => messages.Add(message));
        logger
            .Setup(service => service.LogWarning(It.IsAny<string>(), It.IsAny<string?>()))
            .Callback<string, string?>((message, _) => messages.Add(message));
        logger
            .Setup(service => service.LogError(
                It.IsAny<string>(),
                It.IsAny<Exception?>(),
                It.IsAny<string?>()
            ))
            .Callback<string, Exception?, string?>((message, _, _) => messages.Add(message));

        var handoff = new Service_ReprintBatchHandoff();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            ThreeSkids(),
            reprintHandoff: handoff,
            logger: logger.Object
        );

        messages.Clear();
        await viewModel.SaveCommand.ExecuteAsync(null);

        var batchId = handoff.Current!.BatchId;
        messages.Should().NotBeEmpty();
        messages.Should().OnlyContain(message => message.Contains(batchId, StringComparison.Ordinal));
    }

    [Fact]
    public async Task SaveAsync_ShouldPublishTheOldPartAsSource_WhenTheBatchChangedThePart()
    {
        var handoff = new Service_ReprintBatchHandoff();
        var loads = ThreeSkids();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            reprintHandoff: handoff,
            inforVisual: TestSupport_BatchEditViewModelFactory.CreateInforVisual(
                exactPartMatch: true,
                fuzzyMatch: true,
                locationExists: true,
                lookupFails: false,
                pendingPartLookup: null
            ),
            qualityHoldWarning: TestSupport_BatchEditViewModelFactory.CreateQualityHold(false),
            receivingSettings: TestSupport_BatchEditViewModelFactory.CreateSettings()
        );

        foreach (var load in loads)
        {
            load.IsSelected = true;
        }

        viewModel.BatchEditDialogRequested += async (_, batchEdit) =>
        {
            var part = batchEdit.Fields.Single(field =>
                field.FieldKey == Enum_ReceivingBatchFieldKey.PartId
            );
            part.IsOverridden = true;
            part.NewValueText = "MMC000767";

            var result = await batchEdit.ApplyAsync();
            viewModel.CompleteBatchEdit(result.HasChanges);
        };

        await viewModel.BatchEditCommand.ExecuteAsync(null);
        await viewModel.SaveCommand.ExecuteAsync(null);

        var batch = handoff.Current;
        batch.Should().NotBeNull();
        batch!.SourcePartId.Should().Be("MMC000659");
        batch.TargetPartId.Should().Be("MMC000767");
    }

    [Fact]
    public async Task LoadReconciliationToleranceAsync_ShouldUseTheConfiguredDefault_WhenNoValueIsStored()
    {
        // The real settings service, not a stub: the int lookup goes through the string lookup, so
        // only the production path proves the tolerance resolves to 25 rather than to 0.
        var facade = new Mock<IService_SettingsCoreFacade>();
        facade
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<MTM_Receiving_Application.Module_Settings.Core.Models.Model_SettingsValue>(
                    "not configured"
                )
            );

        var settings = new MTM_Receiving_Application.Module_Receiving.Services.Service_ReceivingSettings(
            facade.Object
        );

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            ThreeSkids(),
            receivingSettings: settings
        );

        viewModel.Reconciliation.Tolerance.Should().Be(25m);
    }

    private static List<Model_ReceivingLoad> ThreeSkids() =>
    [
        new()
        {
            LoadNumber = 1,
            PartID = "MMC000659",
            WeightQuantity = 1000m,
            PackagesPerLoad = 1,
            InitialLocation = "V-F0-07",
        },
        new()
        {
            LoadNumber = 2,
            PartID = "MMC000659",
            WeightQuantity = 2000m,
            PackagesPerLoad = 1,
            InitialLocation = "V-F0-09",
        },
        new()
        {
            LoadNumber = 3,
            PartID = "MMC000659",
            WeightQuantity = 3000m,
            PackagesPerLoad = 1,
            InitialLocation = "V-F0-07",
        },
    ];
}
