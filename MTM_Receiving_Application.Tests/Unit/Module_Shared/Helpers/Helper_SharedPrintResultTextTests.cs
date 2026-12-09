using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Helpers;

/// <summary>
/// One place turns a result into the operator's sentence, and the sentence claims only what the
/// application knows: a job is sent to the printer, never printed (FR-072).
/// </summary>
public sealed class Helper_SharedPrintResultTextTests
{
    [Fact]
    public void Describe_ShouldCountLabelsAndNameThePrinter_WhenTheJobWasSent()
    {
        var text = Helper_SharedPrintResultText.Describe(Sent(12));

        text.Should().Be("Sent 12 labels to Receiving Printer");
    }

    [Fact]
    public void Describe_ShouldUseTheSingular_WhenOneLabelWasSent()
    {
        Helper_SharedPrintResultText.Describe(Sent(1)).Should().Be("Sent 1 label to Receiving Printer");
    }

    [Fact]
    public void Describe_ShouldCountPages_WhenTheJobIsAPaperDocument()
    {
        var text = Helper_SharedPrintResultText.Describe(
            Sent(3, PrintTypeCatalog.NormalPrintPaperKey)
        );

        text.Should().Be("Sent 3 pages to Receiving Printer");
    }

    [Fact]
    public void Describe_ShouldReadAsCancelledAndSentNothing_WhenTheJobWasCancelled()
    {
        var text = Helper_SharedPrintResultText.Describe(
            new Model_PrintJobResult
            {
                JobId = "job-2",
                Outcome = Enum_PrintJobOutcome.Cancelled,
                PrinterName = "Receiving Printer",
            }
        );

        text.Should().Contain("cancel", Exactly.Once());
        text.Should().Contain("nothing was sent");
    }

    [Fact]
    public void Describe_ShouldCarryTheReason_WhenTheJobWasRefused()
    {
        var text = Helper_SharedPrintResultText.Describe(
            new Model_PrintJobResult
            {
                JobId = "job-3",
                Outcome = Enum_PrintJobOutcome.Refused,
                PrinterName = "Receiving Printer",
                Message = "Copies must be between 1 and 50.",
            }
        );

        text.Should().Contain("refused").And.Contain("Copies must be between 1 and 50.");
    }

    [Fact]
    public void Describe_ShouldNameThePrinter_WhenTheJobFailedWithoutAMessage()
    {
        var text = Helper_SharedPrintResultText.Describe(
            new Model_PrintJobResult
            {
                JobId = "job-4",
                Outcome = Enum_PrintJobOutcome.Failed,
                PrinterName = "Receiving Printer",
            }
        );

        text.Should().Contain("failed").And.Contain("Receiving Printer");
    }

    [Fact]
    public void Describe_ShouldNeverSayPrinted_WhenTheSpoolerAcceptedTheJob()
    {
        Helper_SharedPrintResultText
            .Describe(Sent(12))
            .Should()
            .NotContain("printed", "Print() returning means the spooler accepted the job, nothing more");
    }

    [Fact]
    public void Describe_ShouldNameTheHandOffAndTheLabel_WhenTheJobLeftTheApplication()
    {
        var text = Helper_SharedPrintResultText.Describe(
            new Model_PrintJobResult
            {
                JobId = "job-5",
                Outcome = Enum_PrintJobOutcome.HandedOff,
                LabelKey = LabelCatalog.MasterKey,
            }
        );

        text.Should().Contain("LABELVIEW");
        text.Should().Contain("Expo - Receiving Master Label App ver 1.0");
        text.Should().NotContain("printed");
        text.Should().NotStartWith("Sent", "the spooler never received this job");
    }

    private static Model_PrintJobResult Sent(int pageCount, string printTypeKey = PrintTypeCatalog.NormalLabelsKey) =>
        new()
        {
            JobId = "job-1",
            Outcome = Enum_PrintJobOutcome.Sent,
            PrintTypeKey = printTypeKey,
            PrinterName = "Receiving Printer",
            PageCount = pageCount,
        };
}
