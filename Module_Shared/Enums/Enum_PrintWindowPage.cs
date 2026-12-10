namespace MTM_Receiving_Application.Module_Shared.Enums;

/// <summary>
/// Which page the one print window shows. The page follows what asked for the print, never the content
/// of the job: a receipt prints labels, a board prints a document, a card run prints cards, and every
/// requester can reach the setup the job will use.
/// </summary>
public enum Enum_PrintWindowPage
{
    /// <summary>A table document: a report, a board, a schedule or a book.</summary>
    Document = 0,

    /// <summary>Label stock, one tag per page, in the order the surface supplied them.</summary>
    Labels = 1,

    /// <summary>The Zebra mini labels, one tag at a time and on the printer's own stock.</summary>
    MiniLabels = 2,

    /// <summary>Lot or item cards, one card per page.</summary>
    Cards = 3,

    /// <summary>The setup this print type will use, and the way back to the printer's own defaults.</summary>
    Settings = 4,
}
