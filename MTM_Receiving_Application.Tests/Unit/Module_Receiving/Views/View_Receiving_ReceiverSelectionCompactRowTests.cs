using System;
using System.IO;
using System.Text.RegularExpressions;
using FluentAssertions;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_ReceiverSelectionCompactRowTests
{
    private static readonly string[] s_trimmedBindings =
    [
        "ReceiverNumber",
        "PONumber",
        "POLineNumber",
        "PartNumber",
    ];

    [Fact]
    public void ReceivingCompactState_ShouldSwitchTheHeaderAndRowTogether_WhenTheViewIsCompact()
    {
        var content = ReadViewXml();
        var state = Slice(
            content,
            "<VisualState x:Name=\"ReceivingCompactState\">",
            "</VisualState>"
        );

        state
            .Should()
            .Contain("Target=\"ReceiverWideHeader.Visibility\" Value=\"Collapsed\"");
        state
            .Should()
            .Contain("Target=\"ReceiverCompactHeader.Visibility\" Value=\"Visible\"");
        state.Should().Contain("Target=\"ReceiverList.Visibility\" Value=\"Collapsed\"");
        state.Should().Contain("Target=\"ReceiverCompactList.Visibility\" Value=\"Visible\"");

        OpeningTag(content, "ReceiverCompactHeader")
            .Should()
            .Contain("Visibility=\"Collapsed\"", "the default layout is the wide one");
        OpeningTag(content, "ReceiverCompactList")
            .Should()
            .Contain("Visibility=\"Collapsed\"", "the default layout is the wide one");
    }

    [Fact]
    public void ReceiverCompactRow_ShouldShowReceiverAndPoLineFirst_WithThePartNumberSecond()
    {
        var compact = ListBlock(ReadViewXml(), "ReceiverCompactList");

        var indices = new[]
        {
            compact.IndexOf("{x:Bind ReceiverNumber}", StringComparison.Ordinal),
            compact.IndexOf("{x:Bind PONumber}", StringComparison.Ordinal),
            compact.IndexOf("{x:Bind POLineNumber}", StringComparison.Ordinal),
            compact.IndexOf("{x:Bind PartNumber}", StringComparison.Ordinal),
        };

        indices.Should().OnlyContain(index => index >= 0);
        indices.Should().BeInAscendingOrder("receiver and PO/line come first, part number second");
    }

    [Fact]
    public void ReceiverCompactRow_ShouldTrimTheIdentifiersWithExplicitEllipsis_OnEveryLine()
    {
        var compact = ListBlock(ReadViewXml(), "ReceiverCompactList");

        foreach (var binding in s_trimmedBindings)
        {
            Regex
                .IsMatch(
                    compact,
                    "<TextBlock(?=[^>]*Text=\"\\{x:Bind "
                        + binding
                        + "\\}\")(?=[^>]*TextTrimming=\"CharacterEllipsis\")[^>]*>"
                )
                .Should()
                .BeTrue($"the {binding} text needs explicit character-ellipsis trimming");
        }
    }

    [Fact]
    public void PartNumberTextBlock_ShouldCarryAToolTipAndAnAccessibleName_ForTheCompactRow()
    {
        var compact = ListBlock(ReadViewXml(), "ReceiverCompactList");
        var partNumberBlock = Regex
            .Match(
                compact,
                "<TextBlock(?=[^>]*Text=\"\\{x:Bind PartNumber\\}\")[^>]*>",
                RegexOptions.Singleline
            )
            .Value;

        partNumberBlock.Should().NotBeEmpty();
        partNumberBlock
            .Should()
            .Contain("shared:TooltipBehavior.FallbackText=\"{x:Bind PartNumber}\"");
        partNumberBlock
            .Should()
            .Contain("AutomationProperties.Name=\"{x:Bind PartNumber}\"");
    }

    [Fact]
    public void ReceiverCompactRow_ShouldMoveTheEstimatesIntoAnExpandableRow_ForKeyboardUsers()
    {
        var compact = ListBlock(ReadViewXml(), "ReceiverCompactList");
        var expanderIndex = compact.IndexOf("<Expander", StringComparison.Ordinal);

        expanderIndex.Should().BeGreaterThan(0, "the estimates sit in an Expander row");
        var expanderTag = Regex.Match(compact[expanderIndex..], "<Expander[^>]*>").Value;
        expanderTag
            .Should()
            .Contain("AutomationProperties.Name=\"Expand this row for estimates\"");

        var beforeExpander = compact[..expanderIndex];
        beforeExpander.Should().NotContain("AveragePerPackageDisplay");
        beforeExpander.Should().NotContain("EstimatedRemainingDisplay");

        var fromExpander = compact[expanderIndex..];
        fromExpander.Should().Contain("{x:Bind AveragePerPackageDisplay}");
        fromExpander.Should().Contain("{x:Bind EstimatedRemainingDisplay}");
    }

    [Fact]
    public void ReceiverLists_ShouldBindTheSelectableRowGate_FromTheViewModel()
    {
        var content = ReadViewXml();
        var wide = ListBlock(content, "ReceiverList");
        var compact = ListBlock(content, "ReceiverCompactList");

        wide.Should().Contain("IsEnabled=\"{x:Bind ViewModel.CanSelectRows, Mode=OneWay}\"");
        compact.Should().Contain("IsEnabled=\"{x:Bind ViewModel.CanSelectRows, Mode=OneWay}\"");
    }

    private static string ListBlock(string content, string listName)
    {
        var nameIndex = content.IndexOf($"x:Name=\"{listName}\"", StringComparison.Ordinal);
        nameIndex.Should().BeGreaterThanOrEqualTo(0, $"the view declares {listName}");

        var start = content.LastIndexOf("<ListView", nameIndex, StringComparison.Ordinal);
        var end = content.IndexOf("</ListView>", nameIndex, StringComparison.Ordinal);

        start.Should().BeGreaterThanOrEqualTo(0);
        end.Should().BeGreaterThan(nameIndex);
        return content[start..end];
    }

    private static string OpeningTag(string content, string elementName)
    {
        var match = Regex.Match(
            content,
            "<\\w+[^>]*x:Name=\"" + elementName + "\"[^>]*>",
            RegexOptions.Singleline
        );
        match.Success.Should().BeTrue($"the view declares {elementName}");
        return match.Value;
    }

    private static string Slice(string content, string startMarker, string endMarker)
    {
        var start = content.IndexOf(startMarker, StringComparison.Ordinal);
        start.Should().BeGreaterThanOrEqualTo(0, $"{startMarker} is declared");
        var end = content.IndexOf(endMarker, start, StringComparison.Ordinal);
        end.Should().BeGreaterThan(start);
        return content[start..end];
    }

    private static string ReadViewXml() =>
        File.ReadAllText(
            FindRepoFile(
                Path.Combine(
                    "Module_Receiving",
                    "Views",
                    "View_Receiving_ReceiverSelection.xaml"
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
