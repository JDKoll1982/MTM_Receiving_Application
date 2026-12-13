using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The batch report hands one table document to the launcher, saves the same document as a PDF, and
/// writes no temporary file to reach a browser (FR-001, FR-017, FR-032).
/// </summary>
public sealed class ViewModel_Receiving_BatchReportPrintTests
{
    [Fact]
    public void Build_ShouldProduceATableDocument_WhenTheBatchIsReported()
    {
        var viewModel = Create();

        viewModel.Build();

        viewModel.HasDocument.Should().BeTrue();
        viewModel.Document!.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        viewModel
            .Document.Blocks!.SelectMany(block =>
                new[] { block.Text ?? string.Empty }.Concat(
                    block.Rows?.SelectMany(row => row) ?? (string[])[]
                )
            )
            .Should()
            .Contain("TEST-BATCH-1");
    }

    [Fact]
    public async Task PrintAsync_ShouldHandTheDocumentToTheLauncher_WhenItIsPrinted()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = Create(launcher: launcher);
        viewModel.Build();

        var before = HtmlFilesInTemp();

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Should().BeSameAs(viewModel.Document);
        HtmlFilesInTemp().Should().BeEquivalentTo(before, "nothing is written to reach a browser");

        // The strip holds the request it sent, so Print again re-sends this report (FR-057, FR-059).
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel
            .PrintControl.PrintAgainVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
    }

    [Fact]
    public async Task SavePdfAsync_ShouldWriteTheSameDocument_WhenTheOperatorAsksForAPdf()
    {
        var path = Path.Combine(Path.GetTempPath(), $"mtm-batch-{Guid.NewGuid():N}.pdf");
        var pdf = new Mock<IService_SharedPrintPdf>();
        pdf.Setup(service =>
                service.WriteAsync(
                    It.IsAny<string>(),
                    It.IsAny<Model_PrintDocument>(),
                    It.IsAny<Model_PrintOptions>(),
                    It.IsAny<float>(),
                    It.IsAny<float>(),
                    It.IsAny<System.Threading.CancellationToken>()
                )
            )
            .ReturnsAsync(
                MTM_Receiving_Application.Module_Core.Models.Core.Model_Dao_Result_Factory.Success<int>(1)
            );

        try
        {
            var viewModel = Create(pdf: pdf);
            viewModel.Build();

            var result = await viewModel.SavePdfAsync(path);

            result.IsSuccess.Should().BeTrue();

            pdf.Verify(
                service =>
                    service.WriteAsync(
                        path,
                        viewModel.Document!,
                        It.IsAny<Model_PrintOptions>(),
                        ViewModel_Receiving_BatchReport.PageWidthMm,
                        ViewModel_Receiving_BatchReport.PageHeightMm,
                        It.IsAny<System.Threading.CancellationToken>()
                    ),
                Times.Once
            );

            viewModel.StatusMessage.Should().Contain(path);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Fact]
    public void Build_ShouldProduceTheSameDocument_WhenTwoReportsDescribeTheSameBatch()
    {
        // The edit-mode report and the standalone report are the same view model, so two reports over
        // the same batch must describe it identically: that is what makes the two surfaces one document
        // rather than two that happen to look alike.
        var first = Create();
        var second = Create();

        first.Build();
        second.Build();

        first.Document.Should().BeEquivalentTo(second.Document);
    }

    [Fact]
    public async Task PrintAsync_ShouldSendNothing_WhenTheReportWasNotBuilt()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = Create(launcher: launcher);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().BeEmpty();
    }

    [Fact]
    public void Labels_ShouldComeFromTheSettingsDefaults_WhenTheDialogIsBuilt()
    {
        var viewModel = Create();

        viewModel.DialogTitle.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportTitle));
        viewModel.PrintText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPrint));
        viewModel
            .SaveAsPdfText.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportSaveAsPdf));
        viewModel.RetryText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportRetry));
        viewModel.CloseText.Should().Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportClose));
    }

    [Fact]
    public void Build_ShouldReportTheFailureAndOfferTheRetry_WhenTheBatchCannotBeDescribed()
    {
        // A stale selection hands the dialog a row that is no longer a load, and the builder throws.
        var viewModel = Create(skids: new List<Model_ReceivingLoad> { null! });

        viewModel.Build();

        viewModel.Document.Should().BeNull("an empty report is worse than a stated failure");
        viewModel.HasError.Should().BeTrue();
        viewModel
            .ErrorMessage.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportBuildFailed));
        viewModel.RetryCommand.Should().NotBeNull();
    }

    [Fact]
    public void StatusMessages_ShouldComeFromTheSettingsDefaults_WhenAPdfOrPrintStepFails()
    {
        var viewModel = Create();

        viewModel.NotePdfFailed();

        viewModel
            .StatusMessage.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPdfFailed));

        viewModel.NotePrintFailed();

        viewModel
            .StatusMessage.Should()
            .Be(Default(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ReportPrintFailed));
    }

    private static string Default(string key) => ReceivingSettingsDefaults.StringDefaults[key];

    private static HashSet<string> HtmlFilesInTemp() =>
        Directory
            .EnumerateFiles(Path.GetTempPath(), "*.html", SearchOption.TopDirectoryOnly)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    private static ViewModel_Receiving_BatchReport Create(
        Mock<IService_SharedPrintPreviewLauncher>? launcher = null,
        Mock<IService_SharedPrintPdf>? pdf = null,
        IReadOnlyList<Model_ReceivingLoad>? skids = null
    )
    {
        if (launcher is null)
        {
            launcher = new Mock<IService_SharedPrintPreviewLauncher>();
            launcher
                .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
                .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        }

        skids ??= new List<Model_ReceivingLoad>
        {
            new Model_ReceivingLoad
            {
                LoadID = Guid.NewGuid(),
                InitialLocation = "TEST-LOC-1",
                HeatLotNumber = "TEST-LOT-1",
                WeightQuantity = 1200m,
                PartID = "TEST-TARGET-1",
                PoNumber = "TEST-PO-1",
            },
        };

        return new ViewModel_Receiving_BatchReport(
            new Model_ReprintBatchHandoff
            {
                BatchId = "TEST-BATCH-1",
                SourcePartId = "TEST-SOURCE-1",
                TargetPartId = "TEST-TARGET-1",
                SelectedTotal = 1200m,
                ExpectedTotal = 1200m,
                Variance = 0m,
                Tolerance = 1m,
                CreatedUtc = new DateTime(2026, 12, 8, 14, 30, 0, DateTimeKind.Utc),
                CreatedByDisplayName = "TEST-Operator",
            },
            skids,
            1m,
            new Mock<IService_LoggingUtility>().Object,
            launcher.Object,
            (pdf ?? new Mock<IService_SharedPrintPdf>()).Object
        );
    }
}
