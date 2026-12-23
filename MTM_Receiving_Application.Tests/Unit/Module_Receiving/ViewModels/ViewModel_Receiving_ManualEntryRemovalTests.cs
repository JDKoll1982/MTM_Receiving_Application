using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// Covers FR-038: manual row removal asks whenever any editable field changed, never prompts for a
/// pristine row, keeps a changed row when no dialog host exists, and removes the row the operator
/// confirmed even when the selection moved while the prompt was open.
/// </summary>
public sealed class ViewModel_Receiving_ManualEntryRemovalTests
{
    [Fact]
    public async Task RemoveRowAsync_ShouldAskForConfirmation_WhenOnlyAPoNumberWasEntered()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var viewModel = CreateViewModel(workflow);
        row.PoNumber = "TEST-PO-1";
        viewModel.SelectedLoad = row;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.Loads.Should().Contain(row);
        workflow.Object.CurrentSession.Loads.Should().Contain(row);
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldAskForConfirmation_WhenOnlyAQuantityWasEntered()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var viewModel = CreateViewModel(workflow);
        row.WeightQuantity = 24m;
        viewModel.SelectedLoad = row;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.Loads.Should().Contain(row);
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldAskForConfirmation_WhenOnlyALocationWasEntered()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var viewModel = CreateViewModel(workflow);
        row.InitialLocation = "TEST-LOC-1";
        viewModel.SelectedLoad = row;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.Loads.Should().Contain(row);
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldAskForConfirmation_ForEachChangedEditableField()
    {
        var edits = new (string Field, Action<Model_ReceivingLoad> Apply)[]
        {
            ("IsNonPOItem", load => load.IsNonPOItem = true),
            ("PoNumber", load => load.PoNumber = "TEST-PO-2"),
            ("PoLineNumber", load => load.PoLineNumber = "2"),
            ("SelectedPartSourcePONumber", load => load.SelectedPartSourcePONumber = "TEST-PO-3"),
            ("PartID", load => load.PartID = "TEST-PART-1"),
            ("PartType", load => load.PartType = "Sheet"),
            ("WeightQuantity", load => load.WeightQuantity = 12m),
            ("HeatLotNumber", load => load.HeatLotNumber = "TEST-LOT-1"),
            ("InitialLocation", load => load.InitialLocation = "TEST-LOC-2"),
            ("PackageTypeName", load => load.PackageTypeName = nameof(Enum_PackageType.Coil)),
            ("PackagesPerLoad", load => load.PackagesPerLoad = 3),
            ("WeightPerPackage", load => load.WeightPerPackage = 1.5m),
        };

        foreach (var (field, apply) in edits)
        {
            var row = CreateBlankRow(loadNumber: 1);
            var workflow = CreateWorkflowMock([row]);
            var viewModel = CreateViewModel(workflow);
            apply(row);
            viewModel.SelectedLoad = row;

            var prompted = 0;
            viewModel.ConfirmRemoveRow = () =>
            {
                prompted++;
                return Task.FromResult(false);
            };

            await viewModel.RemoveRowCommand.ExecuteAsync(null);

            prompted.Should().Be(1, $"changing {field} must ask before removing the row");
            viewModel
                .Loads.Should()
                .Contain(row, $"declining the prompt after changing {field} must keep the row");
        }
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldRemoveTheRowWithoutConfirmation_WhenTheRowIsStillPristine()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var viewModel = CreateViewModel(workflow);
        viewModel.SelectedLoad = row;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(0);
        viewModel.Loads.Should().BeEmpty();
        workflow.Object.CurrentSession.Loads.Should().BeEmpty();
        viewModel.SelectedLoad.Should().BeNull();
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldKeepTheChangedRow_WhenNoDialogHostIsAvailable()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var windowService = new Mock<IService_Window>();
        windowService.Setup(service => service.GetXamlRoot()).Returns(default(Microsoft.UI.Xaml.XamlRoot));
        var errorHandler = CreateErrorHandlerMock();
        var viewModel = CreateViewModel(workflow, windowService, errorHandler);
        row.PartID = "TEST-PART-2";
        viewModel.SelectedLoad = row;

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        viewModel.ConfirmRemoveRow.Should().BeNull();
        viewModel.Loads.Should().Contain(row);
        workflow.Object.CurrentSession.Loads.Should().Contain(row);
        errorHandler.Verify(
            service =>
                service.HandleErrorAsync(
                    It.IsAny<string>(),
                    Enum_ErrorSeverity.Warning,
                    It.IsAny<Exception?>(),
                    It.IsAny<bool>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldRemoveTheRowTheOperatorChose_WhenTheSelectionChangesWhileThePromptIsOpen()
    {
        var chosen = CreateBlankRow(loadNumber: 1);
        var other = CreateBlankRow(loadNumber: 2);
        var workflow = CreateWorkflowMock([chosen, other]);
        var viewModel = CreateViewModel(workflow);
        chosen.PoNumber = "TEST-PO-4";
        viewModel.SelectedLoad = chosen;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            viewModel.SelectedLoad = other;
            return Task.FromResult(true);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.Loads.Should().NotContain(chosen);
        viewModel.Loads.Should().Contain(other);
        workflow.Object.CurrentSession.Loads.Should().NotContain(chosen);
        workflow.Object.CurrentSession.Loads.Should().Contain(other);
        other.LoadNumber.Should().Be(1);
    }

    [Fact]
    public async Task RemoveRowAsync_ShouldKeepTheChangedRow_WhenTheConfirmationIsDeclined()
    {
        var row = CreateBlankRow(loadNumber: 1);
        var workflow = CreateWorkflowMock([row]);
        var viewModel = CreateViewModel(workflow);
        row.HeatLotNumber = "TEST-LOT-2";
        viewModel.SelectedLoad = row;

        var prompted = 0;
        viewModel.ConfirmRemoveRow = () =>
        {
            prompted++;
            return Task.FromResult(false);
        };

        await viewModel.RemoveRowCommand.ExecuteAsync(null);

        prompted.Should().Be(1);
        viewModel.Loads.Should().Contain(row);
        workflow.Object.CurrentSession.Loads.Should().Contain(row);
        row.LoadNumber.Should().Be(1);
    }

    private static Model_ReceivingLoad CreateBlankRow(int loadNumber)
    {
        return new Model_ReceivingLoad { LoadNumber = loadNumber };
    }

    private static Mock<IService_ReceivingWorkflow> CreateWorkflowMock(
        List<Model_ReceivingLoad> loads
    )
    {
        var session = new Model_ReceivingSession { Loads = loads };
        var workflow = new Mock<IService_ReceivingWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(session);
        return workflow;
    }

    private static ViewModel_Receiving_ManualEntry CreateViewModel(
        Mock<IService_ReceivingWorkflow> workflow,
        Mock<IService_Window>? windowService = null,
        Mock<IService_ErrorHandler>? errorHandler = null
    )
    {
        var validation = new Mock<IService_ReceivingValidation>();
        validation.SetupGet(service => service.PresetLocations).Returns(Array.Empty<string>());

        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(string.Empty);
        settings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(false);
        settings
            .Setup(service => service.GetIntAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(0);

        return new ViewModel_Receiving_ManualEntry(
            workflow.Object,
            validation.Object,
            new Mock<IService_InforVisual>().Object,
            new Mock<IService_QualityHoldWarning>().Object,
            (errorHandler ?? CreateErrorHandlerMock()).Object,
            new Mock<IService_LoggingUtility>().Object,
            (windowService ?? new Mock<IService_Window>()).Object,
            new Mock<IService_Help>().Object,
            settings.Object,
            new Mock<IService_ViewModelRegistry>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    private static Mock<IService_ErrorHandler> CreateErrorHandlerMock()
    {
        var errorHandler = new Mock<IService_ErrorHandler>();
        errorHandler
            .Setup(service =>
                service.HandleErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>(),
                    It.IsAny<bool>()
                )
            )
            .Returns(Task.CompletedTask);
        errorHandler
            .Setup(service =>
                service.LogErrorAsync(
                    It.IsAny<string>(),
                    It.IsAny<Enum_ErrorSeverity>(),
                    It.IsAny<Exception?>()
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
        return errorHandler;
    }
}
