using FluentAssertions;
using Microsoft.UI.Xaml.Controls;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Settings.Dunnage.Views;

namespace MTM_Receiving_Application.Tests.Unit.Module_Settings.Dunnage.ViewModels;

public sealed class ViewModel_Settings_Dunnage_CategoryHubTests
{
    [Fact]
    public void Steps_ShouldOfferSevenTitlesIncludingWaitlistNames_AndEachTitleShouldResolveThePageItNames()
    {
        var viewModel = CreateViewModel();

        viewModel
            .Steps.Select(step => step.Title)
            .Should()
            .Equal(
                "Personal Defaults",
                "Image Assets",
                "Image Presentation",
                "Workflow Visuals",
                "Keyboard Shortcuts",
                "Label Files",
                "Waitlist Names"
            );

        viewModel
            .Steps.Select(step => step.Title)
            .Should()
            .OnlyHaveUniqueItems("a card resolves its step by title, so two titles may not collide");

        foreach (var step in viewModel.Steps)
        {
            step.ViewType.Should().NotBeNull($"{step.Title} must name the page it opens");
            typeof(Page).IsAssignableFrom(step.ViewType).Should().BeTrue();
        }

        var labelFiles = viewModel.Steps.Single(step => step.Title == "Label Files");
        labelFiles.ViewType.Should().Be(typeof(View_Settings_Dunnage_LabelPaths));

        var waitlistNames = viewModel.Steps.Single(step => step.Title == "Waitlist Names");
        waitlistNames.ViewType.Should().Be(typeof(View_Settings_Dunnage_WaitlistNames));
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
        viewModel.NavigationTitle.Should().Be("Non-Inventoried Labels Settings");
        viewModel.CurrentStepTitle.Should().Be("Non-Inventoried Labels Settings");
        viewModel.CurrentButtonPage.Should().Be(1);
        viewModel.Steps.Select(step => step.Title).Should().Equal(titles);
    }

    private static ViewModel_Settings_Dunnage_CategoryHub CreateViewModel()
    {
        var pagination = new Mock<IService_SettingsPagination>();
        pagination
            .Setup(service => service.GetTotalPages(It.IsAny<int>()))
            .Returns<int>(count => count == 0 ? 0 : 1);
        pagination.Setup(service => service.ShouldShowPagination(It.IsAny<int>())).Returns(false);
        pagination
            .Setup(service => service.GetPageIndices(It.IsAny<int>(), It.IsAny<int>()))
            .Returns<int, int>((count, _) => Enumerable.Range(0, count).ToArray());

        return new ViewModel_Settings_Dunnage_CategoryHub(
            pagination.Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }
}
