using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// A second activation while a job prepares submits exactly one job, the action stays disabled with a
/// visible reason until the outcome is known, and an uncertain outcome is never retried automatically
/// (FR-070, FR-071, SC-016).
/// </summary>
public sealed class ViewModel_Shared_PrintControlBusyStateTests
{
    [Fact]
    public async Task RunAsync_ShouldSubmitExactlyOneJob_WhenASecondActivationArrivesWhileTheFirstIsActive()
    {
        var gate = new TaskCompletionSource<Model_PrintJobResult>();
        var launcher = new RecordingPrintPreviewLauncher { Handler = _ => gate.Task };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        var first = control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        var second = control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        launcher.Requests.Should().ContainSingle("one activation is one job");

        gate.SetResult(PrintControlTestDoubles.Sent(3));
        await Task.WhenAll(first, second);

        launcher.Requests.Should().ContainSingle();
        control.IsPrintActive.Should().BeFalse();
    }

    [Fact]
    public async Task RunAsync_ShouldDisableTheActionWithAVisibleReason_WhileAJobIsActive()
    {
        var gate = new TaskCompletionSource<Model_PrintJobResult>();
        var launcher = new RecordingPrintPreviewLauncher { Handler = _ => gate.Task };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        var running = control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.IsPrintActive.Should().BeTrue();
        control.IsActionEnabled.Should().BeFalse();
        control.BusyText.Should().NotBeNullOrWhiteSpace("the disabled state always has a reason");

        gate.SetResult(PrintControlTestDoubles.Sent(3));
        await running;

        control.IsActionEnabled.Should().BeTrue();
    }

    [Fact]
    public async Task RunAsync_ShouldNotRetryAutomatically_WhenTheOutcomeIsUncertain()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ =>
                Task.FromResult(
                    new Model_PrintJobResult
                    {
                        JobId = "job-test",
                        Outcome = Enum_PrintJobOutcome.Failed,
                        PrinterName = "Receiving Printer",
                        Message = "The spooler did not answer.",
                    }
                ),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        launcher.Requests.Should().ContainSingle("an uncertain submission is never retried by the control");
        control
            .CanPrintAgain.Should()
            .BeTrue("a failed job is exactly the one the operator wants to send again");
        control.IsPrintActive.Should().BeFalse();

        // The second job is the operator's decision, and it is the retained document that goes, not a
        // fresh build (FR-057, FR-071).
        await control.PrintAgainAsync();

        launcher.Requests.Should().HaveCount(2);
        launcher.Requests[0].Document.Should().BeSameAs(launcher.Requests[1].Document);
    }
}
