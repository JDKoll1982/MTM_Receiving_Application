using System.Linq;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// The page lot and item cards print from: one card per page, so a card that comes out damaged is
/// replaced on its own from the strip.
/// </summary>
public sealed class ViewModel_Shared_PrintWindowPageCards : ViewModel_Shared_PrintWindowPage
{
    /// <summary>Creates the card page for one surface's print control.</summary>
    /// <param name="printControl">The control whose actions this page offers.</param>
    public ViewModel_Shared_PrintWindowPageCards(ViewModel_Shared_PrintControl printControl)
        : base(printControl, Enum_PrintWindowPage.Cards) { }

    /// <inheritdoc />
    public override string Headline => "Cards";

    /// <inheritdoc />
    public override string SummaryText => $"{PrintControl.ScopeText} · one card per page";

    /// <inheritdoc />
    public override string GuidanceText =>
        "Each card is its own page, in the order the surface supplied them. A card that comes out damaged "
        + "is replaced by its own number after the job goes out.";

    /// <summary>A card run can lose one card, so the strip keeps the single-card replacement.</summary>
    public override bool ShowsSingleLabelReplacement => true;

    /// <inheritdoc />
    public override string SinglePageHeader => "Card number";

    /// <inheritdoc />
    public override string SinglePageActionText => "Print one card";

    /// <inheritdoc />
    public override string CountText =>
        ScopeCount == 1 ? "1 card will print." : $"{ScopeCount} cards will print.";

    /// <summary>The cards are sent by the surface's own card action, if it names one.</summary>
    public override string PrintActionKey =>
        PrintControl.MenuItems.FirstOrDefault(item => item.OpensPage == Enum_PrintWindowPage.Cards)
            ?.ActionKey
        ?? base.PrintActionKey;
}
