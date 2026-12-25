using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The quality-hold checks run for exactly the rows the save is writing: every in-memory row for a
/// session save, the changed rows for a stored-record save (FR-007).
/// </summary>
public sealed class ViewModel_Receiving_EditModeSaveScopeEditTests
{
    [Fact]
    public async Task SaveAsync_ShouldCheckEveryInMemoryRow_WhenTheSaveIsFromCurrentMemory()
    {
        var loads = CreateInMemoryRows();
        var qualityHold = CreateQualityHoldService();
        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            qualityHoldWarning: qualityHold.Object
        );

        await viewModel.SaveCommand.ExecuteAsync(null);

        foreach (var load in loads)
        {
            qualityHold.Verify(service => service.GetRestrictionType(load.PartID), Times.Once);
        }

        qualityHold.Verify(
            service =>
                service.ConfirmBeforeSaveAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == loads.Count && rows.All(loads.Contains)
                    )
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveAsync_ShouldCheckOnlyTheChangedRows_WhenTheSaveIsFromHistory()
    {
        var loads = CreateHistoryRows();
        var qualityHold = CreateQualityHoldService();
        var mysql = TestSupport_EditModeViewModelFactory.CreateEditBatchService();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object,
            qualityHoldWarning: qualityHold.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.History;

        loads[1].InitialLocation = "V-F0-99";

        await viewModel.SaveCommand.ExecuteAsync(null);

        qualityHold.Verify(service => service.GetRestrictionType(loads[1].PartID), Times.Once);
        qualityHold.Verify(
            service => service.GetRestrictionType(loads[0].PartID),
            Times.Never
        );
        qualityHold.Verify(
            service => service.GetRestrictionType(loads[2].PartID),
            Times.Never
        );
        qualityHold.Verify(
            service =>
                service.ConfirmBeforeSaveAsync(
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == 1 && ReferenceEquals(rows[0], loads[1])
                    )
                ),
            Times.Once
        );
        viewModel.LastConfirmedEditBatch.Should().NotBeNull();
    }

    private static List<Model_ReceivingLoad> CreateInMemoryRows() =>
        [
            CreateInMemoryRow(1, "TEST-PART-A"),
            CreateInMemoryRow(2, "TEST-PART-B"),
            CreateInMemoryRow(3, "TEST-PART-C"),
        ];

    private static Model_ReceivingLoad CreateInMemoryRow(int loadNumber, string partId) =>
        new()
        {
            LoadNumber = loadNumber,
            PartID = partId,
            WeightQuantity = 1000m,
            InitialLocation = "V-F0-07",
            PackagesPerLoad = 1,
        };

    private static List<Model_ReceivingLoad> CreateHistoryRows() =>
        [
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 1,
                historyRecordId: 8001,
                loadId: Guid.Empty,
                partId: "TEST-PART-A"
            ),
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 2,
                historyRecordId: 8002,
                loadId: Guid.Empty,
                partId: "TEST-PART-B"
            ),
            TestSupport_EditModeViewModelFactory.CreatePersistedRow(
                loadNumber: 3,
                historyRecordId: 8003,
                loadId: Guid.Empty,
                partId: "TEST-PART-C"
            ),
        ];

    private static Mock<IService_QualityHoldWarning> CreateQualityHoldService()
    {
        var qualityHold = new Mock<IService_QualityHoldWarning>();
        qualityHold
            .Setup(service => service.GetRestrictionType(It.IsAny<string>()))
            .Returns("QH");
        qualityHold
            .Setup(service =>
                service.ConfirmBeforeSaveAsync(It.IsAny<IReadOnlyList<Model_ReceivingLoad>>())
            )
            .ReturnsAsync(true);
        return qualityHold;
    }
}
