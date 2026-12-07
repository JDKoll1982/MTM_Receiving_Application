using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Services;

/// <summary>
/// Guards the footer row count read by the main window against a stored value the UI cannot honour.
/// </summary>
public sealed class Service_SettingsUserLabelButtonsRowsTests
{
    [Theory]
    [InlineData("1", 1)]
    [InlineData("2", 2)]
    [InlineData("3", 3)]
    [InlineData("0", 1)]
    [InlineData("9", 3)]
    [InlineData("not-a-number", 1)]
    public async Task GetButtonRowCountAsync_ShouldClampToSupportedRange_ForEachStoredValue(
        string storedValue,
        int expectedRows
    )
    {
        var service = CreateService(storedValue);

        var rows = await service.GetButtonRowCountAsync();

        rows.Should().Be(expectedRows);
    }

    [Fact]
    public async Task GetButtonRowCountAsync_ShouldDefaultToOne_WhenTheSettingCannotBeRead()
    {
        var service = CreateService(storedValue: null, readSucceeds: false);

        var rows = await service.GetButtonRowCountAsync();

        rows.Should().Be(1);
    }

    private static Service_SettingsUserLabelButtons CreateService(
        string? storedValue,
        bool readSucceeds = true
    )
    {
        var facade = new Mock<IService_SettingsCoreFacade>();
        facade
            .Setup(settings =>
                settings.GetSettingAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>(),
                    It.IsAny<int?>()
                )
            )
            .ReturnsAsync(
                readSucceeds
                    ? Model_Dao_Result_Factory.Success(
                        new Model_SettingsValue { Value = storedValue ?? string.Empty }
                    )
                    : Model_Dao_Result_Factory.Failure<Model_SettingsValue>("read failed")
            );

        return new Service_SettingsUserLabelButtons(
            facade.Object,
            new Dao_SettingsCoreUser("Server=localhost;Database=unused;Uid=unused;Pwd=unused;"),
            new Mock<IService_UserSessionManager>().Object
        );
    }
}
