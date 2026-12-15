using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Core.ViewModels;

public sealed class ViewModel_Settings_SearchPreferencesTests
{
    [Fact]
    public async Task SelectedDelimiter_ShouldSaveTheChosenSeparator_WhenChanged()
    {
        var searchTokens = new Mock<IService_SearchTokenService>();
        searchTokens.SetupGet(service => service.Delimiter).Returns('|');
        searchTokens
            .SetupGet(service => service.DelimiterOptions)
            .Returns((string[])["|", "§"]);
        searchTokens.Setup(service => service.InitializeAsync()).Returns(Task.CompletedTask);
        searchTokens
            .Setup(service => service.SaveDelimiterAsync(It.IsAny<char>()))
            .ReturnsAsync(true);

        var viewModel = new ViewModel_Settings_SearchPreferences(
            searchTokens.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );

        viewModel.SelectedDelimiter = "§";
        await Task.Delay(20);

        searchTokens.Verify(service => service.SaveDelimiterAsync('§'), Times.Once);
        viewModel.StatusMessage.Should().Contain("saved");
    }

    [Fact]
    public async Task Constructor_ShouldLoadTheSavedSeparatorWithoutSaving_WhenItInitializes()
    {
        var searchTokens = new Mock<IService_SearchTokenService>();
        searchTokens.SetupGet(service => service.Delimiter).Returns('§');
        searchTokens
            .SetupGet(service => service.DelimiterOptions)
            .Returns((string[])["|", "§"]);
        searchTokens.Setup(service => service.InitializeAsync()).Returns(Task.CompletedTask);

        var viewModel = new ViewModel_Settings_SearchPreferences(
            searchTokens.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
        await Task.Delay(20);

        viewModel.SelectedDelimiter.Should().Be("§");
        searchTokens.Verify(
            service => service.SaveDelimiterAsync(It.IsAny<char>()),
            Times.Never
        );
    }
}
