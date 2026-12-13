using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

/// <summary>
/// A cancelled job reports cancelled and never sent, and no page reaches the spooler once the token has
/// fired (FR-069).
/// </summary>
public sealed class Service_LabelPrintingCancellationTests
{
    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldReportCancelled_WhenTheTokenIsAlreadyCancelled()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" }
        );

        var result = await harness.Service.PrintReceivingLabelsAsync(
            (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()],
            cancellationToken: new CancellationToken(canceled: true)
        );

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Cancelled);
        result.Outcome.Should().NotBe(Enum_PrintJobOutcome.Sent);
        result.Message.Should().Contain("cancelled");
        result.SentAt.Should().BeNull();
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldHandNoPageToTheSpooler_WhenTheTokenIsAlreadyCancelled()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" }
        );

        await harness.Service.PrintReceivingLabelsAsync(
            (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()],
            cancellationToken: new CancellationToken(canceled: true)
        );

        harness.WasSent.Should().BeFalse("a cancelled job spools nothing");
    }

    [Fact]
    public async Task PrintReceivingLabelsAsync_ShouldStillSend_WhenTheTokenIsNotCancelled()
    {
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" }
        );

        var result = await harness.Service.PrintReceivingLabelsAsync(
            (MTM_Receiving_Application.Module_LabelPrinting.Models.Model_ReceivingLabelContent[])[Service_LabelPrintingTests.SampleTag()],
            cancellationToken: CancellationToken.None
        );

        result.Outcome.Should().Be(Enum_PrintJobOutcome.Sent);
        harness.WasSent.Should().BeTrue();
    }
}
