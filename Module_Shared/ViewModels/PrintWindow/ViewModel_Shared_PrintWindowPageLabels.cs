using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// The page a receipt, a queued batch or a master-label run prints from: one tag per page on the label
/// stock, in the order the surface supplied them.
/// </summary>
public sealed class ViewModel_Shared_PrintWindowPageLabels : ViewModel_Shared_PrintWindowPage
{
    /// <summary>Creates the label page for one surface's print control.</summary>
    /// <param name="printControl">The control whose actions this page offers.</param>
    public ViewModel_Shared_PrintWindowPageLabels(ViewModel_Shared_PrintControl printControl)
        : base(printControl, Enum_PrintWindowPage.Labels) { }

    /// <inheritdoc />
    public override string Headline => "Labels";

    /// <inheritdoc />
    public override string SummaryText =>
        $"{PrintControl.ScopeText} · {PrintControl.PrintType.DisplayName}";

    /// <inheritdoc />
    public override string GuidanceText =>
        PrintControl.PrintType.UsesTray
            ? "One tag per page, in the order they were queued. The sheet, tray and orientation come from the setup labels keep."
            : "One tag per page, in the order they were queued. The printer and copies come from the setup labels keep.";

    /// <summary>
    /// A label job can lose one tag, so the strip keeps the single-label replacement beside the repeat.
    /// </summary>
    public override bool ShowsSingleLabelReplacement => true;

    /// <inheritdoc />
    public override string CountText =>
        ScopeCount == 1 ? "1 label will print." : $"{ScopeCount} labels will print.";
}
