using System.Drawing.Printing;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// Matching a saved paper and tray against what a driver actually offers. A driver spells media its own
/// way, so a setup that names "Letter" still finds the queue that calls the same sheet "8 1/2x11", while a
/// page that genuinely is not offered is left unmatched rather than guessed at (FR-061, FR-062).
/// </summary>
public sealed class Helper_PrinterMediaMatchTests
{
    private static Model_PrintSetup LetterSetup() =>
        new()
        {
            PaperName = "Letter",
            PaperWidthInches = 8.5f,
            PaperHeightInches = 11f,
        };

    [Fact]
    public void FindPaper_ShouldFindTheDriversSpelling_WhenTheSetupNamesLetter()
    {
        var offered = new[] { new PaperSize("8 1/2x11", 850, 1100) };

        var paper = Helper_PrinterMediaMatch.FindPaper(offered, LetterSetup());

        paper.Should().NotBeNull();
        paper!.PaperName.Should().Be("8 1/2x11");
    }

    [Fact]
    public void FindPaper_ShouldMatchTheNameIgnoringSpacing_WhenTheDriverWordsItDifferently()
    {
        var offered = new[] { new PaperSize("8 1/2 x 11", 850, 1100) };

        var paper = Helper_PrinterMediaMatch.FindPaper(
            offered,
            new Model_PrintSetup { PaperName = "8 1/2x11" }
        );

        paper.Should().NotBeNull();
        paper!.PaperName.Should().Be("8 1/2 x 11");
    }

    [Fact]
    public void FindPaper_ShouldPreferTheNamedPaper_WhenAnotherPaperHasTheSameSize()
    {
        var offered = new[]
        {
            new PaperSize("8 1/2x11", 850, 1100),
            new PaperSize("Letter", 850, 1100),
        };

        var paper = Helper_PrinterMediaMatch.FindPaper(offered, LetterSetup());

        paper.Should().NotBeNull();
        paper!.PaperName.Should().Be("Letter");
    }

    [Fact]
    public void FindPaper_ShouldFindNoPaper_WhenThePageIsNotOffered()
    {
        var offered = new[] { new PaperSize("4x6 Postcard", 400, 600) };

        var paper = Helper_PrinterMediaMatch.FindPaper(offered, LetterSetup());

        paper.Should().BeNull();
    }

    [Fact]
    public void FindPaper_ShouldIgnoreUnnamedEntries_WhenTheDriverPadsItsList()
    {
        var offered = new[] { new PaperSize(string.Empty, 0, 0) };

        var paper = Helper_PrinterMediaMatch.FindPaper(offered, LetterSetup());

        paper.Should().BeNull();
    }

    [Fact]
    public void FindSource_ShouldMatchTheTray_WhenTheNameDiffersOnlyInSpacing()
    {
        var offered = new[] { new PaperSource { SourceName = "Tray 1" } };

        var source = Helper_PrinterMediaMatch.FindSource(
            offered,
            new Model_PrintSetup { PaperSourceName = "Tray1" }
        );

        source.Should().NotBeNull();
        source!.SourceName.Should().Be("Tray 1");
    }

    [Fact]
    public void FindSource_ShouldFindNoTray_WhenTheTrayIsNotOffered()
    {
        var offered = new[] { new PaperSource { SourceName = "Tray 1" } };

        var source = Helper_PrinterMediaMatch.FindSource(
            offered,
            new Model_PrintSetup
            {
                PaperSourceName = "MTM No Such Tray",
                PaperSourceRawKind = 999,
            }
        );

        source.Should().BeNull();
    }

    [Fact]
    public void FindPaperType_ShouldMatchThePaperTypeByNameIgnoringSpacing_WhenTheSetupNamesIt()
    {
        var offered = new[]
        {
            new Model_PrinterPaperType("Thick 3", 260),
            new Model_PrinterPaperType("Thick 4", 262),
        };

        var paperType = Helper_PrinterMediaMatch.FindPaperType(
            offered,
            new Model_PrintSetup { PaperTypeName = "Thick  3" }
        );

        paperType.Should().NotBeNull();
        paperType!.RawKind.Should().Be(260);
    }

    [Fact]
    public void FindPaperType_ShouldMatchTheReprintedPaperTypeByRawKind_WhenTheDriverRenamesIt()
    {
        var offered = new[] { new Model_PrinterPaperType("Heavy Card Stock", 260) };

        var paperType = Helper_PrinterMediaMatch.FindPaperType(
            offered,
            new Model_PrintSetup { PaperTypeRawKind = 260 }
        );

        paperType.Should().NotBeNull();
        paperType!.Name.Should().Be("Heavy Card Stock");
    }

    [Fact]
    public void FindPaperType_ShouldReturnNull_WhenThePrinterDoesNotOfferIt()
    {
        var offered = new[] { new Model_PrinterPaperType("Thick 3", 260) };

        var paperType = Helper_PrinterMediaMatch.FindPaperType(
            offered,
            new Model_PrintSetup { PaperTypeName = "Transparency", PaperTypeRawKind = 999 }
        );

        paperType.Should().BeNull();
    }

    [Fact]
    public void FindSource_ShouldFindNoTray_WhenTheSetupNamesNone()
    {
        var offered = new[] { new PaperSource { SourceName = "Tray 1" } };

        var source = Helper_PrinterMediaMatch.FindSource(offered, new Model_PrintSetup());

        source.Should().BeNull();
    }
}

