using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// <c>Print again</c> repeats the retained job and the setup actually used and never reads the shared
/// queue; the single-label replacement produces exactly one page (FR-057, FR-058, SC-014).
/// </summary>
public sealed class ViewModel_Shared_PrintControlRepeatTests
{
    [Fact]
    public async Task PrintAgainAsync_ShouldSendTheSamePages_WhenTheFirstJobWasSent()
    {
        var launcher = new RecordingPrintPreviewLauncher();
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintAgainAsync();

        launcher.Requests.Should().HaveCount(2);
        launcher.Requests[1].Document.Should().BeSameAs(launcher.Requests[0].Document);
        launcher.Requests[1].Document.Pages!.Count.Should().Be(3);
    }

    [Fact]
    public async Task PrintAgainAsync_ShouldNotRebuildFromTheSurface_WhenItRepeats()
    {
        var builds = 0;
        var launcher = new RecordingPrintPreviewLauncher();
        var control = PrintControlTestDoubles.CreateControl(
            launcher: launcher,
            buildRequest: () =>
            {
                builds++;
                return PrintControlTestDoubles.Request(3);
            }
        );

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintAgainAsync();

        builds.Should().Be(1, "a repeat sends what was sent, not a fresh read of the queue");
    }

    [Fact]
    public async Task PrintAgainAsync_ShouldSendNothing_WhenNoJobHasBeenSent()
    {
        var launcher = new RecordingPrintPreviewLauncher();
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.PrintAgainAsync();

        launcher.Requests.Should().BeEmpty();
    }

    [Fact]
    public async Task PrintSingleLabelAsync_ShouldSendExactlyOnePage_WhenAPageIsChosen()
    {
        var launcher = new RecordingPrintPreviewLauncher();
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintSingleLabelAsync(1);

        launcher.Requests.Should().HaveCount(2);
        launcher.Requests[1].Document.Pages.Should().ContainSingle();
        launcher
            .Requests[1]
            .Document.Pages![0]
            .Should()
            .BeSameAs(launcher.Requests[0].Document.Pages![1], "the chosen tag is the one resent");
    }

    [Fact]
    public async Task PrintSingleLabelAsync_ShouldSendNothing_WhenThePageIsOutsideTheJob()
    {
        var launcher = new RecordingPrintPreviewLauncher();
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintSingleLabelAsync(9);

        launcher.Requests.Should().ContainSingle();
    }

    [Fact]
    public async Task RunAsync_ShouldKeepTheJobRepeatable_WhenItWasSent()
    {
        var control = PrintControlTestDoubles.CreateControl();

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.CanPrintAgain.Should().BeTrue();
        control.HasResult.Should().BeTrue();
    }

    [Fact]
    public async Task RunAsync_ShouldNotOfferARepeat_WhenTheJobWasNotSent()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Refused("Copies must be between 1 and 50.")),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.CanPrintAgain.Should().BeFalse();
    }
}
