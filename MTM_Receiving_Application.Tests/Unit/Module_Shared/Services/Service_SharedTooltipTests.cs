using FluentAssertions;
using Material.Icons;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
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
    public void ResolvePresentation_ShouldIncludeAuthoredMetadata_WhenHelpRecordResolves()
    {
        var record = new Model_HelpContent
        {
            Key = "Tooltip.Button.Refresh",
            Title = "Refresh parts list",
            Content = "Refresh the parts list from the database.",
            Icon = "Refresh",
            Severity = Enum_HelpSeverity.Info,
            TooltipFooter = "Shows the latest saved data.",
        };
        var service = CreateService(helpText: record.Content, helpRecord: record);

        var presentation = service.ResolvePresentation(
            "Button.Refresh",
            (string[])["Module_Receiving/Views/View_Receiving_EditMode.xaml"]
        );

        presentation.Text.Should().Be(record.Content);
        presentation.Title.Should().Be("Refresh parts list");
        presentation.Footer.Should().Be("Shows the latest saved data.");
        presentation.IconKind.Should().Be(MaterialIconKind.Refresh);
        presentation.Severity.Should().Be(Enum_HelpSeverity.Info);
        presentation.AssociatedFiles.Should()
            .Equal("Module_Receiving/Views/View_Receiving_EditMode.xaml");
        presentation.IsDeveloperMode.Should().BeFalse();
    }

    [Fact]
    public void ResolvePresentation_ShouldLookUpStructuredRecordWithTooltipPrefix_WhenResourceKeyIsGiven()
    {
        var helpService = new Mock<IService_Help>();
        helpService
            .Setup(service => service.GetTooltip("Button.Refresh"))
            .Returns("Refresh parts list");
        helpService
            .Setup(service => service.GetHelpContent("Tooltip.Button.Refresh"))
            .Returns(
                new Model_HelpContent
                {
                    Key = "Tooltip.Button.Refresh",
                    Title = "Refresh parts list",
                }
            );
        var service = new Service_SharedTooltip(
            helpService.Object,
            new Mock<IService_UserPrivileges>().Object
        );

        var presentation = service.ResolvePresentation("Button.Refresh");

        presentation.Title.Should().Be("Refresh parts list");
        helpService.Verify(
            candidate => candidate.GetHelpContent("Tooltip.Button.Refresh"),
            Times.Once
        );
    }

    [Fact]
    public void ResolvePresentation_ShouldKeepCompactContent_WhenOnlyFallbackIsProvided()
    {
        var service = CreateService();

        var presentation = service.ResolvePresentation(null, null, "Part-12345");

        presentation.Text.Should().Be("Part-12345");
        presentation.Title.Should().BeNull();
        presentation.Footer.Should().BeNull();
        presentation.IconKind.Should().BeNull();
        presentation.Severity.Should().Be(Enum_HelpSeverity.Info);
    }

    [Fact]
    public void ResolvePresentation_ShouldRetainResolvedText_WhenStructuredHelpRecordIsMissing()
    {
        var service = CreateService(helpText: "Refresh parts list");

        var presentation = service.ResolvePresentation("Button.Refresh");

        presentation.Text.Should().Be("Refresh parts list");
        presentation.Title.Should().BeNull();
        presentation.Footer.Should().BeNull();
        presentation.IconKind.Should().BeNull();
        presentation.Severity.Should().Be(Enum_HelpSeverity.Info);
    }

    [Fact]
    public void ResolvePresentation_ShouldKeepCompactMetadata_WhenHelpRecordHasOnlyLegacyContent()
    {
        var record = new Model_HelpContent
        {
            Key = "Tooltip.Button.Refresh",
            Content = "Refresh parts list",
        };
        var service = CreateService(helpText: record.Content, helpRecord: record);

        var presentation = service.ResolvePresentation("Button.Refresh");

        presentation.Text.Should().Be("Refresh parts list");
        presentation.Title.Should().BeNull();
        presentation.Footer.Should().BeNull();
        presentation.IconKind.Should().BeNull();
    }

    [Fact]
    public void ResolvePresentation_ShouldPreserveWarningSeverity_WhenHelpRecordIsWarning()
    {
        var record = new Model_HelpContent
        {
            Key = "Tooltip.Button.LoadPO",
            Title = "Load purchase order",
            Content = "Load the purchase order details from Infor Visual.",
            Icon = "AlertOutline",
            Severity = Enum_HelpSeverity.Warning,
        };
        var service = CreateService(helpText: record.Content, helpRecord: record);

        var presentation = service.ResolvePresentation("Button.LoadPO");

        presentation.Severity.Should().Be(Enum_HelpSeverity.Warning);
        presentation.IconKind.Should().Be(MaterialIconKind.AlertOutline);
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
        bool isDeveloper = false,
        Model_HelpContent? helpRecord = null
    )
    {
        var helpService = new Mock<IService_Help>();
        helpService
            .Setup(service => service.GetTooltip(It.IsAny<string>()))
            .Returns(helpText ?? string.Empty);

        if (helpRecord is not null)
        {
            helpService
                .Setup(service => service.GetHelpContent(It.IsAny<string>()))
                .Returns(helpRecord);
        }

        var userPrivileges = new Mock<IService_UserPrivileges>();
        userPrivileges
            .Setup(service => service.HasRole(It.IsAny<string>()))
            .Returns(isDeveloper);

        return new Service_SharedTooltip(helpService.Object, userPrivileges.Object);
    }
}
