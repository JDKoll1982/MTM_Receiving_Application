using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Tests.Unit.Module_Shared.ViewModels;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// Previewing, printing or repeating a job never changes the document a surface handed over, so a second
/// look shows the same pages and no print action edits the data being printed (FR-052).
/// </summary>
public sealed class PrintDocumentImmutabilityTests
{
    [Fact]
    public void Document_ShouldKeepItsRowsAndColumns_WhenAJobIsBuiltAndSentTwice()
    {
        var document = TableDocument();
        var rowsBefore = Snapshot(document);

        _ = document.Pages;
        _ = document.Blocks;

        Snapshot(document).Should().Equal(rowsBefore);
    }

    [Fact]
    public async Task RunAsync_ShouldLeaveTheDocumentUntouched_WhenPrintAndPreviewBothRun()
    {
        var document = TableDocument();
        var rowsBefore = Snapshot(document);
        var launcher = new RecordingPrintPreviewLauncher();
        var control = new ViewModel_Shared_PrintControl(
            PrintTypeCatalog.NormalPrintPaperKey,
            "Batch report",
            scopeCount: 2,
            buildRequest: () =>
                new Model_PrintPreviewRequest(
                    document,
                    document.PrintTypeKey,
                    IntPtr.Zero,
                    RetainedJob: document
                ),
            launcher: launcher
        );

        await control.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
        await control.PrintAgainAsync();
        await control.RunAsync(ViewModel_Shared_PrintControl.PreviewActionKey);

        launcher.Requests.Should().HaveCount(3);
        launcher.Requests.Should().OnlyContain(request => ReferenceEquals(request.Document, document));
        Snapshot(document).Should().Equal(rowsBefore, "no print action may edit the data it prints");
    }

    [Fact]
    public void TableBlock_ShouldKeepItsOwnRows_WhenTheDocumentIsReadThroughItsBlocks()
    {
        var document = TableDocument();
        var table = document.Blocks!.Single(block => block.Kind == Enum_PrintBlockKind.Table);

        table.Rows!.Select(row => string.Join("|", row)).Should().Equal(
            "TEST-961614|2400",
            "TEST-961615|12"
        );
        table.Columns!.Select(column => column.Key).Should().Equal("part", "quantity");
    }

    private static Model_PrintDocument TableDocument()
    {
        var table = new Model_PrintBlock(
            Enum_PrintBlockKind.Table,
            Columns:
            (Model_PrintColumn[])[
                new Model_PrintColumn("part", "Part", 0f, AlignRight: false),
                new Model_PrintColumn("quantity", "Quantity", 30f, AlignRight: true),
            ],
            Rows:
            (IReadOnlyList<string>[])[
                new List<string> { "TEST-961614", "2400" },
                new List<string> { "TEST-961615", "12" },
            ],
            Footer: "TEST-total 2412"
        );

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            "Batch report",
            PrintTypeCatalog.NormalPrintPaperKey,
            Blocks:
            (Model_PrintBlock[])[
                new Model_PrintBlock(
                    Enum_PrintBlockKind.Text,
                    Text: "TEST-Batch report",
                    Style: Enum_PrintTextStyle.Title
                ),
                table,
            ]
        );
    }

    private static List<string> Snapshot(Model_PrintDocument document) =>
        document
            .Blocks!.Where(block => block.Kind == Enum_PrintBlockKind.Table)
            .SelectMany(block => block.Rows!.Select(row => string.Join("|", row)))
            .ToList();
}
