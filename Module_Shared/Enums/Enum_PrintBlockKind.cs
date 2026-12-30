namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// The kind of content one block of a table-shaped print document carries. A block is a whole text
/// line, a whole image, or a table; the renderer flows blocks down the page in the order given.
/// </summary>
public enum Enum_PrintBlockKind
{
    /// <summary>A line of text, drawn whole or moved to the next page, never split.</summary>
    Text = 0,

    /// <summary>A PNG image, drawn at its given width and scaled to keep its aspect ratio.</summary>
    Image = 1,

    /// <summary>A table of columns and rows, split between rows and with a repeating header.</summary>
    Table = 2,

    /// <summary>
    /// A fixed semantic reference book: a cover, optional contents, then section cards with measured
    /// wrapping and physical page numbers. Opt-in; ordinary reports continue to use Text, Image and Table.
    /// </summary>
    ReferenceBook = 3,
}
