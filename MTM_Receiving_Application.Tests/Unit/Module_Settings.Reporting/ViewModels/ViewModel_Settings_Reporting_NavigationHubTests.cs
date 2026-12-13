using FluentAssertions;
using Microsoft.UI.Xaml.Controls;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Reporting.ViewModels;
using MTM_Receiving_Application.Module_Settings.Reporting.Views;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Reporting.ViewModels;

public sealed class ViewModel_Settings_Reporting_NavigationHubTests
{
    [Fact]
    public void Steps_ShouldEndWithEmailRecipients_AndEachTitleShouldResolveAPage()
    {
        var viewModel = CreateViewModel();

        viewModel
            .Steps.Select(step => step.Title)
            .Should()
            .Equal("Report PDF Output", "Email Recipients");

        foreach (var step in viewModel.Steps)
        {
            step.ViewType.Should().NotBeNull($"{step.Title} must name the page it opens");
            typeof(Page).IsAssignableFrom(step.ViewType).Should().BeTrue();
        }

        viewModel
            .Steps.Single(step => step.Title == "Email Recipients")
            .ViewType.Should()
            .Be(typeof(View_Settings_Reporting_EmailRecipients));
    }

    [Fact]
    public void FooterActions_ShouldLeaveTheHubUnchanged_WhenEachFooterButtonIsPressed()
    {
        var viewModel = CreateViewModel();
        var titles = viewModel.Steps.Select(step => step.Title).ToList();

        var act = () =>
        {
            viewModel.Save();
            viewModel.Reset();
            viewModel.Cancel();
            viewModel.Back();
            viewModel.Next();
        };

        act.Should().NotThrow("every step page owns its own fields, so a hub footer press is a no-op");
        viewModel.NavigationTitle.Should().Be("Reporting Settings");
        viewModel.CurrentStepTitle.Should().Be("Reporting Settings");
        viewModel.CurrentButtonPage.Should().Be(1);
        viewModel.Steps.Select(step => step.Title).Should().Equal(titles);
    }

    private static ViewModel_Settings_Reporting_NavigationHub CreateViewModel()
    {
        var pagination = new Mock<IService_SettingsPagination>();
        pagination
            .Setup(service => service.GetTotalPages(It.IsAny<int>()))
            .Returns<int>(count => count == 0 ? 0 : 1);
        pagination.Setup(service => service.ShouldShowPagination(It.IsAny<int>())).Returns(false);
        pagination
            .Setup(service => service.GetPageIndices(It.IsAny<int>(), It.IsAny<int>()))
            .Returns<int, int>((count, _) => Enumerable.Range(0, count).ToArray());

        return new ViewModel_Settings_Reporting_NavigationHub(
            pagination.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
