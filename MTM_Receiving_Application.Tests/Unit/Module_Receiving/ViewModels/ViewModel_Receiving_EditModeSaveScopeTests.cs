using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// A save must write only the rows the operator touched. Opening Edit Mode and pressing Save
/// without editing anything has to leave the database alone instead of rewriting every on-screen row.
/// </summary>
public sealed class ViewModel_Receiving_EditModeSaveScopeTests
{
    [Fact]
    public async Task SaveAsync_ShouldUpdateOnlyTheEditedRow_WhenOneRowChanged()
    {
        var loads = ThreeStoredRows();
        var mysql = TestSupport_EditModeViewModelFactory.CreateEditBatchService();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.CurrentLabels;

        loads[1].InitialLocation = "V-F0-99";

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    Enum_DataSourceType.CurrentLabels,
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == 1 && ReferenceEquals(rows[0], loads[1])
                    ),
                    It.Is<IReadOnlyDictionary<string, IReadOnlyList<string>>>(fields =>
                        fields.Count == 1
                        && fields.Values.Single().SequenceEqual(new[] { "InitialLocation" })
                    ),
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(deleted => deleted.Count == 0)
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveAsync_ShouldUpdateOnlyTheEditedRow_WhenItsPoNumberCellChanged()
    {
        var loads = ThreeStoredRows();
        var mysql = TestSupport_EditModeViewModelFactory.CreateEditBatchService();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.CurrentLabels;

        loads[1].PoNumber = "PO-900001";

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    Enum_DataSourceType.CurrentLabels,
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == 1 && ReferenceEquals(rows[0], loads[1])
                    ),
                    It.Is<IReadOnlyDictionary<string, IReadOnlyList<string>>>(fields =>
                        fields.Count == 1
                        && fields.Values.Single().SequenceEqual(new[] { "PoNumber" })
                    ),
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(deleted => deleted.Count == 0)
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task SaveAsync_ShouldWriteNothing_WhenNoRowChanged()
    {
        var loads = ThreeStoredRows();
        var mysql = new Mock<IService_MySQL_Receiving>();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.CurrentLabels;

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                ),
            Times.Never
        );
        viewModel.StatusMessage.Should().Be("No changes to save.");
    }

    [Fact]
    public async Task SaveAsync_ShouldUpdateTheRow_WhenItsPersistedFieldReturnsToTheLoadedValue()
    {
        var loads = ThreeStoredRows();
        var mysql = new Mock<IService_MySQL_Receiving>();

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.CurrentLabels;

        loads[0].WeightQuantity = 2500m;
        loads[0].WeightQuantity = 2000m;

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                ),
            Times.Never
        );
    }

    private static List<Model_ReceivingLoad> ThreeStoredRows()
    {
        return Enumerable
            .Range(1, 3)
            .Select(index => new Model_ReceivingLoad
            {
                LoadNumber = index,
                PartID = "MMC000659",
                WeightQuantity = 2000m,
                HeatLotNumber = "LOT-1",
                InitialLocation = "V-F0-07",
                PackagesPerLoad = 1,
            })
            .ToList();
    }
}
