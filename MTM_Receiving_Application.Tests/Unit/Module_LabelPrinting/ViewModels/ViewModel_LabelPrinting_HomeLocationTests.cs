using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.ViewModels;

public sealed class ViewModel_LabelPrinting_HomeLocationTests
{
    private static ViewModel_LabelPrinting_HomeLocation CreateViewModel(
        Mock<IService_LabelHomeLocation> service,
        Mock<IService_LabelPrinting>? printing = null
    ) =>
        new(
            service.Object,
            (printing ?? new Mock<IService_LabelPrinting>()).Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

    private static void SetupPart(
        Mock<IService_LabelHomeLocation> service,
        string partNumber,
        bool isNonInventoried,
        string storedHomeLocation = ""
    ) =>
        service
            .Setup(item =>
                item.ResolvePartAsync(partNumber, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_HomeLocationPartResolution(
                        partNumber,
                        isNonInventoried,
                        storedHomeLocation
                    )
                )
            );

    private static void SetupLocation(
        Mock<IService_LabelHomeLocation> service,
        string location,
        bool exists
    ) =>
        service
            .Setup(item =>
                item.ValidateLocationAsync(location, It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(new Model_RackLabelLocationRow(location, exists))
            );

    [Fact]
    public async Task AddOrUpdateAsync_ShouldAddAReadyRowAndSaveTheLocation_WhenANonInventoriedPartAndLocationAreEntered()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "MTM-40900", true);
        SetupLocation(service, "V-N0-19", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync(
                    "MTM-40900",
                    "V-N0-19",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "MTM-40900";
        viewModel.HomeLocation = "v-n0-19";

        await viewModel.AddOrUpdateAsync();

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.PartNumber.Should().Be("MTM-40900");
        row.Location.Should().Be("V-N0-19");
        row.Status.Should().Be(Enum_HomeLocationStatus.Ready);
        row.IsNonInventoried.Should().BeTrue();
        viewModel.CanPreview.Should().BeTrue();
        viewModel.SelectedRow.Should().Be(row);
        viewModel.IsEditingExisting.Should().BeTrue();
        viewModel.AddButtonText.Should().Be("Update");
        viewModel.Message.Should().BeEmpty();
        service.Verify(
            item =>
                item.SaveHomeLocationAsync(
                    "MTM-40900",
                    "V-N0-19",
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldUseTheStoredHomeLocation_WhenTheLocationBoxWasNotEdited()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true, "V-N0-19");
        SetupLocation(service, "V-N0-19", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync("K-1", "V-N0-19", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "K-1";

        await viewModel.AddOrUpdateAsync();

        viewModel.Rows.Should().ContainSingle(row => row.Location == "V-N0-19" && row.IsReady);
        viewModel.HomeLocation.Should().Be("V-N0-19");
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldSkipADuplicateWithAMessage_WhenTheSamePartIsAddedTwice()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true, "V-N0-19");
        SetupLocation(service, "V-N0-19", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync("K-1", "V-N0-19", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "K-1";
        await viewModel.AddOrUpdateAsync();
        viewModel.SelectedRow = null;

        await viewModel.AddOrUpdateAsync();

        viewModel.Rows.Should().HaveCount(1);
        viewModel.Message.Should().Contain("already in the list");
        service.Verify(
            item => item.ResolvePartAsync("K-1", It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldMarkTheRowNeedsLocation_WhenTheLocationIsBlank()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "MTM-40892-B", false);
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "MTM-40892-B";

        await viewModel.AddOrUpdateAsync();

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.Status.Should().Be(Enum_HomeLocationStatus.NeedsLocation);
        row.Location.Should().BeEmpty();
        row.StatusText.Should().Be("Needs location");
        row.IsNonInventoried.Should().BeFalse();
        viewModel.CanPreview.Should().BeFalse();
        service.Verify(
            item => item.ValidateLocationAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldMarkTheRowInvalidAndNotSave_WhenInforVisualDoesNotHaveTheLocation()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true);
        SetupLocation(service, "Z-Z9-99", false);
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "K-1";
        viewModel.HomeLocation = "z-z9-99";

        await viewModel.AddOrUpdateAsync();

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.Status.Should().Be(Enum_HomeLocationStatus.InvalidLocation);
        row.Location.Should().Be("Z-Z9-99");
        row.StatusText.Should().Be("Invalid location");
        viewModel.CanPreview.Should().BeFalse();
        viewModel.Message.Should().Contain("not found");
        service.Verify(
            item =>
                item.SaveHomeLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldRefuseAnUnknownPartAndAddNothing_WhenNeitherSourceHasIt()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        service
            .Setup(item => item.ResolvePartAsync("NOPE", It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_HomeLocationPartResolution>(
                    "Part 'NOPE' was not found in Infor Visual or the non-inventoried parts list, so it cannot be used."
                )
            );
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "NOPE";

        await viewModel.AddOrUpdateAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.Message.Should().Contain("was not found");
        viewModel.CanPreview.Should().BeFalse();
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldNotSaveTheLocation_WhenThePartComesFromInforVisual()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "MTM-40892-B", false);
        SetupLocation(service, "V-N0-19", true);
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "MTM-40892-B";
        viewModel.HomeLocation = "V-N0-19";

        await viewModel.AddOrUpdateAsync();

        viewModel.Rows.Should().ContainSingle(row => row.IsReady && !row.IsNonInventoried);
        viewModel.CanPreview.Should().BeTrue();
        service.Verify(
            item =>
                item.SaveHomeLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldApplyTheTypedLocationToEveryPastedPart_WhenSeveralAreSeparatedByCommas()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true);
        SetupPart(service, "MTM-40892-B", false);
        SetupLocation(service, "V-N0-19", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync("K-1", "V-N0-19", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "K-1, MTM-40892-B";
        viewModel.HomeLocation = "V-N0-19";

        await viewModel.AddOrUpdateAsync();

        viewModel.Rows.Should().HaveCount(2);
        viewModel.Rows.Should().OnlyContain(row => row.IsReady && row.Location == "V-N0-19");
        viewModel.CanPreview.Should().BeTrue();
        service.Verify(
            item =>
                item.SaveHomeLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public void ApplySuggestion_ShouldFillTheStoredLocation_WhenThePartHasOne()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelHomeLocation>());
        viewModel.PartNumberText = "K";
        viewModel.HomeLocation = "OLD-1";

        viewModel.ApplySuggestion(
            new Model_HomeLocationPartSuggestion("K 49 x 20 Skids", "Non-inventoried", true, "V-N0-19")
        );

        viewModel.PartNumberText.Should().Be("K 49 x 20 Skids");
        viewModel.HomeLocation.Should().Be("V-N0-19");
    }

    [Fact]
    public async Task AddOrUpdateAsync_ShouldUpdateTheSelectedRowAndSaveTheNewLocation_WhenTheLocationIsChanged()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true, "V-N0-19");
        SetupLocation(service, "V-N0-19", true);
        SetupLocation(service, "A-14-B2", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync("K-1", "V-N0-19", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        service
            .Setup(item =>
                item.SaveHomeLocationAsync("K-1", "A-14-B2", It.IsAny<CancellationToken>())
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var viewModel = CreateViewModel(service);
        viewModel.PartNumberText = "K-1";
        await viewModel.AddOrUpdateAsync();
        viewModel.HomeLocation = "a-14-b2";

        await viewModel.AddOrUpdateAsync();

        var row = viewModel.Rows.Should().ContainSingle().Subject;
        row.Location.Should().Be("A-14-B2");
        row.Status.Should().Be(Enum_HomeLocationStatus.Ready);
        viewModel.SelectedRow.Should().Be(row);
        service.Verify(
            item =>
                item.SaveHomeLocationAsync(
                    "K-1",
                    "A-14-B2",
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public async Task PreviewAsync_ShouldSendEveryReadyRowToThePreview_WhenAllRowsAreReady()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        SetupPart(service, "K-1", true, "V-N0-19");
        SetupPart(service, "MTM-40900", true, "V-N1-04");
        SetupLocation(service, "V-N0-19", true);
        SetupLocation(service, "V-N1-04", true);
        service
            .Setup(item =>
                item.SaveHomeLocationAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        var printing = new Mock<IService_LabelPrinting>();
        printing
            .Setup(item =>
                item.PreviewHomeLocationLabelsAsync(
                    It.IsAny<IReadOnlyList<Model_HomeLocationContent>>(),
                    It.IsAny<IntPtr>(),
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });
        var viewModel = CreateViewModel(service, printing);
        viewModel.PartNumberText = "K-1, MTM-40900";
        await viewModel.AddOrUpdateAsync();

        await viewModel.PreviewAsync();

        printing.Verify(
            item =>
                item.PreviewHomeLocationLabelsAsync(
                    It.Is<IReadOnlyList<Model_HomeLocationContent>>(labels =>
                        labels.Count == 2
                        && labels[0] == new Model_HomeLocationContent("K-1", "V-N0-19")
                        && labels[1] == new Model_HomeLocationContent("MTM-40900", "V-N1-04")
                    ),
                    IntPtr.Zero,
                    It.IsAny<CancellationToken>()
                ),
            Times.Once
        );
    }

    [Fact]
    public void Clear_ShouldResetEveryFieldAndRow_WhenCalled()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelHomeLocation>());
        viewModel.PartNumberText = "K-1";
        viewModel.HomeLocation = "V-N0-19";
        viewModel.Message = "something";

        viewModel.Clear();

        viewModel.PartNumberText.Should().BeEmpty();
        viewModel.HomeLocation.Should().BeEmpty();
        viewModel.Rows.Should().BeEmpty();
        viewModel.SelectedRow.Should().BeNull();
        viewModel.Message.Should().BeEmpty();
        viewModel.IsEditingExisting.Should().BeFalse();
        viewModel.AddButtonText.Should().Be("Add to List");
    }

    [Fact]
    public void ClearList_ShouldRemoveEveryRowAndKeepTheTypedInputs_WhenTheListHasRows()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelHomeLocation>());
        viewModel.PartNumberText = "K-1";
        viewModel.HomeLocation = "V-N0-19";
        viewModel.Rows = new ObservableCollection<Model_HomeLocationLabelRow>
        {
            new("K-1", "V-N0-19", Enum_HomeLocationStatus.Ready, true),
        };
        viewModel.SelectedRow = viewModel.Rows[0];
        viewModel.IsEditingExisting = true;
        viewModel.Message = "old";

        viewModel.ClearList();

        viewModel.Rows.Should().BeEmpty();
        viewModel.SelectedRow.Should().BeNull();
        viewModel.Message.Should().BeEmpty();
        viewModel.IsEditingExisting.Should().BeFalse();
        viewModel.CanPreview.Should().BeFalse();
        viewModel.PartNumberText.Should().Be("K-1");
        viewModel.HomeLocation.Should().Be("V-N0-19");
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldAddTheReturnedPartsAndSelectTheFirstOne_WhenTheRangeMatches()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        service
            .Setup(item =>
                item.GetPartsInRangeAsync(
                    "V-N0-01",
                    "V-N0-03",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_HomeLocationLabelRow>>(
                    new List<Model_HomeLocationLabelRow>
                    {
                        new("K-1", "V-N0-01", Enum_HomeLocationStatus.Ready, true),
                        new("K-2", "V-N0-03", Enum_HomeLocationStatus.Ready, true),
                    }
                )
            );
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "v-n0-1";
        viewModel.StopLocation = "v-n0-3";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Should().HaveCount(2);
        viewModel.Rows[0].PartNumber.Should().Be("K-1");
        viewModel.SelectedRow.Should().Be(viewModel.Rows[0]);
        viewModel.StartLocation.Should().Be("V-N0-01");
        viewModel.StopLocation.Should().Be("V-N0-03");
        viewModel.CanPreview.Should().BeTrue();
        viewModel.Message.Should().BeEmpty();
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldSkipTheReturnedPart_WhenItIsAlreadyInTheList()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        service
            .Setup(item =>
                item.GetPartsInRangeAsync(
                    "V-N0-01",
                    "V-N0-03",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_HomeLocationLabelRow>>(
                    new List<Model_HomeLocationLabelRow>
                    {
                        new("K-1", "V-N0-01", Enum_HomeLocationStatus.Ready, true),
                        new("K-2", "V-N0-03", Enum_HomeLocationStatus.Ready, true),
                    }
                )
            );
        var viewModel = CreateViewModel(service);
        viewModel.Rows = new ObservableCollection<Model_HomeLocationLabelRow>
        {
            new("K-1", "V-N0-01", Enum_HomeLocationStatus.Ready, true),
        };
        viewModel.StartLocation = "V-N0-01";
        viewModel.StopLocation = "V-N0-03";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Select(row => row.PartNumber).Should().Equal("K-1", "K-2");
        viewModel.SelectedRow.Should().Be(viewModel.Rows[1]);
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowNoMatchesMessage_WhenTheServiceReturnsNoRows()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        service
            .Setup(item =>
                item.GetPartsInRangeAsync(
                    "V-N0-01",
                    "V-N0-10",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_HomeLocationLabelRow>>(
                    (Model_HomeLocationLabelRow[])[]
                )
            );
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "V-N0-01";
        viewModel.StopLocation = "V-N0-10";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Should().BeEmpty();
        viewModel.Message.Should().Contain("No receiving app home locations were found");
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowMessageAndKeepTheRows_WhenAReturnedLocationIsNotInInforVisual()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        service
            .Setup(item =>
                item.GetPartsInRangeAsync(
                    "V-N0-01",
                    "V-N0-02",
                    It.IsAny<CancellationToken>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success<IReadOnlyList<Model_HomeLocationLabelRow>>(
                    new List<Model_HomeLocationLabelRow>
                    {
                        new("K-1", "V-N0-01", Enum_HomeLocationStatus.InvalidLocation, true),
                    }
                )
            );
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "V-N0-01";
        viewModel.StopLocation = "V-N0-02";

        await viewModel.ShowByRangeAsync();

        viewModel.Rows.Should().ContainSingle(row => row.Status == Enum_HomeLocationStatus.InvalidLocation);
        viewModel.Message.Should().Contain("V-N0-01");
        viewModel.CanPreview.Should().BeFalse();
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowMessageWithoutCallingTheService_WhenABoundIsMissing()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = string.Empty;
        viewModel.StopLocation = "V-N0-10";

        await viewModel.ShowByRangeAsync();

        viewModel.Message.Should().Contain("Enter both");
        service.Verify(
            item =>
                item.GetPartsInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldFlagTheStartField_WhenTheStartDoesNotEndInANumber()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "V-N0-XX";
        viewModel.StopLocation = "V-N0-10";

        await viewModel.ShowByRangeAsync();

        viewModel.HasStartLocationError.Should().BeTrue();
        viewModel.StartLocationError.Should().Contain("1–2 digit number");
        service.Verify(
            item =>
                item.GetPartsInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ShowByRangeAsync_ShouldShowMessageWithoutCallingTheService_WhenStartAndStopHaveDifferentPrefixes()
    {
        var service = new Mock<IService_LabelHomeLocation>();
        var viewModel = CreateViewModel(service);
        viewModel.StartLocation = "V-N0-01";
        viewModel.StopLocation = "V-N1-10";

        await viewModel.ShowByRangeAsync();

        viewModel.Message.Should().Contain("same rack");
        service.Verify(
            item =>
                item.GetPartsInRangeAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()
                ),
            Times.Never
        );
    }

    [Fact]
    public void NormalizeStartLocation_ShouldPadAndUppercaseTheStart_WhenItIsTypedInLowercase()
    {
        var viewModel = CreateViewModel(new Mock<IService_LabelHomeLocation>());
        viewModel.StartLocation = "v-n0-1";

        viewModel.NormalizeStartLocation();

        viewModel.StartLocation.Should().Be("V-N0-01");
        viewModel.HasStartLocationError.Should().BeFalse();
    }
}
