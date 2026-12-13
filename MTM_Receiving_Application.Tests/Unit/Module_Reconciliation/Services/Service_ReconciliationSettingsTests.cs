using System.Globalization;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Reconciliation.Services;
using MTM_Receiving_Application.Module_Reconciliation.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.Services;

/// <summary>
/// The two windows the module works to, read from and written to the settings core. A missing or
/// unusable value falls back to the module default rather than failing the day, and a negative day
/// count is written as zero instead of a window that can never match a receipt.
/// </summary>
public sealed class Service_ReconciliationSettingsTests
{
    [Fact]
    public async Task GetDiscoveryWindowDaysAsync_ShouldReturnTheStoredValue_WhenOneIsStored()
    {
        var settings = Store(ReconciliationSettingsKeys.MovementDiscoveryWindowDays, "45");

        var days = await new Service_ReconciliationSettings(settings.Object)
            .GetDiscoveryWindowDaysAsync();

        days.Should().Be(45);
    }

    [Fact]
    public async Task GetDiscoveryWindowDaysAsync_ShouldFallBackToTheDefault_WhenTheReadFails()
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.GetSettingAsync(
                    ReconciliationSettingsKeys.Category,
                    ReconciliationSettingsKeys.MovementDiscoveryWindowDays,
                    null
                )
            )
            .ReturnsAsync(
                Model_Dao_Result_Factory.Failure<Model_SettingsValue>("the settings store is down")
            );

        var days = await new Service_ReconciliationSettings(settings.Object)
            .GetDiscoveryWindowDaysAsync();

        days.Should().Be(ReconciliationSettingsDefaults.MovementDiscoveryWindowDays);
    }

    [Theory]
    [InlineData("not a number")]
    [InlineData("-5")]
    [InlineData("")]
    public async Task GetStrictWindowDaysAsync_ShouldFallBackToTheDefault_WhenTheStoredValueIsUnusable(
        string stored
    )
    {
        var settings = Store(ReconciliationSettingsKeys.StrictValidationWindowDays, stored);

        var days = await new Service_ReconciliationSettings(settings.Object)
            .GetStrictWindowDaysAsync();

        days.Should().Be(ReconciliationSettingsDefaults.StrictValidationWindowDays);
    }

    [Fact]
    public async Task SetDiscoveryWindowDaysAsync_ShouldStoreTheCount_WhenItIsNotNegative()
    {
        var stored = CaptureWrites(out var settings);

        await new Service_ReconciliationSettings(settings.Object).SetDiscoveryWindowDaysAsync(30);

        stored[ReconciliationSettingsKeys.MovementDiscoveryWindowDays].Should().Be("30");
    }

    [Fact]
    public async Task SetStrictWindowDaysAsync_ShouldStoreZero_WhenTheCountIsNegative()
    {
        var stored = CaptureWrites(out var settings);

        await new Service_ReconciliationSettings(settings.Object).SetStrictWindowDaysAsync(-9);

        stored[ReconciliationSettingsKeys.StrictValidationWindowDays].Should().Be("0");
    }

    private static Mock<IService_SettingsCoreFacade> Store(string key, string value)
    {
        var settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade => facade.GetSettingAsync(ReconciliationSettingsKeys.Category, key, null))
            .ReturnsAsync(
                Model_Dao_Result_Factory.Success(
                    new Model_SettingsValue
                    {
                        Category = ReconciliationSettingsKeys.Category,
                        Key = key,
                        Value = value,
                    }
                )
            );
        return settings;
    }

    private static Dictionary<string, string> CaptureWrites(
        out Mock<IService_SettingsCoreFacade> settings
    )
    {
        var stored = new Dictionary<string, string>(StringComparer.Ordinal);
        settings = new Mock<IService_SettingsCoreFacade>();
        settings
            .Setup(facade =>
                facade.SetSettingAsync(
                    ReconciliationSettingsKeys.Category,
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .Callback<string, string, string, int?>((_, key, value, _) => stored[key] = value)
            .ReturnsAsync(Model_Dao_Result_Factory.Success());
        return stored;
    }
}
