using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Receiving.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Receiving.ViewModels;

public sealed class ViewModel_Settings_Receiving_UserPreferencesTests
{
    [Fact]
    public void Title_ShouldNameTheReceivingPreferencesPage_WhenThePageIsBuilt()
    {
        var viewModel = CreateViewModel();

        viewModel.Title.Should().Be("Receiving User Preferences");
    }

    private static ViewModel_Settings_Receiving_UserPreferences CreateViewModel() =>
        new(
            new Mock<IService_SettingsCoreFacade>().Object,
            new Mock<IService_UserSessionManager>().Object,
            new Mock<IService_ReceivingValidation>().Object,
            new Mock<IService_InforVisual>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
}
