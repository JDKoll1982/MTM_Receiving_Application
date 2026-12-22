using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.ViewModels;

public sealed class ViewModel_Dunnage_LabelPrintTests
{
    private const int s_operatorEmployeeNumber = 4321;

    [Fact]
    public async Task OpenDunnageLabelCommand_ShouldPreviewTheFullTag_WhenTheOperatorHasSavedLoads()
    {
        IReadOnlyList<Model_DunnageLabelContent>? printed = null;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewDunnageLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_DunnageLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    printed = tags;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(labelPrinting: labelPrinting);

        await viewModel.OpenDunnageLabelCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].LabelSequence.Should().Be(1);
    }

    [Fact]
    public async Task OpenDunnageLabelCommand_ShouldPrintOnlyTheJustSavedLoads_WhenTheQueueAlsoHasOlderLoads()
    {
        IReadOnlyList<Model_DunnageLabelContent>? printed = null;
        var saved = Load("TEST-JUST-SAVED");
        var older = Load("TEST-OLDER");
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewDunnageLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_DunnageLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    printed = tags;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(
            labelPrinting: labelPrinting,
            savedLoads: (Model_DunnageLoad[])[saved],
            activeLabelData: (Model_DunnageLoad[])[older, saved]
        );

        await viewModel.OpenDunnageLabelCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].PoNumber.Should().Be("TEST-JUST-SAVED");
    }

    [Fact]
    public async Task OpenDunnageLabelCommand_ShouldNotPreviewAnyLabels_WhenTheCompletedSaveHasNoSavedLoads()
    {
        var previewCalled = false;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewDunnageLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Callback(
                (
                    IReadOnlyList<Model_DunnageLabelContent> _,
                    IntPtr _,
                    CancellationToken _
                ) => previewCalled = true
            )
            .ReturnsAsync(SentJob(0));

        var viewModel = CreateViewModel(
            labelPrinting: labelPrinting,
            savedLoads: (Model_DunnageLoad[])[]
        );

        await viewModel.OpenDunnageLabelCommand.ExecuteAsync(null);

        previewCalled.Should().BeFalse();
        viewModel.StatusMessage.Should().Contain("completed save");
    }

    [Fact]
    public async Task OpenDunnageLabelCommand_ShouldNotResolveTheLabelViewExecutable_WhenItPrintsNatively()
    {
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        var viewModel = CreateViewModel(labelViewLauncher: labelViewLauncher);

        await viewModel.OpenDunnageLabelCommand.ExecuteAsync(null);

        // The action prints from the application, so the LABELVIEW path is not even resolved.
        labelViewLauncher.Verify(
            service => service.ResolveExecutablePathAsync(),
            Times.Never,
            "the native tag needs no external label program"
        );
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task OpenMiniDunnageLabelCommand_ShouldPreviewTheMiniatureTag_WhenTheOperatorHasSavedLoads()
    {
        var miniatureCalled = false;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewDunnageMiniLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_DunnageLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    miniatureCalled = true;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(labelPrinting: labelPrinting);

        await viewModel.OpenMiniDunnageLabelCommand.ExecuteAsync(null);

        miniatureCalled.Should().BeTrue();
    }

    [Fact]
    public async Task OpenMiniDunnageLabelCommand_ShouldPrintOnlyTheJustSavedLoads_WhenTheQueueAlsoHasOlderLoads()
    {
        IReadOnlyList<Model_DunnageLabelContent>? printed = null;
        var saved = Load("TEST-JUST-SAVED");
        var older = Load("TEST-OLDER");
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewDunnageMiniLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_DunnageLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_DunnageLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    printed = tags;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(
            labelPrinting: labelPrinting,
            savedLoads: (Model_DunnageLoad[])[saved],
            activeLabelData: (Model_DunnageLoad[])[older, saved]
        );

        await viewModel.OpenMiniDunnageLabelCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].PoNumber.Should().Be("TEST-JUST-SAVED");
    }

    [Fact]
    public async Task OpenMiniDunnageLabelCommand_ShouldNotResolveTheLabelViewExecutable_WhenItPrintsNatively()
    {
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        var viewModel = CreateViewModel(labelViewLauncher: labelViewLauncher);

        await viewModel.OpenMiniDunnageLabelCommand.ExecuteAsync(null);

        labelViewLauncher.Verify(service => service.ResolveExecutablePathAsync(), Times.Never);
        labelViewLauncher.Verify(
            service => service.LaunchOrFocusLabelAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    [Fact]
    public async Task OpenDunnageLabelFileCommand_ShouldResolveTheLabelViewExecutable_WhenTheFallbackIsAsked()
    {
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\TEST\labelview.exe");

        var viewModel = CreateViewModel(labelViewLauncher: labelViewLauncher);

        await viewModel.OpenDunnageLabelFileCommand.ExecuteAsync(null);

        // The fallback stays offered while the native layout waits on the owner's sign-off.
        labelViewLauncher.Verify(service => service.ResolveExecutablePathAsync(), Times.Once);
    }

    [Fact]
    public async Task OpenDunnageLabelCommand_ShouldReportTheMissingPrinter_WhenNoLabelPrinterIsAvailable()
    {
        var viewModel = CreateViewModel(withLabelPrinting: false);

        await viewModel.OpenDunnageLabelCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Contain("LabelView");
    }

    private static ViewModel_Dunnage_WorkFlowViewModel CreateViewModel(
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        Mock<IService_LabelPrinting>? labelPrinting = null,
        bool withLabelPrinting = true,
        IReadOnlyList<Model_DunnageLoad>? savedLoads = null,
        IReadOnlyList<Model_DunnageLoad>? activeLabelData = null
    )
    {
        var saved = savedLoads ?? (Model_DunnageLoad[])[Load("TEST-SAVED")];
        var active = activeLabelData ?? saved;

        var workflow = new Mock<IService_DunnageWorkflow>();
        workflow.SetupGet(service => service.CurrentSession).Returns(new Model_DunnageSession());
        workflow.SetupGet(service => service.LastSavedLoads).Returns(saved);
        workflow.Setup(service => service.HasActiveLabelDataAsync()).ReturnsAsync(false);
        workflow.Setup(service => service.HasUnsavedData()).Returns(false);

        var dunnageService = new Mock<IService_MySQL_Dunnage>();
        dunnageService
            .Setup(service => service.GetActiveLabelDataAsync())
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_DunnageLoad>>(active.ToList())
            );

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_UserSession(
                    new Model_User { EmployeeNumber = s_operatorEmployeeNumber }
                )
            );

        return new ViewModel_Dunnage_WorkFlowViewModel(
            workflow.Object,
            new Mock<IService_DunnageSettings>().Object,
            (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Window>().Object,
            new Mock<IService_Notification>().Object,
            new Mock<IService_Dispatcher>().Object,
            new Mock<IService_UserPreferences>().Object,
            new Mock<IService_Help>().Object,
            sessionManager.Object,
            dunnageService.Object,
            labelPathResolver: new Mock<IService_SettingsLabelPathResolver>().Object,
            labelPrinting: withLabelPrinting ? labelPrinting?.Object : null
        );
    }

    private static Model_DunnageLoad Load(string poNumber) =>
        new()
        {
            LoadUuid = Guid.NewGuid(),
            PartId = "TEST-PART",
            TypeName = "Test Type",
            Quantity = 5,
            QuantityType = "Skid",
            PoNumber = poNumber,
            Location = "TEST-LOCATION",
            ReceivedDate = DateTime.Today,
            EmployeeNumber = s_operatorEmployeeNumber,
        };

    private static Model_PrintJobResult SentJob(int tagCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Dunnage Printer",
            PageCount = tagCount,
        };
}
