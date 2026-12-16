using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

public sealed class ViewModel_Receiving_EstimateSurfacesTests
{
    [Fact]
    public async Task ReceiverSelection_ShouldShowAverageAndExpectedCount_WhenHistoryExistsForPart()
    {
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentStep).Returns(Enum_ReceivingWorkflowStep.ReceiverSelection);
        var inforVisual = new Mock<IService_InforVisual>();
        inforVisual
            .Setup(service => service.GetRecentReceiversAsync(It.IsAny<int>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_InforVisualReceiverRow>
                    {
                        new()
                        {
                            ReceiverNumber = "TEST-RCV-001",
                            PartNumber = "TEST-A",
                            QtyRemaining = 250m,
                            UnitOfMeasure = "LB",
                        },
                    }
                )
            );
        var estimateService = CreateEstimateService(
            new Model_ReceivingPackageAverage
            {
                PartID = "TEST-A",
                LoadCount = 4,
                TotalWeightQuantity = 400m,
                PackageTypeName = "Coils",
            }
        );
        var viewModel = new ViewModel_Receiving_ReceiverSelection(
            workflow.Object,
            inforVisual.Object,
            new Service_Pagination(),
            CreateReceivingSettings(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            packageEstimateService: estimateService
        );

        for (var attempt = 0; attempt < 50 && viewModel.Rows.Count == 0; attempt++)
        {
            await Task.Delay(10);
        }

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.AveragePerPackageDisplay.Should().Be("100 LB");
        row.EstimatedRemainingDisplay.Should().Be("~3 Coils");
        row.AverageQuantityPerPackage.Should().Be(100m);
        row.EstimatedPackagesRemaining.Should().Be(3);
    }

    [Fact]
    public async Task Completion_ShouldIncludeReceiptLoadsInAverage_WhenSaveSucceeds()
    {
        var session = new Model_ReceivingSession
        {
            Loads = new List<Model_ReceivingLoad>
            {
                new()
                {
                    PartID = "TEST-A",
                    RemainingQuantity = 500,
                    WeightQuantity = 100m,
                    PackageTypeName = "Coils",
                    UnitOfMeasure = "LB",
                },
            },
        };
        var step = Enum_ReceivingWorkflowStep.POEntry;
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentStep).Returns(() => step);
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        workflow.Setup(service => service.StartWorkflowAsync()).ReturnsAsync(true);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        workflow
            .Setup(service => service.SaveSessionAsync(
                It.IsAny<IProgress<string>?>(),
                It.IsAny<IProgress<int>?>()
            ))
            .ReturnsAsync(() =>
            {
                session.Loads.Clear();
                return new Model_SaveResult
                {
                    Success = true,
                    DatabaseSuccess = true,
                    LabelQueueSuccess = true,
                };
            });
        workflow
            .Setup(service => service.AdvanceToNextStepAsync())
            .ReturnsAsync(new Model_ReceivingWorkflowStepResult());
        var dispatcher = new Mock<IService_Dispatcher>();
        dispatcher
            .Setup(service => service.TryEnqueue(It.IsAny<Action>()))
            .Returns<Action>(callback =>
            {
                callback();
                return true;
            });
        var registry = new Mock<IService_ViewModelRegistry>();
        registry
            .Setup(service => service.GetViewModels<ViewModel_Receiving_EditMode>())
            .Returns(Array.Empty<ViewModel_Receiving_EditMode>());
        var estimateService = CreateEstimateService(
            new Model_ReceivingPackageAverage
            {
                PartID = "TEST-A",
                LoadCount = 4,
                TotalWeightQuantity = 400m,
                PackageTypeName = "Coils",
            }
        );
        var viewModel = new ViewModel_Receiving_Workflow(
            workflow.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            dispatcher.Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Help>().Object,
            new Mock<IService_LabelViewLauncher>().Object,
            CreateReceivingSettings(),
            new Mock<IService_ReceivingLabelPathResolver>().Object,
            registry.Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_Notification>().Object,
            packageEstimateService: estimateService
        );
        await Task.Delay(25);

        step = Enum_ReceivingWorkflowStep.Saving;
        workflow.Raise(service => service.StepChanged += null, workflow.Object, EventArgs.Empty);
        for (var attempt = 0; attempt < 50 && !viewModel.HasCompletionEstimates; attempt++)
        {
            await Task.Delay(10);
        }

        viewModel.HasCompletionEstimates.Should().BeTrue();
        viewModel.CompletionEstimateText.Should().Contain("TEST-A");
        viewModel.CompletionEstimateText.Should().Contain("100 LB");
        viewModel.CompletionEstimateText.Should().Contain("~4 Coils");
    }

    private static IService_ReceivingPackageEstimate CreateEstimateService(
        Model_ReceivingPackageAverage average
    )
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .Setup(service => service.GetPartPackageAveragesAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_ReceivingPackageAverage> { average }
                )
            );

        return new Service_ReceivingPackageEstimate(
            mysql.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }

    private static IService_ReceivingSettings CreateReceivingSettings()
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        settings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(false);
        settings
            .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(50);

        return settings.Object;
    }
}
