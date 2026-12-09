using System;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The preview reports the outcome where the operator can read it: it stays open until they dismiss it, so
/// a sent job names its printer, a failed one shows the reason and can be tried again, and a machine with
/// no printer says so before anything is pressed (FR-011, FR-006, spec Edge Cases).
/// </summary>
public sealed class ViewModel_Shared_PrintPreviewOutcomeTests
{
    [Fact]
    public async Task PrintAsync_ShouldNameThePrinterAndStayOpen_WhenTheJobIsSent()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.SendJob = _ =>
            Task.FromResult(Result(Enum_PrintJobOutcome.Sent, "Receiving Printer", message: null));

        await preview.PrintAsync();

        preview
            .Completion.IsCompleted.Should()
            .BeFalse("the window stays open until the operator dismisses it");
        preview.ResultText.Should().Contain("Receiving Printer");
        preview.HasSent.Should().BeTrue();
        preview.WasPrinted.Should().BeTrue();
        preview.PrintButtonLabel.Should().Be("Close", "the same button now dismisses the window");
    }

    [Fact]
    public async Task PrintAsync_ShouldCompleteAsPrinted_WhenTheOperatorDismissesASentJob()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.SendJob = _ =>
            Task.FromResult(Result(Enum_PrintJobOutcome.Sent, "Receiving Printer", message: null));

        await preview.PrintAsync();
        preview.Dismiss();

        (await preview.Completion).Should().BeTrue("a job did go out, so the preview is not a cancellation");
    }

    [Fact]
    public async Task PrintAsync_ShouldShowTheReasonAndOfferAnotherAttempt_WhenTheSendFails()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.SendJob = _ =>
            Task.FromResult(
                Result(Enum_PrintJobOutcome.Failed, "Receiving Printer", "the printer is offline")
            );

        await preview.PrintAsync();

        preview.ResultText.Should().Contain("offline");
        preview.HasSent.Should().BeFalse();
        preview.WasPrinted.Should().BeFalse();
        preview.Completion.IsCompleted.Should().BeFalse();
        preview.PrintButtonLabel.Should().Be("Print", "a failed job is tried again from the same button");
    }

    [Fact]
    public async Task PrintAsync_ShouldSendASecondTime_WhenTheOperatorRetriesAfterAFailure()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();
        var attempts = 0;

        preview.SendJob = _ =>
        {
            attempts++;

            return Task.FromResult(
                attempts == 1
                    ? Result(Enum_PrintJobOutcome.Failed, "Receiving Printer", "the printer is offline")
                    : Result(Enum_PrintJobOutcome.Sent, "Receiving Printer", message: null)
            );
        };

        await preview.PrintAsync();
        await preview.PrintAsync();

        attempts.Should().Be(2);
        preview.HasSent.Should().BeTrue();
        preview.PrintButtonLabel.Should().Be("Close");
    }

    [Fact]
    public async Task PrintAsync_ShouldCompleteAsNotPrinted_WhenAFailedJobIsDismissed()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.SendJob = _ =>
            Task.FromResult(Result(Enum_PrintJobOutcome.Failed, "Receiving Printer", "the printer is offline"));

        await preview.PrintAsync();
        preview.Dismiss();

        (await preview.Completion).Should().BeFalse("nothing reached the printer");
    }

    [Fact]
    public async Task PrintAsync_ShouldRefuseToSendAndSayWhy_WhenNoPrinterIsInstalled()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(printers: []);
        var sent = false;

        preview.SendJob = _ =>
        {
            sent = true;

            return Task.FromResult(Result(Enum_PrintJobOutcome.Sent, "Nowhere", message: null));
        };

        preview.IsPrinterMissing.Should().BeTrue();
        preview.CanPrint.Should().BeFalse("there is nowhere to send the job");
        preview.PrinterMessage.Should().Contain("No printer is installed");

        await preview.PrintAsync();

        sent.Should().BeFalse();
        preview.ResultText.Should().Contain("No printer is installed");
    }

    [Fact]
    public void Constructor_ShouldSayTheSavedPrinterIsGone_WhenTheMachineNoLongerListsIt()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(
            printers: ["Label A", "Label B"],
            setup: new Model_PrintSetup { PrinterName = "Retired Printer", PaperName = "Letter" }
        );

        preview.IsPrinterMissing.Should().BeFalse();
        preview.CanPrint.Should().BeTrue();
        preview.PrinterMessage.Should().Contain("Retired Printer");
        preview.PrinterMessage.Should().Contain("selected instead");
        preview.PrinterMessage.Should().Contain(preview.SelectedPrinter);
    }

    [Fact]
    public void Constructor_ShouldSayNothing_WhenTheSavedPrinterIsTheChosenOne()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(
            printers: ["Label A"],
            setup: new Model_PrintSetup { PrinterName = "Label A", PaperName = "Letter" }
        );

        preview.PrinterMessage.Should().BeEmpty();
    }

    [Fact]
    public void Constructor_ShouldClaimNothing_WhenTheCallerNeverListedThePrinters()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(printers: null);

        preview.IsPrinterMissing.Should().BeFalse("nothing is known, so nothing is claimed");
        preview.CanPrint.Should().BeTrue();
        preview.PrinterMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task Constructor_ShouldOpenWithPrintHeld_WhenTheLauncherSaysThePrinterIsWrong()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview(
            printers: ["Label A", "Label B"],
            printerRefusal: "The printer 'Receiving Printer' is not installed on this machine, so nothing was sent."
        );

        preview
            .CanPrint.Should()
            .BeFalse("the window opens so the operator can fix it, but nothing is sent until they do");
        preview.PrinterMessage.Should().Contain("not installed");
        preview.Completion.IsCompleted.Should().BeFalse("the preview is on screen, not refused away");

        preview.SelectedPrinter = "Label B";

        preview.CanPrint.Should().BeTrue("choosing another printer is the operator answering the refusal");
        preview.PrinterMessage.Should().BeEmpty();
    }

    [Fact]
    public async Task PrintAgainAsync_ShouldBeOfferedAfterAFailure_WhenTheJobWasRetained()
    {
        var preview = ViewModel_Shared_PrintPreviewTests.CreatePreview();

        preview.SendJob = _ =>
            Task.FromResult(Result(Enum_PrintJobOutcome.Failed, "Receiving Printer", "offline"));

        await preview.PrintAsync();

        preview.WasPrinted.Should().BeFalse();
        preview.Completion.IsCompleted.Should().BeFalse();
    }

    private static Model_PrintJobResult Result(
        Enum_PrintJobOutcome outcome,
        string printerName,
        string? message
    ) =>
        new()
        {
            JobId = "job",
            PrintTypeKey = PrintTypeCatalog.NormalLabelsKey,
            PrinterName = printerName,
            PageCount = 3,
            Outcome = outcome,
            Message = message,
            SentAt = outcome == Enum_PrintJobOutcome.Sent ? DateTimeOffset.UtcNow : null,
        };
}
