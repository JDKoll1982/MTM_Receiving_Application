using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// A saved setup that no longer applies refuses the job with the failing setting named, keeps the saved
/// values as a recoverable backup, and never chooses another printer on the operator's behalf
/// (FR-062, FR-063, SC-015).
/// </summary>
public sealed class Service_LabelPrintingSetupRefusalTests
{
    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldNameThePrinterAndSendNothing_WhenTheSavedPrinterIsGone()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "MTM No Such Printer 0001", Copies = 2 },
            capabilities: mock =>
                mock
                    .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
                    .Returns(new Model_PrintResolution(false, (string[])["printer"]))
        );

        var result = await harness.Service.PrintReceivingLabelsAsync(
            (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()]
        );

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Refused);
        result.Message.Should().Contain("printer");
        result.Message.Should().Contain("MTM No Such Printer 0001");
        harness.WasSent.Should().BeFalse("nothing was sent");
        harness.AppliedSetup.Should().BeNull("a setup that does not apply is never applied in part");
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldKeepTheSavedValues_WhenTheSetupDoesNotApply()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup
            {
                PrinterName = "Receiving Printer",
                FavoriteSettingName = "Missing Favorite",
            },
            capabilities: mock =>
                mock
                    .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
                    .Returns(new Model_PrintResolution(false, (string[])["favorite setting"]))
        );

        await harness.Service.PrintReceivingLabelsAsync((MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()]);

        harness
            .Settings.Verify(
                settings => settings.SaveAsync(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()),
                Times.Never,
                "the saved values stay exactly as they were, so the operator can repair them"
            );
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldNeverChooseAnotherPrinter_WhenTheSavedOneIsGone()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "MTM No Such Printer 0001" },
            capabilities: mock =>
                mock
                    .Setup(service => service.Resolve(It.IsAny<string>(), It.IsAny<Model_PrintSetup>()))
                    .Returns(new Model_PrintResolution(false, (string[])["printer"]))
        );

        var result = await harness.Service.PrintReceivingLabelsAsync(
            (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()]
        );

        result.PrinterName.Should().Be("MTM No Such Printer 0001");
        harness.Capabilities.Verify(
            service => service.GetDefaultPrinter(),
            Times.Never,
            "no other printer is ever chosen on the operator's behalf"
        );
    }
}
