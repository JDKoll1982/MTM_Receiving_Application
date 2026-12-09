using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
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
        IService_InforVisual? inforVisual = null,
        IService_QualityHoldWarning? qualityHoldWarning = null,
        IService_ReceivingSettings? receivingSettings = null,
        Mock<IService_ReceivingWorkflow>? workflow = null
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
            new Mock<IService_ReceivingValidation>().Object,
            sessionManager.Object,
            userPrivileges.Object,
            new Mock<IService_ViewModelRegistry>().Object,
            reprintHandoff ?? new Mock<IService_ReprintBatchHandoff>().Object,
            inforVisual ?? new Mock<IService_InforVisual>().Object,
            qualityHoldWarning ?? new Mock<IService_QualityHoldWarning>().Object,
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
