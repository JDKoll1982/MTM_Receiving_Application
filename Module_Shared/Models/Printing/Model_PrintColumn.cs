namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One column of a table block. Its <see cref="Key"/> is the string the options name, so a visible
/// column, a sort and an export row all refer to the same identifier.
/// </summary>
/// <param name="Key">Stable within the document; column visibility and sort hold these keys, never the header text.</param>
/// <param name="Header">The heading printed on every page the table continues onto.</param>
/// <param name="WidthMm">The column width in millimetres; 0 means the renderer shares the remaining width.</param>
/// <param name="AlignRight">True to print the column right-aligned; everything else prints left.</param>
public sealed record Model_PrintColumn(
    string Key,
    string Header,
    float WidthMm,
    bool AlignRight
);
