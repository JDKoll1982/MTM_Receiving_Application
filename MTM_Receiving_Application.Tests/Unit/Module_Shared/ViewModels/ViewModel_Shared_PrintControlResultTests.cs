using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The strip names the printer and the count and reads as sent, a cancelled job reads as cancelled and
/// sent nothing, and a failure names the printer or the setting (FR-011, FR-059, FR-072).
/// </summary>
public sealed class ViewModel_Shared_PrintControlResultTests
{
    [Fact]
    public async Task RunAsync_ShouldNameThePrinterAndTheCountAndReadAsSent_WhenTheJobIsSent()
    {
        var control = PrintControlTestDoubles.CreateControl();

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.HasResult.Should().BeTrue();
        control.ResultText.Should().Be("Sent 3 labels to Receiving Printer");
        control.ResultText.Should().NotContain("printed");
    }

    [Fact]
    public async Task RunAsync_ShouldReadAsCancelledAndSentNothing_WhenTheJobWasCancelled()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Cancelled()),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.ResultText.Should().Contain("cancel");
        control.ResultText.Should().Contain("nothing was sent");
    }

    [Fact]
    public async Task RunAsync_ShouldNameTheFailingSetting_WhenTheJobWasRefused()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ =>
                Task.FromResult(
                    PrintControlTestDoubles.Refused(
                        "The saved setup no longer applies to 'Receiving Printer': tray."
                    )
                ),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.ResultText.Should().Contain("Receiving Printer");
        control.ResultText.Should().Contain("tray");
    }

    [Fact]
    public async Task RunAsync_ShouldReportAFailedLauncher_WhenItThrows()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => throw new System.InvalidOperationException("The window could not open."),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.ResultText.Should().Contain("failed");
        control.ResultText.Should().Contain("The window could not open.");
        control.IsPrintActive.Should().BeFalse("a failed job never leaves the control stuck");
    }
}
