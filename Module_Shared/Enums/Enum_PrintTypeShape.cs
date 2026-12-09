namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// Whether a print type lays pages out as labels or as a flowing table document.
/// </summary>
public enum Enum_PrintTypeShape
{
    /// <summary>One tag per page, drawn by the label's own layout.</summary>
    Label = 0,

    /// <summary>Text, images and tables flowed down the page.</summary>
    Table = 1,
}
