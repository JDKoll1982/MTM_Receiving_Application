using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Views;

/// <summary>
/// Every help button in the application is the same button: the shared square style, and the shared
/// circled question mark. The rule was applied across twenty-two views by hand, so it is guarded here —
/// a new page that draws its own help button, or an old one that regrows its own size, fails the suite
/// rather than waiting for someone to notice a squat icon beside a row of normal buttons.
/// </summary>
public sealed class HelpButtonUsageTests
{
    /// <summary>A help button's opening tag, matched across the lines its attributes take.</summary>
    private static readonly Regex s_buttonTag = new(
        "<Button\\b(?:(?!>).)*?(?:OnHelpClick|TooltipBehavior\\.FallbackText=\"Help\"|x:Name=\"HelpButton\")(?:(?!>).)*?>",
        RegexOptions.Compiled | RegexOptions.Singleline
    );

    private static readonly string[] s_retiredHelpGlyphs = ["&#xE946;", "&#xE897;"];

    /// <summary>Folders holding build output: their XAML copies are stale and would be scanned as views.</summary>
    private static readonly string[] s_buildFolders =
    [
        "\\bin\\",
        "\\obj\\",
        "\\artifacts\\",
        "\\.git\\",
        "\\.vs\\",
        "\\node_modules\\",
        "\\TestResults\\",
    ];

    [Fact]
    public void EveryHelpButton_ShouldUseTheSharedStyleAndGlyph_WhenTheViewsAreScanned()
    {
        var offenders = new List<string>();
        var scanned = 0;

        foreach (var file in XamlFiles())
        {
            var text = File.ReadAllText(file);
            var name = Path.GetFileName(file);

            foreach (Match button in s_buttonTag.Matches(text))
            {
                scanned++;

                var start = button.Index + button.Length;
                var end = text.IndexOf("</Button>", start, StringComparison.Ordinal);
                var inner = end > start ? text[start..end] : string.Empty;

                if (!button.Value.Contains("HelpButtonStyle", StringComparison.Ordinal))
                {
                    offenders.Add($"{name}: a help button without HelpButtonStyle");
                }

                if (!inner.Contains("{StaticResource HelpGlyph}", StringComparison.Ordinal))
                {
                    offenders.Add($"{name}: a help button without the shared HelpGlyph");
                }
            }
        }

        offenders.Should().BeEmpty("every help button is the same square with the same glyph");
        scanned.Should().BeGreaterThanOrEqualTo(20, "the library of views is scanned, so a broken scan cannot pass");
    }

    [Fact]
    public void NoView_ShouldDrawAnOldHelpGlyph_WhenTheViewsAreScanned()
    {
        // E946 and E897 were the two help glyphs before the shared one; a help button still drawing either
        // is one the operator would see at a different shape from the rest. Other icons may still use those
        // code points — only a help button wearing one is wrong.
        var offenders = new List<string>();

        foreach (var file in XamlFiles())
        {
            var text = File.ReadAllText(file);

            foreach (Match button in s_buttonTag.Matches(text))
            {
                foreach (var retired in s_retiredHelpGlyphs)
                {
                    if (button.Value.Contains(retired, StringComparison.OrdinalIgnoreCase))
                    {
                        offenders.Add($"{Path.GetFileName(file)}: {retired}");
                    }
                }
            }
        }

        offenders.Should().BeEmpty("the help glyph is HelpGlyph now");
    }

    [Fact]
    public void NoView_ShouldDefineItsOwnHelpButtonStyle_WhenTheViewsAreScanned()
    {
        // A page-local style with the same key wins over the application one, so a copy left behind in a
        // dialog would quietly keep that dialog's help button at its own size. The one home is exempt.
        var offenders = XamlFiles()
            .Where(file =>
                File.ReadAllText(file).Contains("<Style x:Key=\"HelpButtonStyle\"", StringComparison.Ordinal)
                && !file.EndsWith(Path.Combine("Module_Core", "Themes", "HelpButton.xaml"), StringComparison.OrdinalIgnoreCase)
            )
            .Select(file => Path.GetFileName(file))
            .ToList();

        offenders.Should().BeEmpty("the one HelpButtonStyle lives in Module_Core/Themes/HelpButton.xaml");
    }

    [Fact]
    public void PrintControl_ShouldOfferNoHelpButton_WhenThePrintingHelpMovedToThePreview()
    {
        // Help for printing is read in the preview, over the pages it explains. A help button left beside
        // the print buttons is a second one the operator has to guess between.
        var printControl = ReadView("Module_Shared", "Views", "Controls", "Control_Shared_PrintControl.xaml");
        var preview = ReadView("Module_Shared", "Views", "View_Shared_PrintPreviewWindow.xaml");

        s_buttonTag.Matches(printControl).Should().BeEmpty("the print control's buttons are print only");
        s_buttonTag
            .Matches(preview)
            .Should()
            .ContainSingle("the preview is where printing help is offered")
            .Which.Value.Should()
            .Contain("Click=\"OnHelpClick\"");
    }

    private static string ReadView(params string[] segments) =>
        File.ReadAllText(Path.Combine([FindRepositoryRoot(), .. segments]));

    private static IEnumerable<string> XamlFiles() =>
        Directory
            .EnumerateFiles(FindRepositoryRoot(), "*.xaml", SearchOption.AllDirectories)
            .Where(file =>
                !s_buildFolders.Any(folder =>
                    file.Contains(folder, StringComparison.OrdinalIgnoreCase)
                )
            );

    private static string FindRepositoryRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);

        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "MainWindow.xaml")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new DirectoryNotFoundException(
            "The repository root could not be found from the test output folder."
        );
    }
}
