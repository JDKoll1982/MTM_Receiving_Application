using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MediatR;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Models;
using MTM_Receiving_Application.Module_Volvo.Requests.Queries;
using MTM_Receiving_Application.Module_Volvo.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Volvo.ViewModels;

public sealed class ViewModel_Volvo_LabelPrintTests
{
    private const int s_operatorEmployeeNumber = 4321;

    [Fact]
    public async Task OpenVolvoLabelCommand_ShouldPreviewTheOperatorsQueuedTags_WhenSomeAreQueued()
    {
        IReadOnlyList<Model_VolvoLabelContent>? printed = null;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewVolvoLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_VolvoLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_VolvoLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    printed = tags;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(labelPrinting: labelPrinting);

        await viewModel.OpenVolvoLabelCommand.ExecuteAsync(null);

        printed.Should().NotBeNull();
        printed!.Should().ContainSingle();
        printed[0].SkidNumber.Should().Be(1);
    }

    [Fact]
    public async Task OpenVolvoLabelCommand_ShouldNotResolveTheLabelViewExecutable_WhenItPrintsNatively()
    {
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        var viewModel = CreateViewModel(labelViewLauncher: labelViewLauncher);

        await viewModel.OpenVolvoLabelCommand.ExecuteAsync(null);

        labelViewLauncher.Verify(
            service => service.ResolveExecutablePathAsync(),
            Times.Never,
            "the native tag needs no external label program"
        );
    }

    [Fact]
    public async Task OpenVolvoLabelFileCommand_ShouldResolveTheLabelViewExecutable_WhenTheFallbackIsAsked()
    {
        var labelViewLauncher = new Mock<IService_LabelViewLauncher>();
        labelViewLauncher
            .Setup(service => service.ResolveExecutablePathAsync())
            .ReturnsAsync(@"C:\TEST\labelview.exe");

        var viewModel = CreateViewModel(labelViewLauncher: labelViewLauncher);

        await viewModel.OpenVolvoLabelFileCommand.ExecuteAsync(null);

        // The label file stays reachable while the native layout waits on the owner's sign-off.
        labelViewLauncher.Verify(service => service.ResolveExecutablePathAsync(), Times.Once);
    }

    [Fact]
    public async Task OpenVolvoLabelCommand_ShouldPrintNothing_WhenAColleagueQueuedTheOnlyTags()
    {
        var printCalled = false;
        var labelPrinting = new Mock<IService_LabelPrinting>();
        labelPrinting
            .Setup(service =>
                service.PreviewVolvoLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_VolvoLabelContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .Returns(
                (IReadOnlyList<Model_VolvoLabelContent> tags, IntPtr _, CancellationToken _) =>
                {
                    printCalled = true;
                    return Task.FromResult(SentJob(tags.Count));
                }
            );

        var viewModel = CreateViewModel(
            labelPrinting: labelPrinting,
            queued: (Model_VolvoGeneratedLabelData[])[Row(9999)]
        );

        await viewModel.OpenVolvoLabelCommand.ExecuteAsync(null);

        printCalled.Should().BeFalse();
        viewModel.StatusMessage.Should().Contain("no queued Volvo labels");
    }

    [Fact]
    public async Task OpenVolvoLabelCommand_ShouldReportTheMissingPrinter_WhenNoLabelPrinterIsAvailable()
    {
        var viewModel = CreateViewModel(withLabelPrinting: false);

        await viewModel.OpenVolvoLabelCommand.ExecuteAsync(null);

        viewModel.StatusMessage.Should().Contain("LabelView");
    }

    private static Model_VolvoGeneratedLabelData Row(int? employeeNumber) =>
        new()
        {
            Id = 1,
            ShipmentId = 7,
            ShipmentNumber = 40021,
            ShipmentDate = new DateTime(2026, 12, 7),
            PartNumber = "TEST-23-12729-008",
            Quantity = 1250,
            SkidNumber = 1,
            TotalSkids = 2,
            PartDescription = "TEST-Coil",
            EmployeeNumber = employeeNumber,
            CreatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
            UpdatedAt = new DateTime(2026, 12, 8, 8, 15, 0),
        };

    private static ViewModel_Volvo_ShipmentEntry CreateViewModel(
        Mock<IService_LabelViewLauncher>? labelViewLauncher = null,
        Mock<IService_LabelPrinting>? labelPrinting = null,
        IReadOnlyList<Model_VolvoGeneratedLabelData>? queued = null,
        bool withLabelPrinting = true
    )
    {
        var mediatorMock = new Mock<IMediator>();
        mediatorMock
            .Setup(mediator => mediator.Send(It.IsAny<GetVolvoGeneratedLabelDataQuery>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_VolvoGeneratedLabelData>(
                        queued ?? (Model_VolvoGeneratedLabelData[])[Row(s_operatorEmployeeNumber)]
                    )
                )
            );

        var receivingValidationMock = new Mock<IService_ReceivingValidation>();
        receivingValidationMock
            .SetupGet(service => service.PresetLocations)
            .Returns(Array.Empty<string>());
        receivingValidationMock.SetupGet(service => service.UseMockLocationList).Returns(false);

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(service => service.CurrentSession)
            .Returns(
                new Model_UserSession(
                    new Model_User { EmployeeNumber = s_operatorEmployeeNumber }
                )
            );

        return new ViewModel_Volvo_ShipmentEntry(
            mediatorMock.Object,
            new Mock<IService_InforVisual>().Object,
            receivingValidationMock.Object,
            (labelViewLauncher ?? new Mock<IService_LabelViewLauncher>()).Object,
            new Mock<IService_ReportingClipboard>().Object,
            new Mock<IService_VolvoRecipientSettings>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Window>().Object,
            sessionManager.Object,
            new Mock<IService_Notification>().Object,
            labelPathResolver: new Mock<IService_SettingsLabelPathResolver>().Object,
            labelPrinting: withLabelPrinting ? labelPrinting?.Object : null
        );
    }

    private static Model_PrintJobResult SentJob(int tagCount) =>
        new()
        {
            JobId = "job-test",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrinterName = "Volvo Printer",
            PageCount = tagCount,
        };
}
