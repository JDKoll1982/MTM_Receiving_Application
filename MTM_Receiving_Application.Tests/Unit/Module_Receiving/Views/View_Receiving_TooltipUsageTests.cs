using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using System.Xml.Linq;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Services.Help;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_TooltipUsageTests
{
    private const string ToolTipServiceAttributeName = "ToolTipService.ToolTip";
    private const string ToolTipSetAttributeName = "ToolTipService.SetToolTip";
    private const string ResourceKeyAttributeName = "TooltipBehavior.ResourceKey";
    private const string FallbackTextAttributeName = "TooltipBehavior.FallbackText";

    private static readonly Regex s_helpKeyPattern = new(
        @"GetTooltip\('([^']+)'\)",
        RegexOptions.Compiled
    );

    [Fact]
    public void ToolTipService_ShouldBindToTheHelpService_ForEachTooltipInModuleReceivingXaml()
    {
        var literals = EnumerateTooltipAttributes()
            .Where(site => IsLiteralOperatorText(site.AttributeName, site.Value))
            .Select(site => $"{Path.GetFileName(site.FilePath)}: {site.AttributeName}={site.Value}")
            .ToList();

        literals.Should().BeEmpty("every tooltip text must come from the help service");
    }

    [Fact]
    public void GetTooltip_ShouldResolveToContent_ForEachHelpKeyUsedInModuleReceivingXaml()
    {
        var help = CreateHelpService();

        var keys = EnumerateStaticHelpKeys().Distinct().ToList();

        keys.Should().NotBeEmpty("the views bind tooltips by help key");
        ReceivingXamlFiles().Should().NotBeEmpty("the receiving views are present");

        var unresolved = keys
            .Where(key => string.IsNullOrWhiteSpace(help.GetTooltip(key)))
            .ToList();

        unresolved.Should().BeEmpty("a missing key renders an empty tooltip");
    }

    [Fact]
    public void GetHelpContent_ShouldHaveTitle_ForEachAuthoredHelpKeyUsedInModuleReceivingXaml()
    {
        var help = CreateHelpService();

        var missingTitles = EnumerateStaticHelpKeys()
            .Where(key => string.IsNullOrWhiteSpace(help.GetHelpContent($"Tooltip.{key}")?.Title))
            .ToList();

        missingTitles.Should().BeEmpty("Receiving authored tooltips render the rich card");
    }

    [Fact]
    public void TooltipBehavior_ShouldOwnTheTooltipAlone_ForEachTooltipElementInModuleReceivingXaml()
    {
        var offenders = new List<string>();

        foreach (var path in ReceivingXamlFiles())
        {
            var document = LoadXaml(path);

            foreach (var element in document.Descendants())
            {
                var attributeNames = element
                    .Attributes()
                    .Select(attribute => attribute.Name.LocalName)
                    .ToList();

                var hasNativeTooltip = attributeNames.Any(name =>
                    name is ToolTipServiceAttributeName or ToolTipSetAttributeName
                );
                var hasBehaviorTooltip = attributeNames.Any(name =>
                    name is ResourceKeyAttributeName or FallbackTextAttributeName
                );

                if (hasNativeTooltip && hasBehaviorTooltip)
                {
                    offenders.Add(
                        $"{Path.GetFileName(path)}: {element.Name.LocalName} declares both a native tooltip and TooltipBehavior"
                    );
                }
            }
        }

        offenders.Should().BeEmpty("a control must have one tooltip owner");
    }

    private static bool IsLiteralOperatorText(string attributeName, string value)
    {
        if (attributeName == ResourceKeyAttributeName)
        {
            return false;
        }

        return !IsMarkupExtension(value);
    }

    private static IEnumerable<string> EnumerateStaticHelpKeys()
    {
        var keys = new HashSet<string>(StringComparer.Ordinal);

        foreach (var site in EnumerateTooltipAttributes())
        {
            if (site.AttributeName == ResourceKeyAttributeName)
            {
                if (!IsMarkupExtension(site.Value))
                {
                    keys.Add(site.Value.Trim());
                }

                continue;
            }

            foreach (System.Text.RegularExpressions.Match match in s_helpKeyPattern.Matches(site.Value))
            {
                keys.Add(match.Groups[1].Value);
            }
        }

        return keys;
    }

    private static IEnumerable<(string FilePath, string AttributeName, string Value)> EnumerateTooltipAttributes()
    {
        foreach (var path in ReceivingXamlFiles())
        {
            var document = LoadXaml(path);

            foreach (var attribute in document.Descendants().Attributes())
            {
                var name = attribute.Name.LocalName;

                if (
                    name
                    is ToolTipServiceAttributeName
                        or ToolTipSetAttributeName
                        or ResourceKeyAttributeName
                        or FallbackTextAttributeName
                )
                {
                    yield return (path, name, attribute.Value);
                }
            }
        }
    }

    private static bool IsMarkupExtension(string value) =>
        value.TrimStart().StartsWith('{');

    private static XDocument LoadXaml(string path) => XDocument.Load(path);

    private static IService_Help CreateHelpService() =>
        new Service_Help(
            new Mock<IService_Window>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Dispatcher>().Object,
            new Mock<IServiceProvider>().Object
        );

    private static IReadOnlyList<string> ReceivingXamlFiles() =>
        Directory
            .EnumerateFiles(
                FindRepoFile("Module_Receiving"),
                "*.xaml",
                SearchOption.AllDirectories
            )
            .ToList();

    private static string FindRepoFile(string relativePath)
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            var candidate = Path.Combine(directory.FullName, relativePath);
            if (File.Exists(candidate) || Directory.Exists(candidate))
            {
                return candidate;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            $"Could not find {relativePath} walking up from {AppContext.BaseDirectory}"
        );
    }
}
