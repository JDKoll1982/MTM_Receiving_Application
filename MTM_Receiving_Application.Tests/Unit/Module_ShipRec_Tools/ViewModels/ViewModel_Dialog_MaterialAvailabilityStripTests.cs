using System;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// The two material availability dialogs feed the one result strip the request they send, so an operator
/// can read the outcome beside the print they just asked for and send the same document again without the
/// board being re-queried (FR-057, FR-059).
/// </summary>
public sealed class ViewModel_Dialog_MaterialAvailabilityStripTests
{
    [Fact]
    public async Task Print_ShouldHandTheStripTheRequest_WhenTheIncomingDetailsDialogPrints()
    {
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        Model_PrintPreviewRequest? sent = null;

        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(request => sent = request)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var dialog = new ViewModel_Dialog_MaterialAvailabilityIncomingDetails(
            Card(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
        );

        await dialog.PrintCommand.ExecuteAsync(null);

        sent.Should().NotBeNull();
        dialog.PrintControl.HasResult.Should().BeTrue();
        dialog
            .PrintControl.PrintAgainVisibility.Should()
            .Be(
                Microsoft.UI.Xaml.Visibility.Visible,
                "the strip holds the request, so Print again is offered"
            );
    }

    [Fact]
    public async Task Print_ShouldHandTheStripTheRequest_WhenTheWorkOrderDetailsDialogPrints()
    {
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        Model_PrintPreviewRequest? sent = null;

        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(request => sent = request)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var dialog = new ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails(
            new Model_Tool_MaterialAvailabilityAssociatedPartRun
            {
                AssociatedPartNumber = "TEST-PART-1",
                AssociatedPartDescription = "TEST-DESCRIPTION",
            },
            new Model_Tool_MaterialAvailabilityFieldSettings(),
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            launcher.Object
        );

        await dialog.PrintCommand.ExecuteAsync(null);

        sent.Should().NotBeNull();
        dialog.PrintControl.HasResult.Should().BeTrue();
        dialog
            .PrintControl.PrintAgainVisibility.Should()
            .Be(
                Microsoft.UI.Xaml.Visibility.Visible,
                "the strip holds the request, so Print again is offered"
            );
    }

    private static Model_Tool_MaterialAvailabilityCard Card() =>
        new() { PartId = "TEST-PART-1", PartDescription = "TEST-DESCRIPTION" };
}
