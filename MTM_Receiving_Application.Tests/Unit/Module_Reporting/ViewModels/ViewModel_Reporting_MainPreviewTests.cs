using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Reporting.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reporting.ViewModels;

/// <summary>
/// The end-of-day report's print button saves the report PDF and prints that saved PDF, so the
/// paper is the same report the operator keeps.
/// </summary>
public sealed class ViewModel_Reporting_MainPreviewTests
{
    private const string ReportFolder = @"\\server\share\RECEIVING\EoD Reports";
    private const string SavedPdfPath = ReportFolder + @"\End of Day Report.pdf";

    [Fact]
    public void PrintControl_ShouldLabelTheActionSavePdfAndPrint_WhenTheReportIsPreviewed()
    {
        var viewModel = CreatePrintedReportViewModel();

        viewModel.PrintControl.PrimaryAction!.Label.Should().Be("Save PDF and Print");
    }

    [Fact]
    public async Task PrintReportAsync_ShouldSaveThePdfAndPrintTheSavedFile_WhenTheReportIsPrinted()
    {
        var cards = new[] { new Model_ReportingPreviewModuleCard { ModuleName = "Dunnage" } };
        var (viewModel, reportingOutput) = CreatePrintedReportSetup(cards);

        await viewModel.PrintReportCommand.ExecuteAsync(null);

        reportingOutput.Verify(
            service =>
                service.WriteReportPdfAsync(
                    It.Is<IReadOnlyList<Model_ReportingPreviewModuleCard>>(written =>
                        written.Count == 1 && ReferenceEquals(written[0], cards[0])
                    ),
                    It.IsAny<string>(),
                    ReportFolder,
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
        reportingOutput.Verify(service => service.PrintSavedFileAsync(SavedPdfPath), Times.Once);
        reportingOutput.Verify(
            service => service.RevealSavedFileAsync(It.IsAny<string>()),
            Times.Never
        );
        viewModel.StatusMessage.Should().Contain(SavedPdfPath);
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel.PrintControl.Result!.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
    }

    [Fact]
    public async Task PrintReportAsync_ShouldSaveThePdfAndPrintTheSavedFile_WhenThePrintButtonRuns()
    {
        var cards = new[] { new Model_ReportingPreviewModuleCard { ModuleName = "Dunnage" } };
        var (viewModel, reportingOutput) = CreatePrintedReportSetup(cards);

        await viewModel.PrintControl.RunAsync(viewModel.PrintControl.PrimaryAction!.ActionKey);

        reportingOutput.Verify(service => service.PrintSavedFileAsync(SavedPdfPath), Times.Once);
        viewModel.PrintControl.HasResult.Should().BeTrue();
    }

    [Fact]
    public async Task PrintReportAsync_ShouldNotSendThePdfToPrint_WhenTheSaveFails()
    {
        var cards = new[] { new Model_ReportingPreviewModuleCard { ModuleName = "Dunnage" } };
        var (viewModel, reportingOutput) = CreatePrintedReportSetup(cards);
        reportingOutput
            .Setup(service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<string>("Could not reach the report folder.")
            );

        await viewModel.PrintReportCommand.ExecuteAsync(null);

        reportingOutput.Verify(
            service => service.PrintSavedFileAsync(It.IsAny<string>()),
            Times.Never
        );
        viewModel.StatusMessage.Should().Contain("Could not reach the report folder.");
        viewModel.PrintControl.Result!.Outcome.Should().Be(Enum_PrintJobOutcome.Failed);
    }

    [Fact]
    public async Task PrintReportAsync_ShouldSendNothing_WhenThereIsNoReport()
    {
        var (viewModel, reportingOutput) = CreatePrintedReportSetup([]);
        viewModel.PreviewSections = [];
        viewModel.IncludedPreviewModuleCards = [];

        await viewModel.PrintControl.RunAsync(viewModel.PrintControl.PrimaryAction!.ActionKey);

        reportingOutput.Verify(
            service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
        reportingOutput.Verify(
            service => service.PrintSavedFileAsync(It.IsAny<string>()),
            Times.Never
        );
    }

    private static ViewModel_Reporting_Main CreatePrintedReportViewModel() =>
        CreatePrintedReportSetup([]).ViewModel;

    private static (
        ViewModel_Reporting_Main ViewModel,
        Mock<IService_ReportingOutput> ReportingOutput
    ) CreatePrintedReportSetup(IReadOnlyList<Model_ReportingPreviewModuleCard> cards)
    {
        var reportingSettings = new Mock<IService_ReportingSettings>();
        reportingSettings
            .Setup(service => service.GetPdfSaveFolderAsync(It.IsAny<int?>()))
            .ReturnsAsync(ReportFolder);

        var reportingOutput = new Mock<IService_ReportingOutput>();
        reportingOutput
            .Setup(service =>
                service.WriteReportPdfAsync(
                    It.IsAny<IReadOnlyList<Model_ReportingPreviewModuleCard>>(),
                    It.IsAny<string>(),
                    ReportFolder,
                    It.IsAny<string>(),
                    It.IsAny<DateTime>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success(SavedPdfPath));
        reportingOutput
            .Setup(service => service.PrintSavedFileAsync(SavedPdfPath))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var viewModel = new ViewModel_Reporting_Main(
            new Mock<IService_Reporting>().Object,
            new Mock<IService_ReportingClipboard>().Object,
            new Mock<IService_ReportingRecipientSettings>().Object,
            reportingSettings.Object,
            reportingOutput.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            new Mock<IService_SharedPrintPreviewLauncher>().Object
        );

        viewModel.PreviewSections = new ObservableCollection<Model_ReportSection>(
            [new Model_ReportSection { ModuleName = "Dunnage", Title = "Dunnage Activity" }]
        );
        viewModel.IncludedPreviewModuleCards = new ObservableCollection<Model_ReportingPreviewModuleCard>(
            cards
        );

        return (viewModel, reportingOutput);
    }
}
