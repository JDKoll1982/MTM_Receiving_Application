using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

/// <summary>
/// FR-033: every guided workflow step uses the same host-owned page inset with no competing
/// per-page padding, so the header and first field stay put between steps.
/// </summary>
public sealed class View_Receiving_WorkflowInsetTests
{
    private static readonly HashSet<int> s_spacingLadder = [0, 4, 8, 12, 16, 24, 32, 40, 48];

    private static readonly string[] s_stepHostNames =
    [
        "ManualEntryHost",
        "EditModeHost",
        "POEntryHost",
        "ReceiverSelectionHost",
        "PartSelectionHost",
        "LoadEntryHost",
        "WeightQuantityHost",
        "HeatLotHost",
        "PackageTypeHost",
        "ReviewHost",
    ];

    private static readonly string[] s_guidedStepViews =
    [
        "POEntry",
        "ReceiverSelection",
        "PartSelection",
        "LoadEntry",
        "WeightQuantity",
        "HeatLot",
        "PackageType",
        "Review",
        "ManualEntry",
        "EditMode",
    ];

    [Fact]
    public void WorkflowHost_ShouldOwnThePageInset_ForEachGuidedStepHost()
    {
        var workflow = File.ReadAllText(FindRepoFile(StepPath("Workflow")));
        var hostGrid = ElementBlock(workflow, "ReceivingWorkflowContentGrid");

        hostGrid.Should().NotBeEmpty("the workflow content grid is the shared host");
        hostGrid
            .Should()
            .Contain(
                "Margin=\"{StaticResource PaddingSection}\"",
                "the host owns the single page inset"
            );

        foreach (var host in s_stepHostNames)
        {
            hostGrid
                .Should()
                .Contain($"x:Name=\"{host}\"", $"{host} is hosted inside the shared page inset");
        }
    }

    [Fact]
    public void WorkflowVisualStates_ShouldUseOnScaleInsets_ForEachReceivingAdaptiveState()
    {
        var workflow = File.ReadAllText(FindRepoFile(StepPath("Workflow")));
        var insets = Regex.Matches(
            workflow,
            @"<Setter\s+Target=""ReceivingWorkflowContentGrid\.(?:Margin|Padding)""\s+Value=""(?<value>[^""]+)"""
        );

        insets.Should().NotBeEmpty("the host adapts the page inset for compact and wide states");

        foreach (Match inset in insets)
        {
            var values = inset
                .Groups["value"]
                .Value.Split(',')
                .Select(value => int.TryParse(value.Trim(), out var number) ? number : -1);

            values
                .Should()
                .OnlyContain(
                    value => s_spacingLadder.Contains(Math.Abs(value)),
                    "the host inset uses the shared spacing ladder"
                );
        }
    }

    [Fact]
    public void GuidedStepViews_ShouldNotAddCompetingPagePadding_ForEachGuidedStep()
    {
        foreach (var step in s_guidedStepViews)
        {
            var document = XDocument.Load(FindRepoFile(StepPath(step)));
            var contentRoot = ContentRoot(document);

            contentRoot
                .Attributes()
                .Should()
                .NotContain(
                    attribute =>
                        attribute.Name.LocalName == "Padding"
                        || attribute.Name.LocalName == "Margin",
                    $"{step} leaves the page inset to the host"
                );

            var rootName = contentRoot
                .Attributes()
                .FirstOrDefault(attribute => attribute.Name.LocalName == "Name")
                ?.Value;

            if (string.IsNullOrWhiteSpace(rootName))
            {
                continue;
            }

            document
                .Descendants()
                .Where(element => element.Name.LocalName == "Setter")
                .Select(element => element.Attribute("Target")?.Value)
                .Where(target =>
                    target is not null
                    && (
                        target.StartsWith($"{rootName}.Padding", StringComparison.Ordinal)
                        || target.StartsWith($"{rootName}.Margin", StringComparison.Ordinal)
                    )
                )
                .Should()
                .BeEmpty($"{step} must not resize its own page inset");
        }
    }

    [Fact]
    public void GuidedStepCodeBehind_ShouldNotAddCompetingPagePadding_ForEachGuidedStep()
    {
        foreach (var step in s_guidedStepViews)
        {
            var codeBehind = Path.ChangeExtension(FindRepoFile(StepPath(step)), ".xaml.cs");
            if (File.Exists(codeBehind) is false)
            {
                continue;
            }

            var source = File.ReadAllText(codeBehind);

            Regex
                .IsMatch(source, @"\.(?:Padding|Margin)\s*=")
                .Should()
                .BeFalse($"{step} leaves the page inset to the host");
            source
                .Should()
                .NotContain(
                    "GetReceivingContentPadding",
                    $"{step} must not add its own adaptive page padding"
                );
        }
    }

    private static XElement ContentRoot(XDocument document)
    {
        var root = document.Root ?? throw new InvalidOperationException("XAML has no root");
        return root
                .Elements()
                .FirstOrDefault(element => element.Name.LocalName.Contains('.') is false)
            ?? throw new InvalidOperationException(
                $"The {Path.GetFileName(document.BaseUri)} view has no content root"
            );
    }

    private static string ElementBlock(string xaml, string elementName)
    {
        var start = Regex.Match(
            xaml,
            $@"<[A-Za-z]+\s[^>]*x:Name=""{Regex.Escape(elementName)}"""
        );
        if (start.Success is false)
        {
            return string.Empty;
        }

        var openEnd = xaml.IndexOf('>', start.Index);
        if (openEnd < 0)
        {
            return string.Empty;
        }

        var tagName = Regex.Match(xaml[start.Index..], @"<(?<name>[A-Za-z]+)").Groups["name"].Value;
        var close = xaml.IndexOf($"</{tagName}>", openEnd, StringComparison.Ordinal);
        return close < 0
            ? xaml[start.Index..(openEnd + 1)]
            : xaml[start.Index..(close + tagName.Length + 3)];
    }

    private static string StepPath(string step) =>
        Path.Combine("Module_Receiving", "Views", $"View_Receiving_{step}.xaml");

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
