using System;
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

public sealed class ViewModel_Dialog_DunnageBookPreviewTests
{
    private static readonly RectangleF s_page = new(0f, 0f, 215.9f, 279.4f);
    private static readonly SizeF s_pageSize = new(215.9f, 279.4f);

    [Fact]
    public void Create_ShouldCaptureOrderedSectionsAsSemanticBook_WhenTheBookIsBuilt()
    {
        var document = Build(new Model_Tool_DunnageBook_Config());

        document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        var block = document.Blocks!.Single();
        block.Kind.Should().Be(Enum_PrintBlockKind.ReferenceBook);
        var book = block.ReferenceBook!;
        book.Title.Should().Be(Model_Tool_DunnageBook_Config.DefaultCoverTitle);
        book.Sections.Select(section => section.TypeName).Should().Equal("Steel Coil", "Nesting");
        book.Sections[0].Cards.Select(card => card.PartId).Should().Equal("TEST-COIL-1", "TEST-COIL-2");
        book.Sections[1].Cards.Select(card => card.PartId).Should().Equal("TEST-NEST-1");
    }

    [Fact]
    public void BuildPlan_ShouldListEverySectionWithPhysicalPageRanges_WhenContentsIsBuilt()
    {
        var document = Build(new Model_Tool_DunnageBook_Config());

        var plan = Plan(document);

        plan.Count.Should().Be(4);
        plan.Pages.Select(page => page.Reference!.Kind).Should().Equal(
            Enum_PrintReferencePageKind.Cover,
            Enum_PrintReferencePageKind.Contents,
            Enum_PrintReferencePageKind.Section,
            Enum_PrintReferencePageKind.Section
        );
        var contents = PageText(plan.Pages[1].Reference!);
        contents.Should().Contain("Table of contents");
        contents.Should().Contain("Steel Coil");
        contents.Should().Contain("Nesting");
        contents.Should().Contain("3");
        contents.Should().Contain("4");
        PageText(plan.Pages[0].Reference!).Should().Contain("Page 1 of 4");
        PageText(plan.Pages[1].Reference!).Should().Contain("Page 2 of 4");
        PageText(plan.Pages[3].Reference!).Should().Contain("Page 4 of 4");
    }

    [Fact]
    public void BuildPlan_ShouldLeaveOutCoverAndContents_WhenTheyAreNotAskedFor()
    {
        var document = Build(
            new Model_Tool_DunnageBook_Config
            {
                IncludeCoverPage = false,
                IncludeTableOfContents = false,
            }
        );

        var plan = Plan(document);

        plan.Count.Should().Be(2);
        plan.Pages.Should().OnlyContain(page => page.Reference!.Kind == Enum_PrintReferencePageKind.Section);
        PageText(plan.Pages[0].Reference!).Should().NotContain("Table of contents");
        PageText(plan.Pages[1].Reference!).Should().Contain("Page 2 of 2");
    }

    [Fact]
    public void BuildPlan_ShouldKeepThePageCountModest_WhenTheBookHoldsManyParts()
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
            s_page,
            s_pageSize
        );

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

        viewModel.Initialize(Build(new Model_Tool_DunnageBook_Config()), partCount: 3);
        var before = HtmlFilesInTemp();

        await viewModel.PrintCommand.ExecuteAsync(null);

        seen.Should().ContainSingle();
        seen[0].Document.Kind.Should().Be(Enum_PrintDocumentKind.Table);
        HtmlFilesInTemp().Should().BeEquivalentTo(before, "no file is written to reach a browser");
        viewModel.PrintControl.HasResult.Should().BeTrue();
        viewModel.PrintControl.PrintAgainVisibility.Should().Be(Microsoft.UI.Xaml.Visibility.Visible);
    }

    [Fact]
    public void Initialize_ShouldSayHowManyPartsAreReady_WhenTheBookIsHandedOver()
    {
        var viewModel = new ViewModel_Dialog_DunnageBookPreview(
            new Mock<IService_ErrorHandler>().Object,
            new Mock<IService_LoggingUtility>().Object,
            new Mock<IService_SharedPrintPreviewLauncher>().Object
        );

        viewModel.Initialize(Build(new Model_Tool_DunnageBook_Config()), partCount: 3);

        viewModel.DialogTitle.Should().Be(Model_Tool_DunnageBook_Config.DefaultCoverTitle);
        viewModel.SummaryText.Should().Be("3 parts ready to print.");
    }

    private static string PageText(Model_PrintReferencePage page) =>
        string.Join(
            "\n",
            page.Elements.Where(element => element.Lines is not null).SelectMany(element => element.Lines!)
        );

    private static Model_PrintTablePlan Plan(Model_PrintDocument document) =>
        Helper_SharedPrintTablePageRenderer.BuildPlan(
            document,
            new Model_PrintOptions(),
            s_page,
            s_pageSize
        );

    private static HashSet<string> HtmlFilesInTemp() =>
        Directory
            .EnumerateFiles(Path.GetTempPath(), "*.html", SearchOption.TopDirectoryOnly)
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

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
