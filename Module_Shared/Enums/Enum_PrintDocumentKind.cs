namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// Whether a print document is built from label pages or from an ordered body of blocks. The kind is
/// taken from the print type's catalogue entry, never guessed from the content.
/// </summary>
public enum Enum_PrintDocumentKind
{
    /// <summary>The document holds label pages, one per tag, in the order supplied.</summary>
    Label = 0,

    /// <summary>The document holds an ordered body of text, image and table blocks.</summary>
    Table = 1,
}
