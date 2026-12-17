using System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One line the mini part label sheets print: the part id each cut label carries and how many cut
/// labels the line makes.
/// </summary>
public sealed record Model_MiniPartLabelContent
{
    /// <summary>How many cut labels one 6 x 4 inch sheet holds: two across and two down.</summary>
    public const int CutLabelsPerSheet = 4;

    /// <summary>The part number printed on each cut label the line produces.</summary>
    public required string PartId { get; init; }

    /// <summary>
    /// How many cut labels the line produces. The quantity is rounded up, so a fractional line still
    /// covers every unit it names.
    /// </summary>
    public decimal Quantity { get; init; }

    /// <summary>How many cut labels the line's quantity produces.</summary>
    public int CutLabelCount => CountCutLabels(Quantity);

    /// <summary>The cut label count for a quantity, rounding a fractional quantity up.</summary>
    /// <param name="quantity">The line's quantity.</param>
    /// <returns>The cut label count; zero for a non-positive quantity.</returns>
    public static int CountCutLabels(decimal quantity) =>
        quantity <= 0m ? 0 : (int)Math.Ceiling(quantity);
}
