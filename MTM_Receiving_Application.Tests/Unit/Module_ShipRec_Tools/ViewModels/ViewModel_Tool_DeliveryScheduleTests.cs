using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

public sealed class ViewModel_Tool_DeliveryScheduleTests
{
    [Fact]
    public async Task PrintControl_ShouldRunThePagesPrint_WhenItsOwnActionIsPressed()
    {
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        var printed = 0;

        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback(() => printed++)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_DeliveryScheduleLine>
                    {
                        new() { PoNumber = "PO-064008", VendorName = "Basic Metals" },
                    }
                )
            );

        var viewModel = CreateViewModel(serviceMock, launcher);
        await viewModel.SearchCommand.ExecuteAsync(null);

        await viewModel.PrintControl.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

        printed.Should().Be(1, "the control's own action is the page's print, not an inert button");
        viewModel.PrintControl.ResultText.Should().NotBeNullOrWhiteSpace();
    }

    private static ViewModel_Tool_DeliverySchedule CreateViewModel(
        Mock<IService_Tool_DeliverySchedule> serviceMock,
        Mock<IService_SharedPrintPreviewLauncher>? printPreviewLauncher = null,
        IService_SearchTokenService? searchTokens = null
    ) =>
        new(
            serviceMock.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            (printPreviewLauncher ?? new Mock<IService_SharedPrintPreviewLauncher>()).Object,
            searchTokens
        );

    [Fact]
    public async Task SearchAsync_ShouldIntersectRows_WhenQuickSearchContainsSeveralTerms()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        var capturedTerms = new List<string>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .Callback<Model_InforVisualDeliveryScheduleFilter>(filter =>
                capturedTerms.Add(filter.PartSearch)
            )
            .ReturnsAsync(
                (Model_InforVisualDeliveryScheduleFilter filter) =>
                    Model_Dao_Result_Factory.Success(
                        new List<Model_Tool_DeliveryScheduleLine>
                        {
                            new() { PoNumber = "A", VendorName = "Dalco", PartNumber = "X" },
                            new() { PoNumber = "B", VendorName = "Dalco", PartNumber = "MMC" },
                            new() { PoNumber = "C", VendorName = "Other", PartNumber = "MMC" },
                        }.Where(row => row.PartNumber == filter.PartSearch
                            || row.VendorName == filter.PartSearch)
                            .ToList()
                    )
            );
        var viewModel = CreateViewModel(serviceMock);
        viewModel.QuickSearch = "Dalco|MMC";

        await viewModel.SearchCommand.ExecuteAsync(null);

        capturedTerms.Should().Equal("Dalco", "MMC");
        viewModel.Rows.Select(row => row.PoNumber).Should().Equal("B");
    }

    [Fact]
    public async Task SearchAsync_ShouldPopulateRows_OnSuccess()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_DeliveryScheduleLine>
                    {
                        new() { PoNumber = "PO-064008", VendorName = "Basic Metals" },
                    }
                )
            );
        var viewModel = CreateViewModel(serviceMock);

        await viewModel.SearchCommand.ExecuteAsync(null);

        viewModel.Rows.Should().ContainSingle().Which.PoNumber.Should().Be("PO-064008");
        viewModel.IsEmpty.Should().BeFalse();
        viewModel.ResultCountText.Should().Be("Found 1 receiving line.");
    }

    [Fact]
    public async Task SearchAsync_ShouldMapQuickSearch_ToAllSearchTerms()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        Model_InforVisualDeliveryScheduleFilter? captured = null;
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .Callback<Model_InforVisualDeliveryScheduleFilter>(f => captured = f)
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_Tool_DeliveryScheduleLine>>([])
            );
        var viewModel = CreateViewModel(serviceMock);
        viewModel.QuickSearch = "MMC";

        await viewModel.SearchCommand.ExecuteAsync(null);

        captured.Should().NotBeNull();
        captured!.PartSearch.Should().Be("MMC");
        captured.PoSearch.Should().Be("MMC");
        captured.SupplierSearch.Should().Be("MMC");
        captured.CarrierSearch.Should().Be("MMC");
        captured.SearchAll.Should().BeTrue();
        captured.ScopeUninventoried.Should().BeTrue();
    }

    [Fact]
    public async Task SearchAsync_ShouldMapScopeFlags_ToFilter()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        Model_InforVisualDeliveryScheduleFilter? captured = null;
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .Callback<Model_InforVisualDeliveryScheduleFilter>(f => captured = f)
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_Tool_DeliveryScheduleLine>>([])
            );
        var viewModel = CreateViewModel(serviceMock);
        viewModel.ScopeParts = false;
        viewModel.ScopeCoils = true;
        viewModel.ScopeFlat = false;
        viewModel.ScopeOutside = false;
        viewModel.ScopeUninventoried = false;

        await viewModel.SearchCommand.ExecuteAsync(null);

        captured.Should().NotBeNull();
        captured!.ScopeParts.Should().BeFalse();
        captured.ScopeCoils.Should().BeTrue();
        captured.ScopeFlat.Should().BeFalse();
        captured.ScopeOutside.Should().BeFalse();
        captured.ScopeUninventoried.Should().BeFalse();
    }

    [Fact]
    public async Task SearchAsync_ShouldMapNearFilledFilter_WhenTheFilterIsPartlyFilled()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        Model_InforVisualDeliveryScheduleFilter? captured = null;
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .Callback<Model_InforVisualDeliveryScheduleFilter>(f => captured = f)
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_Tool_DeliveryScheduleLine>>([])
            );
        var viewModel = CreateViewModel(serviceMock);
        viewModel.ShowNearFilled = true;
        viewModel.NearFillPctText = "85";

        await viewModel.SearchCommand.ExecuteAsync(null);

        captured.Should().NotBeNull();
        captured!.ShowNearFilled.Should().BeTrue();
        captured.NearFillPct.Should().Be(85);
    }

    [Fact]
    public void NearFillPctValue_ShouldClamp_ToValidRange()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        var viewModel = CreateViewModel(serviceMock);

        viewModel.NearFillPctValue.Should().Be(90);

        viewModel.NearFillPctText = "0";
        viewModel.NearFillPctValue.Should().Be(1);

        viewModel.NearFillPctText = "150";
        viewModel.NearFillPctValue.Should().Be(99);

        viewModel.NearFillPctText = "abc";
        viewModel.NearFillPctValue.Should().Be(90);
    }

    [Fact]
    public async Task SearchAsync_ShouldUseIndividualSearchTerms_WhenQuickSearchEmpty()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        Model_InforVisualDeliveryScheduleFilter? captured = null;
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .Callback<Model_InforVisualDeliveryScheduleFilter>(f => captured = f)
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<List<Model_Tool_DeliveryScheduleLine>>([])
            );
        var viewModel = CreateViewModel(serviceMock);
        viewModel.PartSearch = "MMC0000";
        viewModel.PoSearch = "PO-07";
        viewModel.SearchAll = false;

        await viewModel.SearchCommand.ExecuteAsync(null);

        captured.Should().NotBeNull();
        captured!.PartSearch.Should().Be("MMC0000");
        captured.PoSearch.Should().Be("PO-07");
        captured.SupplierSearch.Should().BeEmpty();
        captured.CarrierSearch.Should().BeEmpty();
        captured.SearchAll.Should().BeFalse();
    }

    [Fact]
    public async Task SearchAsync_ShouldClearRows_OnFailure()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<List<Model_Tool_DeliveryScheduleLine>>("boom")
            );
        var viewModel = CreateViewModel(serviceMock);

        await viewModel.SearchCommand.ExecuteAsync(null);

        viewModel.Rows.Should().BeEmpty();
        viewModel.IsEmpty.Should().BeTrue();
    }

    [Fact]
    public async Task PrintAsync_ShouldHandATableDocumentToTheLauncher_WhenRowsExist()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_DeliveryScheduleLine>
                    {
                        new() { PoNumber = "PO-064008", VendorName = "Basic Metals", PartNumber = "MMC0000367" },
                    }
                )
            );

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(serviceMock, launcher);
        await viewModel.SearchCommand.ExecuteAsync(null);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);

        // The strip holds the request it sent, so Print again re-sends this document rather than
        // running the search again (FR-057, FR-059).
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel
            .PrintControl.PrintAgainVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);

        var table = seen[0].Document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);
        table.Columns!.Should().HaveCount(13, "the schedule is a thirteen-column table");
        table.Columns!.Select(column => column.Header).Should().Contain("PO Number");
        table.Rows!.SelectMany(row => row).Should().Contain("PO-064008").And.Contain("MMC0000367");
    }

    [Fact]
    public async Task PrintAsync_ShouldAskForLandscape_WhenTheScheduleCannotHoldItsColumnsInPortrait()
    {
        var serviceMock = new Mock<IService_Tool_DeliverySchedule>();
        serviceMock
            .Setup(service => service.SearchAsync(It.IsAny<Model_InforVisualDeliveryScheduleFilter>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new List<Model_Tool_DeliveryScheduleLine>
                    {
                        new() { PoNumber = "PO-064008", VendorName = "Basic Metals", PartNumber = "MMC0000367" },
                    }
                )
            );

        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(serviceMock, launcher);
        await viewModel.SearchCommand.ExecuteAsync(null);
        await viewModel.PrintCommand.ExecuteAsync(null);

        seen[0]
            .Document.PreferLandscape.Should()
            .BeTrue("thirteen columns trim their values in portrait, so this report reads best sideways");
    }

    [Fact]
    public async Task PrintAsync_ShouldSendNothing_WhenNoRows()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = CreateViewModel(new Mock<IService_Tool_DeliverySchedule>(), launcher);

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().BeEmpty("there is nothing to print until a search has run");
    }
}