using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Helpers;

/// <summary>
/// Decides which Print Labels buttons are disabled and why, mirroring the existing workflow gates.
/// </summary>
public static class Helper_PrintLabelsGate
{
    /// <summary>Tooltip for buttons that need a signed-in operator.</summary>
    public const string SignedInRequiredReason = "Sign in before printing this label.";

    /// <summary>Tooltip when no saved receiving row needs a lot code card.</summary>
    public const string NoLotCodeCardsReason = "No saved receiving label needs a lot code card.";

    /// <summary>Tooltip when the receiving label queue is empty.</summary>
    public const string NoReceivingSavedLabelsReason = "No saved receiving labels are in the queue.";

    /// <summary>Tooltip when the dunnage label queue is empty.</summary>
    public const string NoDunnageSavedLabelsReason =
        "No saved non-inventoried labels are in the queue.";

    /// <summary>Tooltip when the service or factory behind a button is unavailable.</summary>
    public const string ServiceUnavailableReason = "This print source is not available.";

    private static readonly HashSet<string> s_signedInRequiredKeys = new(
        (string[])
            [
                Helper_PrintLabelsCatalog.MasterReceivingLabelKey,
                Helper_PrintLabelsCatalog.MasterNonInventoriedLabelKey,
                Helper_PrintLabelsCatalog.MasterVolvoLabelKey,
                Helper_PrintLabelsCatalog.MiniPartLabelsKey,
                Helper_PrintLabelsCatalog.VolvoLabelKey,
            ],
        StringComparer.Ordinal
    );

    /// <summary>Returns the reason a button is disabled, or null when it is enabled.</summary>
    /// <param name="itemKey">The button's stable key.</param>
    /// <param name="inputs">The gate facts read for this page load.</param>
    /// <returns>The tooltip text, or null when enabled.</returns>
    public static string? ResolveDisabledReason(
        string itemKey,
        Model_PrintLabelsGateInputs inputs
    )
    {
        ArgumentNullException.ThrowIfNull(inputs);

        if (
            inputs.UnavailableItemKeys is not null
            && inputs.UnavailableItemKeys.Contains(itemKey)
        )
        {
            return ServiceUnavailableReason;
        }

        if (s_signedInRequiredKeys.Contains(itemKey) && inputs.IsSignedIn is false)
        {
            return SignedInRequiredReason;
        }

        if (
            string.Equals(
                itemKey,
                Helper_PrintLabelsCatalog.LotCodeCardsKey,
                StringComparison.Ordinal
            )
            && inputs.HasLotCodeCardRows is false
        )
        {
            return NoLotCodeCardsReason;
        }

        if (
            string.Equals(
                itemKey,
                Helper_PrintLabelsCatalog.PrintSavedLabelsReceivingKey,
                StringComparison.Ordinal
            )
            && inputs.HasReceivingQueueRows is false
        )
        {
            return NoReceivingSavedLabelsReason;
        }

        if (
            string.Equals(
                itemKey,
                Helper_PrintLabelsCatalog.PrintSavedLabelsDunnageKey,
                StringComparison.Ordinal
            )
            && inputs.HasDunnageQueueRows is false
        )
        {
            return NoDunnageSavedLabelsReason;
        }

        return null;
    }

    /// <summary>Applies the gate state to every item in the panels.</summary>
    /// <param name="panels">The panels shown on the page.</param>
    /// <param name="inputs">The gate facts read for this page load.</param>
    public static void Apply(
        IEnumerable<Model_PrintLabelsPanel> panels,
        Model_PrintLabelsGateInputs inputs
    )
    {
        ArgumentNullException.ThrowIfNull(panels);

        foreach (var panel in panels)
        {
            foreach (var item in panel.Items)
            {
                var reason = ResolveDisabledReason(item.Key, inputs);
                item.DisabledReason = reason;
                item.IsEnabled = reason is null;
            }
        }
    }
}
