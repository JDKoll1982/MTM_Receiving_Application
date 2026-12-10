using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// The page a report, board, schedule or book prints from: one table document, whose paper, tray,
/// orientation and copies come from the setup the print type keeps.
/// </summary>
public sealed class ViewModel_Shared_PrintWindowPageDocument : ViewModel_Shared_PrintWindowPage
{
    /// <summary>Creates the document page for one surface's print control.</summary>
    /// <param name="printControl">The control whose actions this page offers.</param>
    public ViewModel_Shared_PrintWindowPageDocument(ViewModel_Shared_PrintControl printControl)
        : base(printControl, Enum_PrintWindowPage.Document) { }

    /// <inheritdoc />
    public override string Headline => "Document";

    /// <inheritdoc />
    public override string SummaryText =>
        $"{PrintControl.ScopeText} · {PrintControl.PrintType.DisplayName}";

    /// <inheritdoc />
    public override string GuidanceText =>
        PrintControl.PrintType.UsesTray
            ? "The printer, paper, tray, orientation and copies come from the setup this print type keeps. Preview shows the pages before anything is sent."
            : "The printer and copies come from the setup this print type keeps. Preview shows the pages before anything is sent.";

    /// <summary>
    /// A table document has no tag to lose, so replacing one page of a job is not an answer this page
    /// offers. Its result strip keeps the repeat and the detail.
    /// </summary>
    public override bool ShowsSingleLabelReplacement => false;

    /// <summary>A document's page count is only known once it has been laid out, so this page says so.</summary>
    public override string CountText =>
        "The page count is known once the document is laid out; Preview shows it before anything is sent.";
}
