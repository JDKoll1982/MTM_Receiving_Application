using FluentAssertions;
using Microsoft.UI.Xaml.Controls;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Volvo.ViewModels;
using MTM_Receiving_Application.Module_Settings.Volvo.Views;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Volvo.ViewModels;

public sealed class ViewModel_Settings_Volvo_NavigationHubTests
{
    [Fact]
    public void Steps_ShouldEndWithLabelFiles_AndThatTitleShouldResolveTheLabelPathPage()
    {
        var viewModel = CreateViewModel();

        viewModel
            .Steps.Select(step => step.Title)
            .Should()
            .Equal("Part Catalog", "Email Recipients", "Label Files");

        foreach (var step in viewModel.Steps)
        {
            step.ViewType.Should().NotBeNull($"{step.Title} must name the page it opens");
            typeof(Page).IsAssignableFrom(step.ViewType).Should().BeTrue();
        }

        var labelFiles = viewModel.Steps.Single(step => step.Title == "Label Files");
        labelFiles.ViewType.Should().Be(typeof(View_Settings_Volvo_LabelPaths));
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
        viewModel.NavigationTitle.Should().Be("Volvo Settings");
        viewModel.CurrentStepTitle.Should().Be("Volvo Settings");
        viewModel.CurrentButtonPage.Should().Be(1);
        viewModel.Steps.Select(step => step.Title).Should().Equal(titles);
    }

    private static ViewModel_Settings_Volvo_NavigationHub CreateViewModel()
    {
        var pagination = new Mock<IService_SettingsPagination>();
        pagination
            .Setup(service => service.GetTotalPages(It.IsAny<int>()))
            .Returns<int>(count => count == 0 ? 0 : 1);
        pagination.Setup(service => service.ShouldShowPagination(It.IsAny<int>())).Returns(false);
        pagination
            .Setup(service => service.GetPageIndices(It.IsAny<int>(), It.IsAny<int>()))
            .Returns<int, int>((count, _) => Enumerable.Range(0, count).ToArray());

        return new ViewModel_Settings_Volvo_NavigationHub(
            pagination.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
