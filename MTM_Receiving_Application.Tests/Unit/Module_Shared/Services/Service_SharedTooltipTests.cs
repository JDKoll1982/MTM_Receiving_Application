using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Services;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Services;

public sealed class Service_SharedTooltipTests
{
    [Fact]
    public void ResolvePresentation_ShouldUseHelpServiceText_WhenResourceKeyResolves()
    {
        var service = CreateService(helpText: "Refresh parts list");

        var presentation = service.ResolvePresentation(
            "Button.Refresh",
            (string[])[" Module_Core/Views/ShellPage.xaml ", "ViewModels/ShellViewModel.cs"],
            "fallback"
        );

        presentation.Text.Should().Be("Refresh parts list");
        presentation.AssociatedFiles.Should().Equal(
            "Module_Core/Views/ShellPage.xaml",
            "ViewModels/ShellViewModel.cs"
        );
        presentation.IsDeveloperMode.Should().BeFalse();
    }

    [Fact]
    public void ResolvePresentation_ShouldUseFallbackText_WhenResourceKeyIsMissing()
    {
        var service = CreateService();

        var presentation = service.ResolvePresentation(
            null,
            (string[])[" a.xaml ", "a.xaml", "", "b.cs"],
            "Reads are coming from the Infor Visual database."
        );

        presentation.Text.Should().Be("Reads are coming from the Infor Visual database.");
        presentation.AssociatedFiles.Should().Equal("a.xaml", "b.cs");
    }

    [Fact]
    public void ResolvePresentation_ShouldUseFallbackText_WhenTheHelpServiceHasNoEntryForTheKey()
    {
        var service = CreateService(helpText: string.Empty);

        var presentation = service.ResolvePresentation("Button.Unknown", null, "fallback text");

        presentation.Text.Should().Be("fallback text");
    }

    [Fact]
    public void ResolvePresentation_ShouldUseDefaultText_WhenKeyAndFallbackAreBothBlank()
    {
        var service = CreateService();

        var presentation = service.ResolvePresentation(null, null, null);

        presentation.Text.Should().Be("More details");
        presentation.AssociatedFiles.Should().BeEmpty();
    }

    [Fact]
    public void ResolvePresentation_ShouldMarkDeveloperMode_WhenUserHoldsDeveloperRole()
    {
        var service = CreateService(isDeveloper: true);

        var presentation = service.ResolvePresentation("Button.Refresh", null, "fallback");

        presentation.IsDeveloperMode.Should().BeTrue();
    }

    [Fact]
    public void ResolvePresentation_ShouldKeepStandardMode_WhenUserDoesNotHoldDeveloperRole()
    {
        var service = CreateService(isDeveloper: false);

        var presentation = service.ResolvePresentation("Button.Refresh", null, "fallback");

        presentation.IsDeveloperMode.Should().BeFalse();
    }

    private static Service_SharedTooltip CreateService(
        string? helpText = null,
        bool isDeveloper = false
    )
    {
        var helpService = new Mock<IService_Help>();
        helpService
            .Setup(service => service.GetTooltip(It.IsAny<string>()))
            .Returns(helpText ?? string.Empty);

        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges
            .Setup(service => service.HasRole(It.IsAny<string>()))
            .Returns(isDeveloper);

        return new Service_SharedTooltip(helpService.Object, userPrivileges.Object);
    }
}
