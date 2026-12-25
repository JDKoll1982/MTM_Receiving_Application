using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// FR-009: after a failed save the retry addresses only the rows that still have pending work and
/// the reported counts are exactly the records the edit batch confirmed, never rounded up.
/// </summary>
public sealed class ViewModel_Receiving_EditModeMixedSaveTests
{
    [Fact]
    public async Task SaveAsync_ShouldReportTheConfirmedCounts_WhenTheRetrySucceedsAfterAFailure()
    {
        var loads = TestSupport_EditModeViewModelFactory.CreateHistoryRows(3);
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .SetupSequence(service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReceivingEditBatchResult>(
                    "The edit save did not complete. Select Retry."
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ReceivingEditBatchResult
                    {
                        ConfirmedUpdateCount = 1,
                        ConfirmedDeleteCount = 1,
                    }
                )
            );

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.History;

        loads[0].InitialLocation = "V-F0-99";
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(viewModel, loads[2]);

        await viewModel.SaveCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Be("The save did not complete. Nothing was changed.");
        viewModel.HasUnsavedChanges.Should().BeTrue();
        viewModel.LastConfirmedEditBatch.Should().BeNull();

        await viewModel.SaveCommand.ExecuteAsync(null);

        viewModel.LastConfirmedEditBatch.Should().NotBeNull();
        viewModel.LastConfirmedEditBatch!.ConfirmedUpdateCount.Should().Be(1);
        viewModel.LastConfirmedEditBatch.ConfirmedDeleteCount.Should().Be(1);
        viewModel.StatusMessage.Should().Be("History updated (1 updated, 1 deleted)");
        viewModel.HasUnsavedChanges.Should().BeFalse();

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    Enum_DataSourceType.History,
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == 1 && ReferenceEquals(rows[0], loads[0])
                    ),
                    It.Is<IReadOnlyDictionary<string, IReadOnlyList<string>>>(fields =>
                        fields.Count == 1
                        && fields.Values.Single().SequenceEqual(new[] { "InitialLocation" })
                    ),
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(deleted =>
                        deleted.Count == 1 && ReferenceEquals(deleted[0], loads[2])
                    )
                ),
            Times.Exactly(2)
        );
    }

    [Fact]
    public async Task SaveAsync_ShouldNotCountARowThatEndedUpWithNoChangedFields_WhenTheRetrySucceeds()
    {
        var loads = TestSupport_EditModeViewModelFactory.CreateHistoryRows(3);
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .SetupSequence(service =>
                service.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_ReceivingEditBatchResult>(
                    "The edit save did not complete. Select Retry."
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_ReceivingEditBatchResult
                    {
                        ConfirmedUpdateCount = 1,
                        ConfirmedDeleteCount = 1,
                    }
                )
            );

        var viewModel = await TestSupport_EditModeViewModelFactory.CreateAsync(
            loads,
            mysqlService: mysql.Object
        );
        viewModel.CurrentDataSource = Enum_DataSourceType.History;

        loads[0].InitialLocation = "V-F0-99";
        loads[1].InitialLocation = "V-F0-98";
        await TestSupport_EditModeViewModelFactory.StageDeletionAsync(viewModel, loads[2]);

        await viewModel.SaveCommand.ExecuteAsync(null);

        loads[1].InitialLocation = "V-F0-07";

        await viewModel.SaveCommand.ExecuteAsync(null);

        mysql.Verify(
            service =>
                service.ApplyEditBatchAsync(
                    Enum_DataSourceType.History,
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(rows =>
                        rows.Count == 1 && ReferenceEquals(rows[0], loads[0])
                    ),
                    It.Is<IReadOnlyDictionary<string, IReadOnlyList<string>>>(fields =>
                        fields.Count == 1
                        && fields.Values.Single().SequenceEqual(new[] { "InitialLocation" })
                    ),
                    It.Is<IReadOnlyList<Model_ReceivingLoad>>(deleted =>
                        deleted.Count == 1 && ReferenceEquals(deleted[0], loads[2])
                    )
                ),
            Times.Once
        );
        viewModel.LastConfirmedEditBatch.Should().NotBeNull();
        viewModel.LastConfirmedEditBatch!.ConfirmedUpdateCount.Should().Be(1);
        viewModel.LastConfirmedEditBatch.ConfirmedDeleteCount.Should().Be(1);
        viewModel.StatusMessage.Should().Be("History updated (1 updated, 1 deleted)");
    }
}
