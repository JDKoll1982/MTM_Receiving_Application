using System;
using System.IO;
using FluentAssertions;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Views;

public sealed class TitleBarVisualSourcePillTests
{
    [Fact]
    public void MainWindowXaml_ShouldDeclareTheVisualSourcePillWithTheSharedTooltip_WhenTheTitleBarLoads()
    {
        var xaml = File.ReadAllText(FindRepoFile("MainWindow.xaml"));

        xaml.Should().Contain("x:Name=\"VisualSourcePillHost\"");
        xaml.Should().Contain("AutomationProperties.AutomationId=\"ShellVisualSourceLive\"");
        xaml.Should().Contain("AutomationProperties.AutomationId=\"ShellVisualSourceCached\"");
        xaml.Should().Contain("Text=\"V\"");
        xaml.Should().Contain("Text=\"C\"");
        xaml.Should().Contain(
            "shared:TooltipBehavior.FallbackText=\"{x:Bind CacheNoticeViewModel.VisualDatabaseDetail, Mode=OneWay}\""
        );
        xaml.Should().NotContain("ToolTipService.ToolTip=\"{x:Bind CacheNoticeViewModel");
        xaml.Should().Contain("x:Name=\"VersionPillHost\"");
        xaml.Should().Contain("AutomationProperties.AutomationId=\"ShellVersionCurrent\"");
        xaml.Should().Contain("AutomationProperties.AutomationId=\"ShellVersionMismatch\"");
        xaml.Should().Contain(
            "shared:TooltipBehavior.FallbackText=\"{x:Bind VersionStatusViewModel.VersionDetail, Mode=OneWay}\""
        );
    }

    [Fact]
    public void MainWindowCodeBehind_ShouldPublishThePillAsATitleBarPassthroughRegion_WhenRegionsAreSet()
    {
        var codeBehind = File.ReadAllText(FindRepoFile("MainWindow.xaml.cs"));

        codeBehind.Should().Contain("VisualSourcePillHost.TransformToVisual(null)");
        codeBehind.Should().Contain("VersionPillHost.TransformToVisual(null)");
    }

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new FileNotFoundException(
            $"Could not find {relativePath} walking up from {AppContext.BaseDirectory}"
        );
    }
}
