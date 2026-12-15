using System.Collections.Generic;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What a surface hands over. The preview and the printer both read this one object, so a page shown
/// and a page printed cannot differ. A document holds either label pages or an ordered body of
/// blocks, never both.
/// </summary>
/// <param name="Kind">Whether the document is label-shaped or table-shaped, taken from the print type's catalogue entry.</param>
/// <param name="Title">Shown in the window title and the job summary.</param>
/// <param name="PrintTypeKey">Ties the document to its catalogue entry and its saved setup.</param>
/// <param name="Pages">Label documents only: the pages already built by the label's template, in the order the surface supplied the tags.</param>
/// <param name="Blocks">Table documents only: the body, in the author's order.</param>
/// <param name="PreferLandscape">
/// What this report reads best as, when it says anything. It is only a preference: a saved setup always
/// wins, and a surface that prints fine either way leaves this null so the print type's own default
/// decides (FR-007).
/// </param>
/// <param name="IsBlankLabel">
/// True when the document is a writable blank label, whose value fields are deliberately empty rules.
/// </param>
public sealed record Model_PrintDocument(
    Enum_PrintDocumentKind Kind,
    string Title,
    string PrintTypeKey,
    IReadOnlyList<Model_LabelLayout>? Pages = null,
    IReadOnlyList<Model_PrintBlock>? Blocks = null,
    bool? PreferLandscape = null,
    bool IsBlankLabel = false
);
