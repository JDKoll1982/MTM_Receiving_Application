using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Services.Help;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Views;

public sealed class View_Receiving_TooltipUsageTests
{
    private static readonly Regex s_helpKeyPattern = new(
        @"GetTooltip\('([^']+)'\)",
        RegexOptions.Compiled
    );

    private static readonly Regex s_literalTooltipPattern = new(
        @"ToolTipService\.ToolTip=""[^{]",
        RegexOptions.Compiled
    );

    [Fact]
    public void ToolTipService_ShouldBindToTheHelpService_ForEachTooltipInModuleReceivingXaml()
    {
        var literals = ReceivingXamlFiles()
            .SelectMany(path =>
                s_literalTooltipPattern
                    .Matches(File.ReadAllText(path))
                    .Select(match => $"{Path.GetFileName(path)}: {match.Value}")
            )
            .ToList();

        literals.Should().BeEmpty("every tooltip text must come from the help service");
    }

    [Fact]
    public void GetTooltip_ShouldResolveToContent_ForEachHelpKeyUsedInModuleReceivingXaml()
    {
        var help = CreateHelpService();

        var keys = ReceivingXamlFiles()
            .SelectMany(path =>
                s_helpKeyPattern
                    .Matches(File.ReadAllText(path))
                    .Select(match => match.Groups[1].Value)
            )
            .Distinct()
            .ToList();

        keys.Should().NotBeEmpty("the views bind tooltips by help key");

        var unresolved = keys
            .Where(key => string.IsNullOrWhiteSpace(help.GetTooltip(key)))
            .ToList();

        unresolved.Should().BeEmpty("a missing key renders an empty tooltip");
    }

    private static IService_Help CreateHelpService() =>
        new Service_Help(
            new Mock<IService_Window>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_Dispatcher>().Object,
            new Mock<IServiceProvider>().Object
        );

    private static IEnumerable<string> ReceivingXamlFiles() =>
        Directory.EnumerateFiles(
            FindRepoFile("Module_Receiving"),
            "*.xaml",
            SearchOption.AllDirectories
        );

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
