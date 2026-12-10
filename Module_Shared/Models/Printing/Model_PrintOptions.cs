using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// The operator's layer over a document: which columns are visible and in what order, how the rows
/// sort, whether a corrections column is added, and how the job is set up in the preview. An absent
/// value means the document's own, so a job with no options is exactly what the surface produced.
/// </summary>
public sealed class Model_PrintOptions
{
    /// <summary>
    /// The column keys in on-screen order. Empty means every column, in the document's own order.
    /// At least one column always remains visible.
    /// </summary>
    public IReadOnlyList<string> VisibleColumns { get; set; } = Array.Empty<string>();

    /// <summary>
    /// The key of the column the rows sort by, or <c>null</c> for no sort. When the key is no longer
    /// visible, the first visible column is used instead.
    /// </summary>
    public string? SortColumnKey { get; set; }

    /// <summary>The direction of the sort, when a sort column is chosen.</summary>
    public bool SortDescending { get; set; }

    /// <summary>True to append one empty column for handwritten notes.</summary>
    public bool IncludeCorrectionsColumn { get; set; }

    /// <summary>The width of the corrections column, in millimetres, kept so a portrait page still fits.</summary>
    public float CorrectionsColumnWidthMm { get; set; }

    /// <summary>True to lay the page out a quarter turn.</summary>
    public bool Landscape { get; set; }

    /// <summary>True to print in grayscale rather than colour.</summary>
    public bool Grayscale { get; set; }

    /// <summary>Which pages to print: all, the current page, or a custom first-to-last range.</summary>
    public Model_PrintPageRange PageRange { get; set; } = new();

    /// <summary>The printer the job goes to, or empty to resolve from the saved setup.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>How many times the job is repeated, held to the range the screen allows.</summary>
    public int Copies { get; set; } = 1;
}
