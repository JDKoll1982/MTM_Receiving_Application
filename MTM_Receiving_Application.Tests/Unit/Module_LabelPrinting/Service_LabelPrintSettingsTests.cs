using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Systems;
using MTM_Receiving_Application.Module_LabelPrinting.Labels.Receiving;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting;

public sealed class Service_LabelPrintSettingsTests
{
    [Fact]
    public async Task GetAsync_ShouldReturnADefaultSetup_WhenNothingHasBeenStored()
    {
        var store = new InMemorySettings();
        var service = CreateService(store);

        var setup = await service.GetAsync(Label_ReceivingTemplate.LabelKey);

        setup.PrinterName.Should().BeEmpty();
        setup.Landscape.Should().BeTrue();
        setup.HasStoredSetup.Should().BeFalse();
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepTheSetupForTheOperatorAndTheLabel_WhenTheyPrint()
    {
        var store = new InMemorySettings();
        var service = CreateService(store);

        await service.SaveAsync(
            Label_ReceivingTemplate.LabelKey,
            new Model_PrintSetup
            {
                PrinterName = "Receiving Tag Printer",
                Copies = 2,
                Landscape = true,
            }
        );

        store.Writes.Should().ContainKey("6229|LabelPrinting|Receiving.PrintSetup");

        var reloaded = await service.GetAsync(Label_ReceivingTemplate.LabelKey);
        reloaded.PrinterName.Should().Be("Receiving Tag Printer");
        reloaded.Copies.Should().Be(2);
    }

    [Fact]
    public async Task SaveAsync_ShouldKeepEachLabelsSetupApart_WhenTwoLabelsShareAnOperator()
    {
        var store = new InMemorySettings();
        var service = CreateService(store);

        await service.SaveAsync(
            Label_ReceivingTemplate.LabelKey,
            new Model_PrintSetup { PrinterName = "Tag Printer" }
        );
        await service.SaveAsync("ReceivingMini", new Model_PrintSetup { PrinterName = "Mini Printer" });

        (await service.GetAsync(Label_ReceivingTemplate.LabelKey))
            .PrinterName.Should()
            .Be("Tag Printer");
        (await service.GetAsync("ReceivingMini")).PrinterName.Should().Be("Mini Printer");
    }

    [Fact]
    public async Task SaveAsync_ShouldNotWriteAnything_WhenNoOperatorIsSignedIn()
    {
        var store = new InMemorySettings();
        var service = CreateService(store, employeeNumber: 0);

        var result = await service.SaveAsync(
            Label_ReceivingTemplate.LabelKey,
            new Model_PrintSetup { PrinterName = "Tag Printer" }
        );

        result.IsSuccess.Should().BeTrue();
        store.Writes.Should().BeEmpty();
    }

    [Fact]
    public void KeyFor_ShouldFoldALabelNameOntoAStorableKey_WhenItCarriesSpacesOrDots()
    {
        Service_LabelPrintSettings.KeyFor("Receiving Mini 1.1").Should().Be("ReceivingMini1_1.PrintSetup");
    }

    private static Service_LabelPrintSettings CreateService(
        InMemorySettings store,
        int employeeNumber = 6229
    )
    {
        var settings = new Mock<IService_SettingsCoreFacade>();

        settings
            .Setup(service =>
                service.SetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                (string category, string key, string value, int? userId) =>
                {
                    store.Writes[$"{userId}|{category}|{key}"] = value;

                    return Model_Dao_Result_Factory.Success();
                }
            );

        settings
            .Setup(service =>
                service.GetSettingAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<int?>())
            )
            .ReturnsAsync(
                (string category, string key, int? userId) =>
                {
                    var storeKey = $"{userId}|{category}|{key}";

                    return store.Writes.TryGetValue(storeKey, out var stored)
                        ? Model_Dao_Result_Factory.Success(
                            new Model_SettingsValue { Value = stored }
                        )
                        : Model_Dao_Result_Factory.Failure<Model_SettingsValue>("not configured");
                }
            );

        var sessionManager = new Mock<IService_UserSessionManager>();
        sessionManager
            .SetupGet(manager => manager.CurrentSession)
            .Returns(
                new Model_UserSession
                {
                    User = new Model_User { EmployeeNumber = employeeNumber },
                }
            );

        return new Service_LabelPrintSettings(
            settings.Object,
            sessionManager.Object,
            new Mock<IService_LoggingUtility>().Object
        );
    }

    private sealed class InMemorySettings
    {
        public Dictionary<string, string> Writes { get; } = [];
    }
}
