using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;

/// <summary>
/// The one result strip, as an operator can reach it: the sentence, `Print again`, `Details` and the
/// single-label replacement. The methods behind them were already covered; what this pins is that they are
/// offered, offered at the right moment, and that the detail behind `Details` is the job's own message
/// (FR-011, FR-057, FR-072, US9/AC2, US9/AC3).
/// </summary>
public sealed class ViewModel_Shared_PrintControlStripTests
{
    [Fact]
    public void Strip_ShouldOfferNoRepeatOrDetails_WhenNoJobHasRun()
    {
        var control = PrintControlTestDoubles.CreateControl();

        control.HasResult.Should().BeFalse();
        control.CanPrintAgain.Should().BeFalse();
        control.PrintAgainVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
        control.CanShowDetails.Should().BeFalse();
        control.DetailsButtonVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
        control.CanReplaceSingleLabel.Should().BeFalse();
        control
            .ReplaceSingleLabelVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Collapsed);
    }

    [Fact]
    public async Task Strip_ShouldOfferTheRepeatAndTheDetail_WhenAJobWasSent()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = request => Task.FromResult(PrintControlTestDoubles.Sent(3)),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.HasResult.Should().BeTrue();
        control.CanPrintAgain.Should().BeTrue();
        control.PrintAgainVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Visible);
        control.CanShowDetails.Should().BeTrue();
        control.DetailsButtonVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Visible);
        control.DetailsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
    }

    [Fact]
    public async Task Strip_ShouldOfferNoRepeat_WhenTheJobWasRefused()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Refused("No printer installed.")),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.CanPrintAgain.Should().BeFalse("a job that never went out cannot be repeated");
        control.PrintAgainVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
        control.CanShowDetails.Should().BeTrue("the refusal is exactly what Details is for");
    }

    [Fact]
    public async Task Strip_ShouldOfferTheTwoAnswers_WhenTheSavedSetupNoLongerApplies()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ =>
                Task.FromResult(
                    new Model_PrintJobResult
                    {
                        JobId = "job-test",
                        Outcome = Enum_PrintJobOutcome.Refused,
                        PrinterName = "Receiving Printer",
                        RecommendsReconfigure = true,
                        Message =
                            "The saved setup no longer applies to 'Receiving Printer'. Choose Reconfigure or Use printer defaults.",
                    }
                ),
        };
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.ApplyDefaultsAsync(It.IsAny<string>()))
            .ReturnsAsync(Model_Dao_Result_Factory.Success());

        var control = PrintControlTestDoubles.CreateControl(
            launcher: launcher,
            settings: settings.Object
        );

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control
            .ReconfigureVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible, "the refusal sentence names both answers (FR-062)");

        await control.UsePrinterDefaultsAsync();

        settings.Verify(store => store.ApplyDefaultsAsync(PrintTypeCatalog.NormalLabelsKey), Times.Once);
        control.ResultText.Should().Contain("printer defaults");
    }

    [Fact]
    public async Task Strip_ShouldOfferNoReconfigure_WhenTheRefusalIsAboutTheDocument()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ =>
                Task.FromResult(PrintControlTestDoubles.Refused("Receiving tag 1 has no part number.")),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control
            .ReconfigureVisibility.Should()
            .Be(
                Microsoft.UI.Xaml.Visibility.Collapsed,
                "a document rule cannot be fixed by reconfiguring the printer"
            );
    }

    [Fact]
    public async Task Details_ShouldShowTheJobsOwnMessage_WhenTheOperatorOpensThem()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ =>
                Task.FromResult(
                    PrintControlTestDoubles.Refused("The saved tray 'Tray 2' is not on this printer.")
                ),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.DetailsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);

        control.ToggleDetailsCommand.Execute(null);

        control.DetailsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Visible);
        control
            .DetailsText.Should()
            .Be("The saved tray 'Tray 2' is not on this printer.");
    }

    [Fact]
    public async Task Details_ShouldCloseAgain_WhenTheOperatorTogglesThemTwice()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Sent(1)),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        control.ToggleDetailsCommand.Execute(null);
        control.ToggleDetailsCommand.Execute(null);

        control.DetailsVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Collapsed);
    }

    [Fact]
    public async Task Strip_ShouldOfferTheSingleLabelReplacement_WhenTheJobHeldMoreThanOnePage()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Sent(3)),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.CanReplaceSingleLabel.Should().BeTrue();
        control
            .ReplaceSingleLabelVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
    }

    [Fact]
    public async Task Strip_ShouldOfferNoReplacement_WhenTheJobHeldOnePage()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Sent(1)),
        };
        var control = PrintControlTestDoubles.CreateControl(
            launcher: launcher,
            buildRequest: () => PrintControlTestDoubles.Request(1)
        );

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.CanReplaceSingleLabel.Should().BeFalse("there is no second label to replace");
    }

    [Fact]
    public async Task ReplaceSingleLabelCommand_ShouldSendExactlyOnePage_WhenTheNumberIsTyped()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Sent(3)),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        control.SingleLabelNumber = 2;
        control.ReplaceSingleLabelCommand.Execute(null);
        await Task.Delay(25);

        launcher.Requests.Should().HaveCount(2);
        launcher.Requests[1].Document.Pages.Should().ContainSingle();
        launcher
            .Requests[1]
            .Document.Pages![0]
            .Should()
            .BeSameAs(
                launcher.Requests[0].Document.Pages![1],
                "the number the operator typed chooses that page of the retained job"
            );
    }

    [Fact]
    public async Task PrintAgainCommand_ShouldSendTheRetainedJob_WhenTheOperatorRepeats()
    {
        var launcher = new RecordingPrintPreviewLauncher
        {
            Handler = _ => Task.FromResult(PrintControlTestDoubles.Sent(3)),
        };
        var control = PrintControlTestDoubles.CreateControl(launcher: launcher);

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintAgainAsync();

        launcher.Requests.Should().HaveCount(2);
        launcher.Requests[1].Document.Should().BeSameAs(launcher.Requests[0].Document);
    }
}
