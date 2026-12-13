using System;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.Services;

public sealed class Service_ShipRecToolsSettingsTests
{
    [Fact]
    public async Task GetMaterialAvailabilityFieldSettingsAsync_ShouldFallBackToTheCatalogDefaults_WhenNoSettingIsStored()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not stored yet")
            );

        var service = new Service_ShipRecToolsSettings(
            settings.Object,
            new Mock<IService_UserSessionManager>().Object
        );

        var fieldSettings = await service.GetMaterialAvailabilityFieldSettingsAsync();

        fieldSettings
            .UiVisibleFieldIds.Should()
            .BeEquivalentTo(MaterialAvailabilityWorkOrderFieldCatalog.GetDefaultUiVisibleIds());
        fieldSettings
            .PrintVisibleFieldIds.Should()
            .BeEquivalentTo(MaterialAvailabilityWorkOrderFieldCatalog.GetDefaultPrintVisibleIds());
        fieldSettings.IsShowAllChipEnabled.Should().BeTrue("the show-all chip is on until it is turned off");
    }

    [Fact]
    public void Constructor_ShouldRejectAMissingSettingsStore_WhenTheServiceIsBuilt()
    {
        var act = () =>
            new Service_ShipRecToolsSettings(
                settings: null!,
                new Mock<IService_UserSessionManager>().Object
            );

        act.Should().Throw<ArgumentNullException>().WithParameterName("settings");
    }

    [Fact]
    public void Constructor_ShouldRejectAMissingSessionManager_WhenTheServiceIsBuilt()
    {
        var act = () =>
            new Service_ShipRecToolsSettings(
                new Mock<IService_SettingsCoreFacade>().Object,
                sessionManager: null!
            );

        act.Should().Throw<ArgumentNullException>().WithParameterName("sessionManager");
    }
}
