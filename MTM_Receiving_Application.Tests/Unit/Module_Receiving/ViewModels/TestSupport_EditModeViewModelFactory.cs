using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Builds an Edit Mode view model over a fixed set of loads, with every collaborator stubbed so a
/// test exercises the view model's own behaviour and nothing else.
/// </summary>
internal static class TestSupport_EditModeViewModelFactory
{
    internal static async Task<ViewModel_Receiving_EditMode> CreateAsync(
        IEnumerable<Model_ReceivingLoad> loads,
        bool fullEditModeAccess = true,
        IService_ReprintBatchHandoff? reprintHandoff = null,
        IService_MySQL_Receiving? mysqlService = null,
        IService_ReceivingLabelData? labelDataService = null,
        IService_LoggingUtility? logger = null,
        IService_ReceivingSettings? receivingSettings = null,
        Mock<IService_ReceivingWorkflow>? workflow = null,
        IService_QualityHoldWarning? qualityHoldWarning = null
    )
    {
        var loadList = loads.ToList();

        workflow ??= new Mock<IService_ReceivingWorkflow>();
        workflow
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_ReceivingSession { Loads = loadList });

        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges.SetupGet(service => service.IsInitialized).Returns(true);
        userPrivileges.SetupGet(service => service.CurrentUserId).Returns(42);
        userPrivileges
            .Setup(service => service.HasAnyRole(It.IsAny<string[]>()))
            .Returns(fullEditModeAccess);

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(new Model_UserSession(new Model_User { EmployeeNumber = 42 }));

        var viewModel = new ViewModel_Receiving_EditMode(
            workflow.Object,
            mysqlService ?? new Mock<IService_MySQL_Receiving>().Object,
            labelDataService ?? new Mock<IService_ReceivingLabelData>().Object,
            new MTM_Receiving_Application.Module_Core.Services.Service_Pagination(),
            CreateErrorHandler(),
            logger ?? new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Help>().Object,
            receivingSettings ?? CreateReceivingSettings().Object,
            new Mock<IService_Notification>().Object,
            qualityHoldWarning ?? new Mock<IService_QualityHoldWarning>().Object,
            sessionManager.Object,
            userPrivileges.Object,
            new Mock<IService_ViewModelRegistry>().Object,
            reprintHandoff ?? new Mock<IService_ReprintBatchHandoff>().Object,
            new Mock<IService_SharedPrintPreviewLauncher>().Object,
            new Mock<IService_SharedPrintPdf>().Object
        );

        await viewModel.LoadFromCurrentMemoryCommand.ExecuteAsync(null);
        await viewModel.LoadReconciliationToleranceAsync();
        return viewModel;
    }

    /// <summary>
    /// Forty rows stand in for a filtered list spread over two pages of twenty.
    /// </summary>
    internal static List<Model_ReceivingLoad> FortyLoads(
        decimal weight = 45500m,
        string partId = "MMC000659")
    {
        return Enumerable
            .Range(1, 40)
            .Select(index => new Model_ReceivingLoad
            {
                LoadNumber = index,
                PartID = partId,
                WeightQuantity = weight,
                InitialLocation = "V-F0-07",
            })
            .ToList();
    }

    /// <summary>
    /// One edit row as storage returned it: given a history record number, a queue row number or a load
    /// identifier so its persisted identity resolves the way the edit tracker resolves it.
    /// </summary>
    internal static Model_ReceivingLoad CreatePersistedRow(
        int loadNumber = 1,
        int? historyRecordId = null,
        int? labelDataRecordId = null,
        Guid? loadId = null,
        string partId = "MMC000659",
        decimal weightQuantity = 1000m,
        string heatLotNumber = "LOT-1",
        string initialLocation = "V-F0-07",
        int packagesPerLoad = 1)
    {
        var row = new Model_ReceivingLoad
        {
            LoadNumber = loadNumber,
            PartID = partId,
            WeightQuantity = weightQuantity,
            HeatLotNumber = heatLotNumber,
            InitialLocation = initialLocation,
            PackagesPerLoad = packagesPerLoad,
            HistoryRecordID = historyRecordId,
            LabelDataRecordID = labelDataRecordId,
        };

        if (loadId.HasValue)
        {
            row.LoadID = loadId.Value;
        }

        return row;
    }

    /// <summary>
    /// History rows keyed by their record number. The load identifier is empty, as it is for imported
    /// records, so the key can only be the history identity.
    /// </summary>
    internal static List<Model_ReceivingLoad> CreateHistoryRows(
        int count,
        string partId = "MMC000659",
        decimal weightQuantity = 1000m)
    {
        return Enumerable
            .Range(1, count)
            .Select(index => CreatePersistedRow(
                loadNumber: index,
                historyRecordId: 1000 + index,
                loadId: Guid.Empty,
                partId: partId,
                weightQuantity: weightQuantity))
            .ToList();
    }

    /// <summary>
    /// Label queue rows keyed by their queue row number.
    /// </summary>
    internal static List<Model_ReceivingLoad> CreateQueueRows(
        int count,
        string partId = "MMC000659",
        decimal weightQuantity = 1000m)
    {
        return Enumerable
            .Range(1, count)
            .Select(index => CreatePersistedRow(
                loadNumber: index,
                labelDataRecordId: 2000 + index,
                loadId: Guid.NewGuid(),
                partId: partId,
                weightQuantity: weightQuantity))
            .ToList();
    }

    /// <summary>The loaded snapshot of one row, keyed by its persisted identity.</summary>
    internal static Model_ReceivingEditSnapshot CaptureSnapshot(Model_ReceivingLoad row)
    {
        return Model_ReceivingEditSnapshot.Capture(row);
    }

    /// <summary>The loaded snapshots of every row, keyed by persisted identity.</summary>
    internal static Dictionary<string, Model_ReceivingEditSnapshot> CaptureSnapshots(
        IEnumerable<Model_ReceivingLoad> rows)
    {
        var snapshots = new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            var snapshot = Model_ReceivingEditSnapshot.Capture(row);
            snapshots[snapshot.Key] = snapshot;
        }

        return snapshots;
    }

    /// <summary>
    /// A mock edit-batch service whose single transactional batch reports the pinned confirmed
    /// counts, or the count of rows it was handed when no count is pinned.
    /// </summary>
    internal static Mock<IService_MySQL_Receiving> CreateEditBatchService(
        int? updatedCount = null,
        int? deletedCount = null)
    {
        var service = new Mock<IService_MySQL_Receiving>();

        service
            .Setup(mysql =>
                mysql.ApplyEditBatchAsync(
                    It.IsAny<Enum_DataSourceType>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>(),
                    It.IsAny<IReadOnlyDictionary<string, IReadOnlyList<string>>>(),
                    It.IsAny<IReadOnlyList<Model_ReceivingLoad>>()
                )
            )
            .ReturnsAsync(
                (
                    Enum_DataSourceType dataSource,
                    IReadOnlyList<Model_ReceivingLoad> changedRows,
                    IReadOnlyDictionary<string, IReadOnlyList<string>> changedFields,
                    IReadOnlyList<Model_ReceivingLoad> deletedRows
                ) =>
                    Model_Dao_Result_Factory.Success(
                        new Model_ReceivingEditBatchResult
                        {
                            ConfirmedUpdateCount = updatedCount ?? changedRows.Count,
                            ConfirmedDeleteCount = deletedCount ?? deletedRows.Count,
                        }
                    )
            );

        return service;
    }

    /// <summary>
    /// Stages the given rows for deletion through the view model's own Remove Row command, so the staged
    /// deletions live wherever the view model keeps them and no private state is poked from a test.
    /// </summary>
    internal static async Task StageDeletionAsync(
        ViewModel_Receiving_EditMode viewModel,
        params Model_ReceivingLoad[] rows)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(rows);

        foreach (var row in rows)
        {
            row.IsSelected = true;
        }

        await viewModel.RemoveRowCommand.ExecuteAsync(null);
    }

    private static IService_ErrorHandler CreateErrorHandler()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        errorHandler
            .Setup(service =>
                service.HandleErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<System.Exception?>(),
                    It.IsAny<bool>()
                )
            )
            .Returns(Task.CompletedTask);
        errorHandler
            .Setup(service =>
                service.ShowErrorDialogAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>()
                )
            )
            .Returns(Task.CompletedTask);
        errorHandler
            .Setup(service =>
                service.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<System.Exception?>()
                )
            )
            .Returns(Task.CompletedTask);
        errorHandler
            .Setup(service => service.HandleException(
                It.IsAny<System.Exception>(),
                It.IsAny<Enum_ErrorSeverity>(),
                It.IsAny<string>(),
                It.IsAny<string>()
            ));

        return errorHandler.Object;
    }

    private static Mock<IService_ReceivingSettings> CreateReceivingSettings()
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
                        ? value
                        : string.Empty
            );
        settings
            .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    ReceivingSettingsDefaults.IntDefaults.TryGetValue(key, out var value)
                        ? value
                        : 0
            );
        settings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(false);
        settings
            .Setup(service =>
                service.SaveStringAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Returns(Task.CompletedTask);

        return settings;
    }
}
