using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// The operator's layer over a table document: which columns are visible and in what order, how the
/// rows sort, and whether a corrections column is added. An absent value means the document's own, so
/// a job with no options is exactly what the surface produced.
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
}