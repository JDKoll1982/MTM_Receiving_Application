using System.Collections.Generic;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One piece of a table-shaped body: a text line, an image, or a table with its own columns, rows and
/// footer. The renderer flows blocks down the page in the order given, so a surface never places
/// content at a coordinate.
/// </summary>
/// <param name="Kind">Whether the block is a text line, an image or a table.</param>
/// <param name="StartsNewPage">True when a cover, a contents page or a section begins on its own page.</param>
/// <param name="Text">The line a text block draws; a line is drawn whole or moved to the next page, never split.</param>
/// <param name="Style">The type ramp role for a text block.</param>
/// <param name="Image">The PNG an image block draws.</param>
/// <param name="WidthMm">The width the image is drawn at, scaled to keep its aspect ratio.</param>
/// <param name="Caption">The text printed under the image, when there is one.</param>
/// <param name="Columns">The columns a table block prints.</param>
/// <param name="Rows">The rows, one cell per column, in the order they print.</param>
/// <param name="Footer">The footer a table block prints on the pages it occupies; it belongs to the block, not the document.</param>
/// <param name="ReferenceBook">
/// The immutable content of a <see cref="Enum_PrintBlockKind.ReferenceBook"/> block. Null for every other
/// block kind.
/// </param>
public sealed record Model_PrintBlock(
    Enum_PrintBlockKind Kind,
    bool StartsNewPage = false,
    string? Text = null,
    Enum_PrintTextStyle Style = Enum_PrintTextStyle.Body,
    byte[]? Image = null,
    float WidthMm = 0f,
    string? Caption = null,
    IReadOnlyList<Model_PrintColumn>? Columns = null,
    IReadOnlyList<IReadOnlyList<string>>? Rows = null,
    string? Footer = null,
    Model_PrintReferenceBook? ReferenceBook = null
);
