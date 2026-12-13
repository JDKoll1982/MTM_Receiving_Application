using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// The dunnage book is a report document of a cover, a contents page and one card section per dunnage type,
/// and the dialog prints it through the launcher with no embedded preview and no file on disk (FR-002,
/// FR-003, FR-014, FR-017).
/// </summary>
public sealed class ViewModel_Dialog_DunnageBookPreviewTests
{
    private static readonly RectangleF s_page = new(0f, 0f, 215.9f, 279.4f);

    [Fact]
    public void Create_ShouldMakeACoverAContentsAndOneSectionPerType_WhenTheBookIsBuilt()
    {
        var document = Build(config: new Model_Tool_DunnageBook_Config());

        document.Kind.Should().Be(Enum_PrintDocumentKind.Table);

        var texts = document.Blocks!.Select(block => block.Text ?? string.Empty).ToList();

        texts.Should().Contain(Model_Tool_DunnageBook_Config.DefaultCoverTitle);
        texts.Should().Contain("Table of Contents");
        texts.Should().Contain(text => text.StartsWith("1. Steel Coil", System.StringComparison.Ordinal));
        texts.Should().Contain(text => text.StartsWith("2. Nesting", System.StringComparison.Ordinal));
    }

    [Fact]
    public void Create_ShouldListEverySectionOnceInBodyOrder_WhenTheContentsIsBuilt()
    {
        var document = Build(config: new Model_Tool_DunnageBook_Config());

        var contents = document.Blocks!
            .Single(block => block.Kind == Enum_PrintBlockKind.Table && block.Columns![0].Key == "section");

        contents.Columns!.Select(column => column.Key).Should().Equal("section", "name", "parts");
        contents.Rows!.Select(row => row[1]).Should().Equal("Steel Coil", "Nesting");
        contents.Rows!.Select(row => row[0]).Should().Equal("1", "2");
    }

    [Fact]
    public void Create_ShouldLeaveOutTheCoverAndContents_WhenTheyAreNotAskedFor()
    {
        var document = Build(
            config: new Model_Tool_DunnageBook_Config
            {
                IncludeCoverPage = false,
                IncludeTableOfContents = false,
            }
        );

        var texts = document.Blocks!.Select(block => block.Text ?? string.Empty).ToList();

        texts.Should().NotContain("Table of Contents");
        texts.Should().NotContain(Model_Tool_DunnageBook_Config.DefaultCoverTitle);
        texts.Should().Contain("1. Steel Coil (2)");
    }

    [Fact]
    public void Create_ShouldKeepThePageCountModest_WhenTheBookHoldsManyParts()
    {
        var sections = new List<(string, IReadOnlyList<Model_Tool_DunnageBook_Entry>)>
        {
            ("Steel Coil", Enumerable.Range(1, 12).Select(index => Entry($"TEST-PART-{index:00}")).ToList()),
        };

        var document = Helper_Tool_DunnageBookPrintDocument.Create(
            sections,
            new Model_Tool_DunnageBook_Config(),
            logo: null,
            fallbackPhoto: null
        );

        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_page
        );

        // Twelve cards with no photos fit in a few pages; a runaway layout would be dozens.
        plan.Count.Should().BeLessThan(12);
        plan.Count.Should().BeGreaterThan(0);
    }

    [Fact]
    public async Task PrintAsync_ShouldHandTheBookToTheLauncher_WhenTheDialogPrints()
    {
        var seen = new List<Model_PrintPreviewRequest>();
        var launcher = new Mock<IService_SharedPrintPreviewLauncher>();
        launcher
            .Setup(service => service.ShowAsync(It.IsAny<Model_PrintPreviewRequest>()))
            .Callback<Model_PrintPreviewRequest>(seen.Add)
            .ReturnsAsync(new Model_PrintJobResult { Outcome = Enum_PrintJobOutcome.Sent });

        var viewModel = new ViewModel_Dialog_DunnageBookPreview(
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            launcher.Object
        );

        viewModel.Initialize(Build(config: new Model_Tool_DunnageBook_Config()), partCount: 3);

        var before = HtmlFilesInTemp();

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        HtmlFilesInTemp().Should().BeEquivalentTo(before, "no file is written to reach a browser");

        // The strip holds the request it sent, so Print again re-sends this book (FR-057, FR-059).
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel
            .PrintControl.PrintAgainVisibility.Should()
            .Be(Microsoft.UI.Xaml.Visibility.Visible);
    }

    [Fact]
    public void Initialize_ShouldSayHowManyPartsAreReady_WhenTheBookIsHandedOver()
    {
        var viewModel = new ViewModel_Dialog_DunnageBookPreview(
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_SharedPrintPreviewLauncher>().Object
        );

        viewModel.Initialize(Build(config: new Model_Tool_DunnageBook_Config()), partCount: 3);

        viewModel.DialogTitle.Should().Be(Model_Tool_DunnageBook_Config.DefaultCoverTitle);
        viewModel.SummaryText.Should().Be("3 parts ready to print.");
    }

    private static HashSet<string> HtmlFilesInTemp() =>
        Directory
            .EnumerateFiles(Path.GetTempPath(), "*.html", SearchOption.TopDirectoryOnly)
            .ToHashSet(System.StringComparer.OrdinalIgnoreCase);

    private static Model_PrintDocument Build(Model_Tool_DunnageBook_Config config) =>
        Helper_Tool_DunnageBookPrintDocument.Create(
            ((string TypeName, IReadOnlyList<Model_Tool_DunnageBook_Entry> Entries)[])[
                ("Steel Coil", (Model_Tool_DunnageBook_Entry[])[Entry("TEST-COIL-1"), Entry("TEST-COIL-2")]),
                ("Nesting", (Model_Tool_DunnageBook_Entry[])[Entry("TEST-NEST-1")]),
            ],
            config,
            logo: null,
            fallbackPhoto: null
        );

    private static Model_Tool_DunnageBook_Entry Entry(string partId) =>
        new(
            new MTM_Receiving_Application.Module_Dunnage.Models.Model_DunnagePart
            {
                PartId = partId,
                HomeLocation = "TEST-LOC-1",
                QuantityType = "Coil",
            }
        );
}
