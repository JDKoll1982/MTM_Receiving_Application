using System;
using System.IO;
using System.Text.RegularExpressions;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Dialogs;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class Dialog_Receiving_EditModeColumnChooserReflowTests
{
    [Fact]
    public void ResolveColumnCount_ShouldReturnOneColumn_WhenTheAvailableWidthIsBelow620()
    {
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(619).Should().Be(1);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(480).Should().Be(1);
    }

    [Fact]
    public void ResolveColumnCount_ShouldReturnTwoColumns_WhenTheAvailableWidthIsFrom620To899()
    {
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(620).Should().Be(2);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(800).Should().Be(2);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(899).Should().Be(2);
    }

    [Fact]
    public void ResolveColumnCount_ShouldReturnThreeColumns_WhenTheAvailableWidthIs900OrMore()
    {
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(900).Should().Be(3);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(1280).Should().Be(3);
    }

    [Fact]
    public void ResolveDialogSize_ShouldFitTheWindow_WhenTheWindowIs800By500()
    {
        var size = Dialog_Receiving_EditModeColumnChooser.ResolveDialogSize(1400, 1000, 800, 500);

        size.Width.Should().BeLessThanOrEqualTo(800);
        size.Height.Should().BeLessThanOrEqualTo(500);
        size.Width.Should().BeGreaterThan(0);
        size.Height.Should().BeGreaterThan(0);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(size.Width).Should().Be(2);
    }

    [Fact]
    public void ResolveDialogSize_ShouldFitTheWindow_WhenTheWindowIs960By540()
    {
        var size = Dialog_Receiving_EditModeColumnChooser.ResolveDialogSize(2000, 1200, 960, 540);

        size.Width.Should().BeLessThanOrEqualTo(960);
        size.Height.Should().BeLessThanOrEqualTo(540);
        size.Width.Should().BeGreaterThan(0);
        size.Height.Should().BeGreaterThan(0);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(size.Width).Should().Be(3);
    }

    [Fact]
    public void ResolveDialogSize_ShouldKeepTheContentSize_WhenNoFixedMinimumApplies()
    {
        var size = Dialog_Receiving_EditModeColumnChooser.ResolveDialogSize(200, 150, 800, 500);

        size.Width.Should().Be(200);
        size.Height.Should().Be(150);
    }

    [Fact]
    public void ResolveDialogSize_ShouldShrinkAndReflow_WhenTheWindowIsResizedSmaller()
    {
        var wide = Dialog_Receiving_EditModeColumnChooser.ResolveDialogSize(1400, 1000, 960, 540);
        var compact = Dialog_Receiving_EditModeColumnChooser.ResolveDialogSize(1400, 1000, 800, 500);

        compact.Width.Should().BeLessThan(wide.Width);
        compact.Height.Should().BeLessThan(wide.Height);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(wide.Width).Should().Be(3);
        Dialog_Receiving_EditModeColumnChooser.ResolveColumnCount(compact.Width).Should().Be(2);
    }

    [Fact]
    public void ColumnChooserXaml_ShouldKeepTheFooterOutsideTheScroller_WithApplyReachableByKeyboard()
    {
        var content = ReadXaml();

        var scrollerStart = content.IndexOf("<ScrollViewer", StringComparison.Ordinal);
        var scrollerEnd = content.IndexOf("</ScrollViewer>", StringComparison.Ordinal);
        scrollerStart.Should().BeGreaterThanOrEqualTo(0);
        scrollerEnd.Should().BeGreaterThan(scrollerStart);

        var scroller = content[scrollerStart..scrollerEnd];
        scroller.Should().Contain("GroupsPanel", "the grouped options are what the scroller scrolls");
        scroller.Should().NotContain("FooterApplyButton", "the Apply footer stays outside the scroller");
        scroller.Should().NotContain("FooterCancelButton", "the Cancel footer stays outside the scroller");

        content
            .IndexOf("FooterApplyButton", StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(scrollerEnd);
        content
            .IndexOf("FooterCancelButton", StringComparison.Ordinal)
            .Should()
            .BeGreaterThan(scrollerEnd);

        var applyTag = Regex.Match(
            content,
            "<Button[^>]*x:Name=\"FooterApplyButton\"[^>]*>",
            RegexOptions.Singleline
        );
        applyTag.Success.Should().BeTrue("the dialog keeps a named Apply footer button");
        applyTag.Value.Should().Contain("AccessKey", "Apply stays reachable by keyboard");
    }

    [Fact]
    public void ColumnChooserXaml_ShouldRemoveTheFixedMinimumSize_WhenTheDialogCanReflow()
    {
        var content = ReadXaml();

        content.Should().NotContain("900", "the old 900 pixel minimum is gone");
        Regex
            .IsMatch(content, "ContentDialogMinWidth\">\\s*[1-9]")
            .Should()
            .BeFalse("the column chooser declares no fixed minimum width");

        var rootGridTag = Regex.Match(
            content,
            "<Grid[^>]*x:Name=\"RootGrid\"[^>]*>",
            RegexOptions.Singleline
        );
        rootGridTag.Success.Should().BeTrue();
        rootGridTag.Value.Should().NotContain("MinWidth", "the root grid carries no fixed minimum");
    }

    [Fact]
    public void ColumnChooserCodeBehind_ShouldRecomputeTheLayout_WhenTheWindowResizes()
    {
        var xaml = ReadXaml();
        xaml.Should().Contain("Opened=\"Dialog_Opened\"");
        xaml.Should().Contain("Closed=\"Dialog_Closed\"");

        var code = File.ReadAllText(
            FindRepoFile(
                Path.Combine(
                    "Module_Receiving",
                    "Dialogs",
                    "Dialog_Receiving_EditModeColumnChooser.xaml.cs"
                )
            )
        );

        var subscription = Regex.Match(
            code,
            "XamlRoot\\.Changed\\s*\\+=\\s*(?<handler>\\w+)",
            RegexOptions.Singleline
        );
        subscription.Success.Should().BeTrue("the dialog listens to the window resize");
        Regex
            .IsMatch(code, "XamlRoot\\.Changed\\s*-=")
            .Should()
            .BeTrue("the resize subscription is released when the dialog closes");

        var handlerBody = Regex.Match(
            code,
            "void\\s+"
                + subscription.Groups["handler"].Value
                + "\\s*\\([^)]*XamlRootChangedEventArgs[^)]*\\)[\\s\\S]*?\\{([\\s\\S]*?)\\n    \\}"
        );
        handlerBody.Success.Should().BeTrue("the resize handler is a named method");
        handlerBody
            .Groups[1]
            .Value.Should()
            .Contain("PrepareDialogSize()", "a window resize recomputes size and column count");
    }

    private static string ReadXaml() =>
        File.ReadAllText(
            FindRepoFile(
                Path.Combine(
                    "Module_Receiving",
                    "Dialogs",
                    "Dialog_Receiving_EditModeColumnChooser.xaml"
                )
            )
        );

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
