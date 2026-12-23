using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

/// <summary>
/// FR-032: completion, review-counter and quality messages take success, failure and warning from
/// the shared theme resources and state their status in words, so they stay readable in Light,
/// Dark and contrast themes.
/// </summary>
public sealed class View_Receiving_ThemeStatusTests
{
    // ── FR-032: completion details take success and failure from the theme brushes ──────────────

    [Fact]
    public void CompletionMessages_ShouldTakeSuccessAndFailureFromTheThemeBrushes_ForEachCompletionOutcome()
    {
        var content = ReadView("View_Receiving_Workflow.xaml");

        Regex
            .Matches(
                content,
                @"Foreground=""\{ThemeResource SystemFillColorSuccessBrush\}""\s+Text=""\{x:Bind ViewModel\.CompletionSavedText"
            )
            .Count.Should()
            .BeGreaterThanOrEqualTo(2, "every saved outcome takes success from the shared theme brush");
        Regex
            .Matches(
                content,
                @"Foreground=""\{ThemeResource SystemFillColorCriticalBrush\}""\s+Text=""\{x:Bind ViewModel\.CompletionFailedText"
            )
            .Count.Should()
            .BeGreaterThanOrEqualTo(2, "every failed outcome takes failure from the shared critical brush");
        Regex
            .Matches(
                content,
                @"Foreground=""\{ThemeResource SystemFillColorCriticalBrush\}""\s+Text=""\{x:Bind ViewModel\.LastSaveResult\.(?:LabelDataErrorMessage|DatabaseErrorMessage)"
            )
            .Count.Should()
            .Be(2, "the failure reasons use the shared critical brush");
        LiteralColourAttributes(content)
            .Should()
            .BeEmpty("completion colours come from the shared theme resources");
    }

    // ── FR-032: the review counter uses the paired palette brushes and words ────────────────────

    [Fact]
    public void ReviewCounter_ShouldUseThePairedAccentBrushesAndWordedStatus_ForEachEntryPosition()
    {
        var content = ReadView("View_Receiving_Review.xaml");

        content
            .Should()
            .Contain(
                "Background=\"{StaticResource ReceivingAccentBrush}\"",
                "the review counter keeps the module accent surface"
            );
        Regex
            .Matches(content, @"Foreground=""\{StaticResource OnAccentForegroundBrush\}""")
            .Count.Should()
            .Be(2, "the counter icon and its words use the matched accent foreground");
        content
            .Should()
            .NotContain("Foreground=\"White\"", "the counter must not force a literal white");
        content
            .Should()
            .Contain(
                "AutomationProperties.Name=\"{x:Bind ViewModel.ReviewCounterStatusText, Mode=OneWay}\"",
                "the counter states its position in words"
            );
        LiteralColourAttributes(content)
            .Should()
            .BeEmpty("Review status colours come from the theme and palette resources");

        var viewModel = CreateReviewViewModel();
        viewModel.ReviewEntryLabelText = "Entry";
        viewModel.ReviewOfLabelText = "of";
        viewModel.Loads = new ObservableCollection<Model_ReceivingLoad>(
            [new Model_ReceivingLoad(), new Model_ReceivingLoad(), new Model_ReceivingLoad()]
        );
        viewModel.CurrentEntryIndex = 1;
        var changedProperties = new List<string?>();
        viewModel.PropertyChanged += (_, args) => changedProperties.Add(args.PropertyName);

        viewModel.NextEntryCommand.Execute(null);

        ReadReviewCounterStatus(viewModel).Should().Be("Entry 3 of 3");
        changedProperties.Should().Contain("ReviewCounterStatusText");
    }

    // ── FR-032: quality and lot warnings use the shared themed warning template ──────────────────

    [Fact]
    public void QualityMessages_ShouldUseTheSharedThemedWarningTemplate_ForEachQualitySurface()
    {
        var partSelection = ReadView("View_Receiving_PartSelection.xaml");
        var qualityHoldWarning = InfoBarContaining(partSelection, "ViewModel.QualityHoldText");

        qualityHoldWarning.Should().Contain("Severity=\"Warning\"");
        qualityHoldWarning.Should().Contain("Title=\"Quality hold\"");
        qualityHoldWarning
            .Should()
            .Contain("Message=\"{x:Bind ViewModel.QualityHoldText, Mode=OneWay}\"");
        qualityHoldWarning
            .Should()
            .Contain("IsOpen=\"{x:Bind ViewModel.HasQualityHold, Mode=OneWay}\"");
        LiteralColourAttributes(qualityHoldWarning)
            .Should()
            .BeEmpty("the quality warning takes its colours from the shared warning template");

        var review = ReadView("View_Receiving_Review.xaml");
        var lotWarning = InfoBarContaining(review, "ViewModel.LotMarkingNeedsText");

        lotWarning.Should().Contain("Severity=\"Warning\"");
        lotWarning.Should().Contain("Title=\"Colored symbol needed\"");
        lotWarning
            .Should()
            .Contain("Style=\"{StaticResource BodyTextBlockStyle}\"", "the warning copy uses the shared body style");
        LiteralColourAttributes(lotWarning)
            .Should()
            .BeEmpty("the lot warning takes its colours from the shared warning template");
    }

    // ── FR-032: status is readable in words in Light, Dark and contrast themes ──────────────────

    [Fact]
    public void StatusMessages_ShouldStateTheirOutcomeInWordsAndThemeBrushes_ForEachThemeVariant()
    {
        var workflow = ReadView("View_Receiving_Workflow.xaml");
        workflow.Should().Contain("ViewModel.CompletionSuccessTitleText");
        workflow.Should().Contain("ViewModel.CompletionFailureTitleText");
        workflow.Should().Contain("ViewModel.CompletionSavedText");
        workflow.Should().Contain("ViewModel.CompletionFailedText");
        workflow.Should().Contain("ViewModel.LastSaveResult.LabelDataErrorMessage");
        workflow.Should().Contain("ViewModel.LastSaveResult.DatabaseErrorMessage");

        var review = ReadView("View_Receiving_Review.xaml");
        review.Should().Contain("ViewModel.ReviewEntryLabelText");
        review.Should().Contain("ViewModel.ReviewOfLabelText");
        review.Should().Contain("ViewModel.DisplayIndex");
        review.Should().Contain("ViewModel.Loads.Count");

        var partSelection = ReadView("View_Receiving_PartSelection.xaml");
        partSelection.Should().Contain("Title=\"Quality hold\"");
        partSelection.Should().Contain("ViewModel.QualityHoldText");

        LiteralColourAttributes(workflow)
            .Should()
            .BeEmpty("Light, Dark and contrast themes resolve the completion colours from ThemeResource");
        LiteralColourAttributes(review)
            .Should()
            .BeEmpty("Light, Dark and contrast themes resolve the review colours from ThemeResource");
    }

    private static ViewModel_Receiving_Review CreateReviewViewModel()
    {
        var settings = new Mock<IService_ReceivingSettings>();
        settings
            .Setup(service => service.GetStringAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(
                (string key, int? _) =>
                    key switch
                    {
                        ReceivingSettingsKeys.UiText.ReviewEntryLabel => "Entry",
                        ReceivingSettingsKeys.UiText.ReviewOfLabel => "of",
                        _ => string.Empty,
                    }
            );
        settings
            .Setup(service => service.GetBoolAsync(It.IsAny<string>(), It.IsAny<int?>()))
            .ReturnsAsync(false);

        return new ViewModel_Receiving_Review(
            new Mock<IService_ReceivingWorkflow>().Object,
            new Mock<IService_ReceivingValidation>().Object,
            new Mock<IService_Help>().Object,
            new Mock<IService_Window>().Object,
            settings.Object,
            new Mock<IService_Tool_LotMarking>().Object,
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Notification>().Object
        );
    }

    private static string? ReadReviewCounterStatus(ViewModel_Receiving_Review viewModel)
    {
        var property = typeof(ViewModel_Receiving_Review).GetProperty("ReviewCounterStatusText");
        return property?.GetValue(viewModel) as string;
    }

    private static List<string> LiteralColourAttributes(string xaml) =>
        Regex
            .Matches(
                xaml,
                @"(?<property>Foreground|Background|BorderBrush|Fill|Color)=""(?<value>[^""]*)"""
            )
            .Where(match => match.Groups["value"].Value.StartsWith('{') is false)
            .Select(match => match.Value)
            .ToList();

    private static string InfoBarContaining(string xaml, string needle)
    {
        foreach (System.Text.RegularExpressions.Match start in Regex.Matches(xaml, "<InfoBar\\b"))
        {
            var openEnd = xaml.IndexOf('>', start.Index);
            if (openEnd < 0)
            {
                continue;
            }

            string block;
            if (openEnd > start.Index && xaml[openEnd - 1] == '/')
            {
                block = xaml[start.Index..(openEnd + 1)];
            }
            else
            {
                var close = xaml.IndexOf("</InfoBar>", openEnd, StringComparison.Ordinal);
                block = close < 0
                    ? xaml[start.Index..(openEnd + 1)]
                    : xaml[start.Index..(close + "</InfoBar>".Length)];
            }

            if (block.Contains(needle, StringComparison.Ordinal))
            {
                return block;
            }
        }

        return string.Empty;
    }

    private static string ReadView(string fileName) =>
        File.ReadAllText(FindRepoFile(Path.Combine("Module_Receiving", "Views", fileName)));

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
