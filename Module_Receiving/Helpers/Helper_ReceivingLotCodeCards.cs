using System;
using System.Collections.Generic;
using System.Linq;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Helpers;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Turns the receiving labels a run has ticked into the cut-out lot code cards those lots need: one card
/// per lot number, naming every part the lot covers.
/// </summary>
/// <remarks>
/// A card is per lot, not per label, because a lot is what a handler has to recognise: three skids of the
/// same heat share one marking, so they share one card. The marking itself is read through
/// <see cref="Helper_ReceivingLabelContent"/>, which is the same reading the tag prints, so a card and its
/// tag can never show different shapes or words for one lot.
/// </remarks>
public static class Helper_ReceivingLotCodeCards
{
    /// <summary>
    /// Builds one card for each lot among the loads, in the order the lots first appear, and leaves out a
    /// lot with no number — a card without a lot number names nothing.
    /// </summary>
    /// <param name="loads">The loads whose labels were ticked.</param>
    /// <param name="enabledLotMarkingParts">
    /// The part numbers that still receive a lot code, when the caller knows them, so a part that has been
    /// taken off the lot-marking list prints no card marking.
    /// </param>
    /// <returns>The cards, one per lot number.</returns>
    /// <exception cref="ArgumentNullException">The load list is missing.</exception>
    public static IReadOnlyList<Model_LotCodeCardContent> Build(
        IEnumerable<Model_ReceivingLoad> loads,
        IReadOnlySet<string>? enabledLotMarkingParts = null
    )
    {
        ArgumentNullException.ThrowIfNull(loads);

        var wanted = loads.ToList();

        if (wanted.Count == 0)
        {
            return (Model_LotCodeCardContent[])[];
        }

        // The label content already resolves the palette colour and the words for a lot, so building it is
        // what keeps a card and its tag in step.
        var contents = Helper_ReceivingLabelContent.Build(wanted, enabledLotMarkingParts);

        return contents
            .Where(content => !string.IsNullOrWhiteSpace(content.HeatLotNumber))
            .GroupBy(content => content.HeatLotNumber, StringComparer.OrdinalIgnoreCase)
            .Select(group => CreateCard(group.Key, group.ToList()))
            .ToList();
    }

    private static Model_LotCodeCardContent CreateCard(
        string lotNumber,
        IReadOnlyList<Model_ReceivingLabelContent> contents
    )
    {
        var parts = contents
            .Select(content => content.PartId)
            .Where(part => !string.IsNullOrWhiteSpace(part))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        var marked = contents.FirstOrDefault(content => content.HasLotMark) ?? contents[0];

        return new Model_LotCodeCardContent
        {
            PartId = string.Join(", ", parts),
            LotNumber = lotNumber,
            LotMarkGlyph = marked.LotMarkGlyph,
            LotMarkFillColor = marked.LotMarkFillColor,
            LotMarkCaption = marked.LotMarkCaption,
        };
    }
}
