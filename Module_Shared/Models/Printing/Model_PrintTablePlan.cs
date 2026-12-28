using System.Collections.Generic;
using System.Drawing;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// A table-shaped document laid out into pages before anything is drawn. The plan is what makes a page
/// count and a clipping question answerable without a printer: every item carries the frame it will
/// occupy in millimetres from the page's corner (FR-019, FR-078).
/// </summary>
/// <param name="Pages">The pages, in the order they print.</param>
public sealed record Model_PrintTablePlan(IReadOnlyList<Model_PrintTablePage> Pages)
{
    /// <summary>How many pages the document makes.</summary>
    public int Count => Pages.Count;
}

/// <summary>
/// One page of a table-shaped document: the items on it, in drawing order, and the footer the block
/// that owns the page asked for.
/// </summary>
/// <param name="Items">The items to draw, top to bottom.</param>
/// <param name="Footer">The footer for this page, or <c>null</c> when it has none.</param>
/// <param name="Reference">
/// A planned reference-book page when the document opted into that profile; otherwise <c>null</c>.
/// </param>
public sealed record Model_PrintTablePage(
    IReadOnlyList<Model_PrintTableItem> Items,
    string? Footer = null,
    Model_PrintReferencePage? Reference = null
);

/// <summary>
/// One thing drawn on a page: a line of text, an image, a table's header row or one of its rows.
/// </summary>
/// <param name="Kind">Which of those it is.</param>
/// <param name="Bounds">The frame it occupies, in millimetres from the page's corner.</param>
/// <param name="Text">The line, for a text item or the footer.</param>
/// <param name="Style">The type ramp role a text item is drawn at.</param>
/// <param name="Cells">The cells of a table header or row, left to right.</param>
/// <param name="Image">The PNG an image item draws.</param>
public sealed record Model_PrintTableItem(
    Enum_PrintTableItemKind Kind,
    RectangleF Bounds,
    string? Text = null,
    Enum_PrintTextStyle Style = Enum_PrintTextStyle.Body,
    IReadOnlyList<Model_PrintTableCell>? Cells = null,
    byte[]? Image = null
);

/// <summary>
/// One cell of a table row: its frame and the text in it.
/// </summary>
/// <param name="Bounds">The cell's frame, in the same millimetres as its row.</param>
/// <param name="Text">The text the cell prints.</param>
/// <param name="AlignRight">True to print the text against the cell's right edge.</param>
public sealed record Model_PrintTableCell(RectangleF Bounds, string Text, bool AlignRight);
