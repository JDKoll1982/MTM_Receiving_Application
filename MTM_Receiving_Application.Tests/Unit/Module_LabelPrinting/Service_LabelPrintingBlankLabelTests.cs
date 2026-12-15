using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Service_LabelPrintingBlankLabelTests
{
    [Fact]
    public async Task PreviewBlankLabelsAsync_ShouldSendRequestedPagesAndReceivingSetup_WhenOperatorChoosesReceiving()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = CreateLauncher(seen);
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer", Copies = 2 },
            launcher: launcher
        );

        await harness.Service.PreviewBlankLabelsAsync("Receiving", 3, IntPtr.Zero);

        seen.Should().ContainSingle();
        seen[0].Document.Title.Should().Be("Blank Receiving Label");
        seen[0].Document.IsBlankLabel.Should().BeTrue();
        seen[0].Document.Pages.Should().HaveCount(3);
        seen[0].PrintTypeKey.Should().Be(PrintTypeCatalog.NormalLabelsKey);
        harness.Settings.Verify(settings => settings.GetAsync("Receiving"), Times.Once);
    }

    [Fact]
    public async Task PreviewBlankLabelsAsync_ShouldUseMiniSetup_WhenOperatorChoosesMiniReceiving()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = CreateLauncher(seen);
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" },
            launcher: launcher
        );

        await harness.Service.PreviewBlankLabelsAsync("Mini Receiving", 1, IntPtr.Zero);

        seen.Should().ContainSingle();
        seen[0].Document.Title.Should().Be("Blank Mini Receiving Label");
        seen[0].PrintTypeKey.Should().Be(PrintTypeCatalog.MiniLabelsKey);
        harness.Settings.Verify(settings => settings.GetAsync("ReceivingMini"), Times.Once);
    }

    [Fact]
    public async Task PreviewBlankLabelsAsync_ShouldUseReceivingSetup_WhenOperatorTypesFreeHandType()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = CreateLauncher(seen);
        var harness = LabelPrintingHarness.Create(
            new Model_PrintSetup { PrinterName = "Receiving Printer" },
            launcher: launcher
        );

        await harness.Service.PreviewBlankLabelsAsync("Loose Part", 2, IntPtr.Zero);

        seen.Should().ContainSingle();
        seen[0].Document.Title.Should().Be("Blank Loose Part Label");
        seen[0].PrintTypeKey.Should().Be(PrintTypeCatalog.NormalLabelsKey);
        harness.Settings.Verify(settings => settings.GetAsync("Receiving"), Times.Once);
    }

    private static Mock<IService_SharedPrintPreviewLauncher> CreateLauncher(
        List<Model_PrintPreviewRequest> seen
    )
    {
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Cancelled });
        return launcher;
    }
}
