using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using FluentAssertions;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Views;

/// <summary>
/// Every date range in the app is the same flyout: labelled start and end boxes, the five shared quick
/// picks, and one full-width apply button. The flyout used to be shaped by each page — one had a title, one
/// a footer, one a "Use Today" second button, three of them their own preset row — so the same filter was
/// read in four different ways. The shape is fixed in the shared control now, and these guards keep a page
/// from growing its own again.
/// </summary>
public sealed class DateRangeFlyoutUsageTests
{
    /// <summary>A flyout element's opening tag, matched across the lines its attributes take.</summary>
    private static readonly Regex s_flyoutTag = new(
        "<(?:[A-Za-z0-9_]+:)?Control_Shared_DateRangeFlyout(?=[\\s/>])[^>]*>",
        RegexOptions.Compiled | RegexOptions.Singleline
    );

    [Fact]
    public void EveryDateRangeFlyout_ShouldUseTheSharedShape_WhenTheViewsAreScanned()
    {
        var offenders = new List<string>();
        var scanned = 0;

        foreach (var file in XamlFiles())
        {
            foreach (Match flyout in s_flyoutTag.Matches(File.ReadAllText(file)))
            {
                scanned++;

                foreach (var attribute in s_offShapeAttributes)
                {
                    if (flyout.Value.Contains($"{attribute}=", StringComparison.Ordinal))
                    {
                        offenders.Add($"{Path.GetFileName(file)}: sets {attribute}");
                    }
                }
            }
        }

        offenders
            .Should()
            .BeEmpty("the labels, the quick picks and the apply button belong to the shared control");
        scanned.Should().BeGreaterThanOrEqualTo(13, "every date filter in the app is scanned, so a broken scan cannot pass");
    }

    [Fact]
    public void DateRangeFlyout_ShouldOfferTheFiveSharedQuickPicks_WhenTheControlIsDrawn()
    {
        var picks = File.ReadAllText(
            Path.Combine(FindRepositoryRoot(), "Module_Shared", "Views", "Controls", "Control_Shared_DateRangePicks.xaml")
        );
        var flyout = File.ReadAllText(
            Path.Combine(FindRepositoryRoot(), "Module_Shared", "Views", "Controls", "Control_Shared_DateRangeFlyout.xaml")
        );

        foreach (var preset in new[] { "Today", "Yesterday", "Week", "Quarter", "All" })
        {
            picks.Should().Contain($"Tag=\"{preset}\"", "the quick picks are the same on every page");
        }

        picks
            .Should()
            .Contain("Click=\"PresetButton_Click\"", "a pick fills the dates rather than applying them");

        flyout
            .Should()
            .Contain("Control_Shared_DateRangePicks", "the flyout draws the shared row, not a copy of it");
        flyout.Should().NotContain("Tag=\"Today\"", "a second copy of the picks would drift from the first");
        flyout
            .Should()
            .Contain("Style=\"{StaticResource AccentButtonStyle}\"", "one apply button, across the full width");
    }

    /// <summary>
    /// The attributes a page is not allowed to set: a second shape for the heading, a caption, a second
    /// action, or a different wording on the apply button.
    /// </summary>
    private static readonly string[] s_offShapeAttributes =
    [
        "ApplyButtonText",
        "FooterText",
        "SecondaryButtonText",
        "SecondaryCommand",
        "Title",
    ];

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
    public void DateRangeFlyout_ShouldFitInsideItsPopup_WhenTheWidthIsHeld()
    {
        // A FlyoutPresenter is capped at 456 by FlyoutThemeMaxWidth and spends 2 px on its border and 24 px
        // on its content padding, so a body wider than 430 gets a horizontal scroll bar instead of a wider
        // flyout - which is what a 440 px control did on every page that hosted it.
        var control = File.ReadAllText(
            Path.Combine(FindRepositoryRoot(), "Module_Shared", "Views", "Controls", "Control_Shared_DateRangeFlyout.xaml")
        );

        var minWidth = ReadWidth(control, "MinWidth");
        var maxWidth = ReadWidth(control, "MaxWidth");

        maxWidth.Should().BeLessThanOrEqualTo(430, "a wider flyout scrolls sideways");
        minWidth.Should().BeLessThanOrEqualTo(maxWidth, "the floor cannot exceed the ceiling");
    }

    private static double ReadWidth(string xaml, string attributeName)
    {
        var match = Regex.Match(
            xaml,
            $"\\b{attributeName}=\"(?<width>[0-9]+)\"",
            RegexOptions.CultureInvariant
        );

        match.Success.Should().BeTrue($"{attributeName} is stated on the flyout body");
        return double.Parse(match.Groups["width"].Value, CultureInfo.InvariantCulture);
    }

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
