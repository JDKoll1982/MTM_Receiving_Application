using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.ViewModels;

/// <summary>
/// `Test print` sends exactly one page to that print type's printer and answers on the page it was
/// pressed on (FR-042, SC-010).
/// </summary>
public sealed class ViewModel_Settings_PrintingTestPrintTests
{
    [Fact]
    public async Task TestPrintAsync_ShouldSendOnePageForThatPrintType_WhenItIsPressed()
    {
        var testPage = new Mock<IService_SharedPrintTestPage>();
        testPage
            .Setup(service =>
                service.PrintOnePageAsync(
                    It.IsAny<string>(),
                    It.IsAny<Model_PrintSetup>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    Outcome = Enum_PrintJobOutcome.Sent,
                    PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
                    PrinterName = "Label A",
                }
            );

        var page = ViewModel_Settings_PrintingTests.Create(testPage: testPage);

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        await row.TestPrintAsync();

        testPage.Verify(
            service =>
                service.PrintOnePageAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup => setup == row.Setup),
                    "6229",
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        page.ResultText.Should().Contain("one page").And.Contain("Label A");
    }

    [Fact]
    public async Task TestPrintAsync_ShouldReportTheOutcomeInPlace_WhenTheJobIsRefused()
    {
        var testPage = new Mock<IService_SharedPrintTestPage>();
        testPage
            .Setup(service =>
                service.PrintOnePageAsync(
                    It.IsAny<string>(),
                    It.IsAny<Model_PrintSetup>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                new Model_PrintJobResult
                {
                    Outcome = Enum_PrintJobOutcome.Failed,
                    Message = "The test page could not be printed: no paper.",
                }
            );

        var page = ViewModel_Settings_PrintingTests.Create(testPage: testPage);

        await page.LoadAsync();

        var rowsBefore = page.Rows.Count;

        await page.Rows[0].TestPrintAsync();

        page.ResultText.Should().Contain("no paper");
        page.Rows.Should().HaveCount(rowsBefore, "the outcome is reported on this page");
    }

    [Fact]
    public async Task TestPrintAsync_ShouldNotClaimTheSpoolerTookIt_WhenTheOutcomeIsNotSent()
    {
        var testPage = new Mock<IService_SharedPrintTestPage>();
        testPage
            .Setup(service =>
                service.PrintOnePageAsync(
                    It.IsAny<string>(),
                    It.IsAny<Model_PrintSetup>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Cancelled }
            );

        var page = ViewModel_Settings_PrintingTests.Create(testPage: testPage);

        await page.LoadAsync();
        await page.Rows[0].TestPrintAsync();

        page.ResultText.Should().NotContain("one page");
    }

    [Fact]
    public async Task TestPrintAsync_ShouldProveThePrinterTheRowShows_WhenItDiffersFromTheSavedOne()
    {
        var testPage = new Mock<IService_SharedPrintTestPage>();
        testPage
            .Setup(service =>
                service.PrintOnePageAsync(
                    It.IsAny<string>(),
                    It.IsAny<Model_PrintSetup>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var page = ViewModel_Settings_PrintingTests.Create(testPage: testPage);

        await page.LoadAsync();

        var row = page.Rows.Single(candidate =>
            candidate.PrintType.Key == PrintTypeCatalog.NormalLabelsKey
        );

        // A printer the operator has just chosen in the row, not the one the store still holds.
        row.SelectedPrinter = "TEST-Newly Chosen Printer";

        await row.TestPrintAsync();

        testPage.Verify(
            service =>
                service.PrintOnePageAsync(
                    PrintTypeCatalog.NormalLabelsKey,
                    It.Is<Model_PrintSetup>(setup =>
                        setup.PrinterName == "TEST-Newly Chosen Printer"
                    ),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );

        page.ResultText.Should().Contain("TEST-Newly Chosen Printer");
    }

    [Fact]
    public void BuildDocument_ShouldBeOnePageOfFacts_WhenTheTestPrintIsBuilt()    {
        var service = new MTM_Receiving_Application.Module_Shared.Services.Service_SharedPrintTestPage(
            new Mock<IService_SharedPrintSettings>().Object,
            new Mock<IService_SharedPrinterCapabilities>().Object,
            new Mock<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_UserSessionManager>().Object,
            new Mock<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_LoggingUtility>().Object
        );

        var document = service.BuildDocument(
            PrintTypeCatalog.Get(PrintTypeCatalog.NormalPrintPaperKey),
            new Model_PrintSetup
            {
                PrinterName = "Office Laser",
                PaperName = "Letter",
                PaperWidthInches = 8.5f,
                PaperHeightInches = 11f,
                Landscape = false,
            },
            "6229"
        );

        var plan = MTM_Receiving_Application.Module_Shared.Helpers.Helper_SharedPrintTablePageRenderer
            .BuildPlan(
                document,
                new Model_PrintOptions(),
                new System.Drawing.RectangleF(0f, 0f, 215.9f, 279.4f)
            );

        plan.Count.Should().Be(1, "the test print is exactly one page");
        plan.Pages[0]
            .Items.Select(item => item.Text ?? string.Empty)
            .Should()
            .Contain(text => text.Contains("6229"))
            .And.Contain(text => text.Contains("Office Laser"));
    }
}
