using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Settings.Core.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.Services;

/// <summary>
/// The five footer buttons the workflows read their label paths from may be relabelled and
/// repointed, but never removed, so a Print action can always find a path.
/// </summary>
public sealed class Service_SettingsUserLabelButtonsRequiredTests
{
    [Theory]
    [InlineData("receiving")]
    [InlineData("mini-receiving")]
    [InlineData("dunnage")]
    [InlineData("mini-dunnage")]
    [InlineData("volvo")]
    public void IsRequiredButton_ShouldReturnTrue_ForEachStableDefaultId(string id)
    {
        var button = new Model_MainWindowLabelButton { Id = id, Label = "Renamed by the operator" };

        Service_SettingsUserLabelButtons.IsRequiredButton(button).Should().BeTrue();
    }

    [Theory]
    [InlineData("Receiving")]
    [InlineData("Mini Receiving")]
    [InlineData("Dunnage")]
    [InlineData("Mini Dunnage Label")]
    [InlineData("Volvo")]
    public void IsRequiredButton_ShouldReturnTrue_WhenAHandMadeButtonUsesARequiredLabel(
        string label
    )
    {
        var button = new Model_MainWindowLabelButton { Id = "5b11240c79d14c32b520fa908f0e121e", Label = label };

        Service_SettingsUserLabelButtons.IsRequiredButton(button).Should().BeTrue();
    }

    [Fact]
    public void IsRequiredButton_ShouldReturnFalse_WhenTheButtonIsOperatorsOwn()
    {
        var button = new Model_MainWindowLabelButton { Id = "600ff2d9284444c18556f6bac4dfcdc2", Label = "Message Label" };

        Service_SettingsUserLabelButtons.IsRequiredButton(button).Should().BeFalse();
    }

    [Fact]
    public void IsRequiredButton_ShouldReturnFalse_WhenTheButtonIsNull()
    {
        Service_SettingsUserLabelButtons.IsRequiredButton(null).Should().BeFalse();
    }

    [Fact]
    public async Task GetButtonsAsync_ShouldOfferEveryRequiredButton_WhenNothingIsStored()
    {
        var service = CreateService();

        var buttons = await service.GetButtonsAsync();

        buttons.Should().Contain(button => button.Id == "receiving");
        buttons.Should().Contain(button => button.Id == "mini-receiving");
        buttons.Should().Contain(button => button.Id == "dunnage");
        buttons.Should().Contain(button => button.Id == "mini-dunnage");
        buttons.Should().Contain(button => button.Id == "volvo");
        buttons.Where(Service_SettingsUserLabelButtons.IsRequiredButton).Should().HaveCount(5);
    }

    private static Service_SettingsUserLabelButtons CreateService()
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
            .ReturnsAsync(Model_Dao_Result_Factory.Failure<Model_SettingsValue>("no row"));

        return new Service_SettingsUserLabelButtons(
            facade.Object,
            new Dao_SettingsCoreUser("Server=localhost;Database=unused;Uid=unused;Pwd=unused;"),
            new Mock<IService_UserSessionManager>().Object
        );
    }
}
