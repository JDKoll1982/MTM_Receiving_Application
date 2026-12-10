using System.Linq;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;
/// <summary>
/// The page the Zebra mini labels print from. The printer's own stock is the only media it has, so this
/// page never offers a tray and never checks a saved one.
/// </summary>
public sealed class ViewModel_Shared_PrintWindowPageMiniLabels : ViewModel_Shared_PrintWindowPage
{
    /// <summary>Creates the mini-label page for one surface's print control.</summary>
    /// <param name="printControl">The control whose actions this page offers.</param>
    public ViewModel_Shared_PrintWindowPageMiniLabels(ViewModel_Shared_PrintControl printControl)
        : base(printControl, Enum_PrintWindowPage.MiniLabels) { }

    /// <inheritdoc />
    public override string Headline => "Mini labels";

    /// <inheritdoc />
    public override string SummaryText => $"{PrintControl.ScopeText} · one tag at a time";

    /// <inheritdoc />
    public override string GuidanceText =>
        "The Zebra's own stock is the only media it has, so no tray is chosen and a saved tray is ignored. "
        + "The printer and the copies are the setup mini labels keep.";

    /// <summary>
    /// A mini-label job is sent tag by tag, so a single damaged tag is reprinted by repeating the job
    /// rather than by replacing one page of it.
    /// </summary>
    public override bool ShowsSingleLabelReplacement => false;

    /// <summary>
    /// The mini labels are sent by the surface's own mini-label action, which is what the choice that
    /// brought the operator to this page holds.
    /// </summary>
    public override string PrintActionKey =>
        PrintControl
            .MenuItems.FirstOrDefault(item => item.OpensPage == Enum_PrintWindowPage.MiniLabels)
            ?.ActionKey
        ?? base.PrintActionKey;

    /// <inheritdoc />
    public override string CountText =>
        ScopeCount == 1
            ? "1 tag will print, on its own."
            : $"{ScopeCount} tags will print, one at a time.";
}
