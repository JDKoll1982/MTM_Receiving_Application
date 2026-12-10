namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// What one item of a laid-out table page is.
/// </summary>
public enum Enum_PrintTableItemKind
{
    /// <summary>A line of text from a text block.</summary>
    Text = 0,

    /// <summary>An image from an image block.</summary>
    Image = 1,

    /// <summary>A table's heading row, repeated on every page the table continues onto.</summary>
    TableHeader = 2,

    /// <summary>One row of a table.</summary>
    TableRow = 3,

    /// <summary>The footer a table block asked for, drawn at the foot of the page.</summary>
    Footer = 4,
}
