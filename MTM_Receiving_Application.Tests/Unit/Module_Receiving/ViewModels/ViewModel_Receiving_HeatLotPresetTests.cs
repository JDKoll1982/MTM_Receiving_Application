using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.ViewModels;

/// <summary>
/// The preset fillers on the Enter Heat &amp; Lot page. The list used to be five names compiled into the
/// page, so an operator who needed a sixth had no way to add it; the names are now one site-wide
/// setting the page reads on entry and writes when a name is added.
/// </summary>
public sealed class ViewModel_Receiving_HeatLotPresetTests
{
    private const string PresetKey = ReceivingSettingsKeys.UiText.HeatLotPresetFillers;

    private const string DefaultPresets =
        "[\"Refer to Vendor Tag\",\"N/A\",\"Old Coil\",\"Old Flatstock\",\"Old Product\"]";

    [Fact]
    public async Task AddHeatLotPresetAsync_ShouldStoreTheNameSiteWide_WhenTheNameIsNew()
    {
        var values = new Dictionary<string, string> { [PresetKey] = DefaultPresets };
        var settings = CreateSettings(values);
        var viewModel = CreateViewModel(settings.Object);

        viewModel.SelectedHeatLotPresetFiller = "Verified On Scale";

        await viewModel.AddHeatLotPresetCommand.ExecuteAsync(null);

        values[PresetKey]
            .Should()
            .Be(
                "[\"Refer to Vendor Tag\",\"N/A\",\"Old Coil\",\"Old Flatstock\",\"Old Product\",\"Verified On Scale\"]"
            );

        viewModel
            .HeatLotPresetFillers.Should()
            .Contain("Verified On Scale")
            .And.HaveCount(6, "the stored list is what the page shows");
        viewModel.SelectedHeatLotPresetFiller.Should().Be("Verified On Scale");
    }

    [Fact]
    public async Task AddHeatLotPresetAsync_ShouldSaveWithoutAUserScope_WhenTheNameIsNew()
    {
        var values = new Dictionary<string, string> { [PresetKey] = DefaultPresets };
        var savedForUsers = new List<int?>();
        var settings = CreateSettings(values);
        settings
            .Setup(service =>
                service.SaveStringAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Returns(
                (string key, string value, int? userId) =>
                {
                    savedForUsers.Add(userId);
                    values[key] = value;
                    return Task.CompletedTask;
                }
            );

        var viewModel = CreateViewModel(settings.Object);
        viewModel.SelectedHeatLotPresetFiller = "Verified On Scale";

        await viewModel.AddHeatLotPresetCommand.ExecuteAsync(null);

        savedForUsers.Should().ContainSingle().Which.Should().BeNull();
    }

    [Fact]
    public async Task AddHeatLotPresetAsync_ShouldKeepTheStoredSpelling_WhenTheNameIsAlreadyAPreset()
    {
        var values = new Dictionary<string, string> { [PresetKey] = DefaultPresets };
        var settings = CreateSettings(values);
        var viewModel = CreateViewModel(settings.Object);

        viewModel.SelectedHeatLotPresetFiller = "old coil";

        await viewModel.AddHeatLotPresetCommand.ExecuteAsync(null);

        values[PresetKey].Should().Be(DefaultPresets, "a second copy is never stored");
        viewModel.HeatLotPresetFillers.Should().HaveCount(5);
        viewModel.SelectedHeatLotPresetFiller.Should().Be("Old Coil");
    }

    [Fact]
    public async Task OnNavigatedToAsync_ShouldOfferTheStoredPresets_WhenThePageIsEntered()
    {
        var values = new Dictionary<string, string>
        {
            [PresetKey] = "[\"Refer to Vendor Tag\",\"Scale Ticket\"]",
        };

        // Built with one list, then the stored list changes: entering the page is what has to pick it up.
        var viewModel = CreateViewModel(CreateSettings(values).Object);
        values[PresetKey] = "[\"Refer to Vendor Tag\",\"Scale Ticket\",\"Checked By QA\"]";

        await viewModel.OnNavigatedToAsync();

        viewModel
            .HeatLotPresetFillers.Should()
            .Equal("Refer to Vendor Tag", "Scale Ticket", "Checked By QA");
        viewModel.SelectedHeatLotPresetFiller.Should().Be("Refer to Vendor Tag");
    }

    [Fact]
    public async Task AddHeatLotPresetAsync_ShouldChangeNothing_WhenTheBoxIsEmpty()
    {
        var values = new Dictionary<string, string> { [PresetKey] = DefaultPresets };
        var settings = CreateSettings(values);
        var viewModel = CreateViewModel(settings.Object);

        viewModel.SelectedHeatLotPresetFiller = "   ";

        await viewModel.AddHeatLotPresetCommand.ExecuteAsync(null);

        values[PresetKey].Should().Be(DefaultPresets);
        settings.Verify(
            service =>
                service.SaveStringAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                ),
            Times.Never
        );
    }

    [Fact]
    public async Task ApplyHeatLotPreset_ShouldPreserveCustomPresetCasing_WhenCustomPresetComesFromSettings()
    {
        var values = new Dictionary<string, string>
        {
            [PresetKey] = "[\"Customer Supplied Material\"]",
        };
        var viewModel = CreateViewModel(CreateSettings(values).Object);
        await viewModel.OnNavigatedToAsync();

        var first = new Model_ReceivingLoad();
        var second = new Model_ReceivingLoad();
        viewModel.Loads = new ObservableCollection<Model_ReceivingLoad> { first, second };
        viewModel.SelectedHeatLotPresetFiller = "Customer Supplied Material";

        viewModel.ApplyHeatLotPresetCommand.Execute(null);

        first.HeatLotNumber.Should().Be("Customer Supplied Material");
        second.HeatLotNumber.Should().Be("Customer Supplied Material");
    }

    [Fact]
    public void Deserialize_ShouldFallBackToTheHardWiredNames_WhenTheStoredValueIsNotAList()
    {
        var values = new Dictionary<string, string> { [PresetKey] = "not a list" };
        var viewModel = CreateViewModel(CreateSettings(values).Object);

        viewModel
            .HeatLotPresetFillers.Should()
            .Equal(
                "Refer to Vendor Tag",
                "N/A",
                "Old Coil",
                "Old Flatstock",
                "Old Product"
            );
    }

    private static Mock<IService_ReceivingSettings> CreateSettings(
        Dictionary<string, string> values
    )
    {
        var settings = new Mock<IService_ReceivingSettings>();

        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) => values.TryGetValue(key, out var value) ? value : string.Empty
            );

        settings
            .Setup(service =>
                service.SaveStringAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Returns(
                (string key, string value, int? _) =>
                {
                    values[key] = value;
                    return Task.CompletedTask;
                }
            );

        return settings;
    }

    private static ViewModel_Receiving_HeatLot CreateViewModel(IService_ReceivingSettings settings) =>
        new(
            new Mock<IService_ReceivingWorkflow>().Object,
            new Mock<IService_ReceivingValidation>().Object,
            new Mock<IService_Help>().Object,
            settings,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object,
            new Mock<IService_MySQL_ReceivingVendorVariable>().Object
        );
}
