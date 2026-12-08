using System;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// What the operator chose in the print dialog: which printer, that printer's settings, and how many
/// copies to make.
/// </summary>
/// <param name="PrinterName">The printer the job goes to.</param>
/// <param name="DevMode">The printer's settings as the dialog left them, or <c>null</c> for its defaults.</param>
/// <param name="Copies">How many copies of each page to make.</param>
/// <param name="PaperName">The media the dialog reports, for showing back on a screen.</param>
/// <param name="PaperSourceName">The tray the dialog reports, for showing back on a screen.</param>
/// <param name="Landscape">Whether the dialog left the page a quarter turn.</param>
public sealed record Model_PrintDialogChoice(
    string PrinterName,
    byte[]? DevMode,
    int Copies,
    string PaperName = "",
    string PaperSourceName = "",
    bool Landscape = true
);
