using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// One line, read before paper is spent: the count, the printer, the paper, the orientation and the
/// copies, and nothing that claims a page printed (FR-066).
/// </summary>
public sealed class Helper_SharedPrintJobSummaryTextTests
{
    [Fact]
    public void Describe_ShouldReadCountPrinterPaperOrientationAndCopies_WhenTheJobIsReady()
    {
        var text = Helper_SharedPrintJobSummaryText.Describe(
            new Model_PrintJobSummary
            {
                Count = 12,
                PrinterName = "Receiving Printer",
                PaperName = "Letter",
                Landscape = true,
                Copies = 2,
            }
        );

        text.Should().Be("12 pages · Receiving Printer · Letter · landscape · 2 copies");
    }

    [Fact]
    public void Describe_ShouldUseTheSingular_WhenOnePageAndOneCopyAreAskedFor()
    {
        Helper_SharedPrintJobSummaryText
            .Describe(
                new Model_PrintJobSummary
                {
                    Count = 1,
                    PrinterName = "Receiving Printer",
                    PaperName = "Letter",
                    Landscape = false,
                    Copies = 1,
                }
            )
            .Should()
            .Be("1 page · Receiving Printer · Letter · portrait · 1 copy");
    }

    [Fact]
    public void Describe_ShouldStayOnOneLine_WhenTheWholeSummaryIsRendered()
    {
        Helper_SharedPrintJobSummaryText
            .Describe(new Model_PrintJobSummary { Count = 3, PrinterName = "Zebra", PaperName = "Label" })
            .Should()
            .NotContain("\n");
    }

    [Fact]
    public void Describe_ShouldNameTheMissingPrinter_WhenNoneIsChosenYet()
    {
        Helper_SharedPrintJobSummaryText
            .Describe(new Model_PrintJobSummary { Count = 1, PaperName = "Letter" })
            .Should()
            .Contain("no printer chosen");
    }

    [Fact]
    public void DescribeDestination_ShouldLeaveTheCountOut_WhenTheSurfaceStatesItSeparately()
    {
        Helper_SharedPrintJobSummaryText
            .DescribeDestination(
                new Model_PrintJobSummary
                {
                    Count = 2,
                    PrinterName = "\\\\mtmanu-dc01\\Receiving Printer Expo",
                    PaperName = "Letter",
                    Landscape = true,
                    Copies = 1,
                }
            )
            .Should()
            .Be("\\\\mtmanu-dc01\\Receiving Printer Expo · Letter · Landscape · 1 copy");
    }

    [Fact]
    public void DescribeDestination_ShouldNamePortraitAndTheOwnPaper_WhenNothingElseIsChosen()
    {
        Helper_SharedPrintJobSummaryText
            .DescribeDestination(new Model_PrintJobSummary { Count = 1, PrinterName = "Zebra" })
            .Should()
            .Be("Zebra · printer's own paper · Portrait · 1 copy");
    }
}
