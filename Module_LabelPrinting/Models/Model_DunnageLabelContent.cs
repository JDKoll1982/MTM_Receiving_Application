using System;
using System.Collections.Generic;
using System.Linq;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>One user-defined field on a dunnage load: the column's name and the value in that slot.</summary>
/// <param name="Slot">The slot number, 1 to 10, which is the <c>udcN</c> column it comes from.</param>
/// <param name="Name">The column's name as the dunnage type defines it, such as "Quantity Type".</param>
/// <param name="Value">The value this load holds in that slot.</param>
public sealed record Model_DunnageUdc(int Slot, string Name, string Value);

/// <summary>
/// The values one dunnage tag prints. The ten user-defined slots are carried whole because the label's
/// own expressions reach across them: one line prints slot 2's name and value, another prints slot 4's,
/// and the header looks through all ten for a slot named "Label Text".
/// </summary>
public sealed record Model_DunnageLabelContent
{
    /// <summary>The part, which the header falls back to when no slot is named "Label Text".</summary>
    public required string PartId { get; init; }

    /// <summary>The dunnage type's name; the tag title is this plus " Tag".</summary>
    public string DunnageTypeName { get; init; } = string.Empty;

    /// <summary>How much of the part the load holds, printed rounded up.</summary>
    public decimal Quantity { get; init; }

    /// <summary>What the quantity counts, such as "Crates" or "Gallons".</summary>
    public string QuantityTypeName { get; init; } = string.Empty;

    /// <summary>The purchase order the load came in on.</summary>
    public string PoNumber { get; init; } = string.Empty;

    /// <summary>When the tag was created.</summary>
    public DateTime CreatedAt { get; init; }

    /// <summary>The operator who created the tag.</summary>
    public int EmployeeNumber { get; init; }

    /// <summary>The location the load sits in.</summary>
    public string Location { get; init; } = string.Empty;

    /// <summary>Which tag of the run this is.</summary>
    public int LabelSequence { get; init; }

    /// <summary>How many tags the run makes.</summary>
    public int LabelTotal { get; init; }

    /// <summary>
    /// The part's inventory status, which decides which of the two status lines prints. "Adjust In",
    /// "Receive In" and "WIP" mean the part must be inventoried; anything else means it need not be.
    /// </summary>
    public string PartInventoryStatus { get; init; } = string.Empty;

    /// <summary>Every user-defined slot the dunnage type offers, with its value.</summary>
    public IReadOnlyList<Model_DunnageUdc> Udcs { get; init; } = (Model_DunnageUdc[])[];

    /// <summary>The name of one slot, or empty when the dunnage type has no field in it.</summary>
    /// <param name="slot">The slot number, 1 to 10.</param>
    /// <returns>The column's name.</returns>
    public string UdcName(int slot) =>
        Udcs.FirstOrDefault(udc => udc.Slot == slot)?.Name ?? string.Empty;

    /// <summary>The value in one slot, or empty when the load holds none.</summary>
    /// <param name="slot">The slot number, 1 to 10.</param>
    /// <returns>The value.</returns>
    public string UdcValue(int slot) =>
        Udcs.FirstOrDefault(udc => udc.Slot == slot)?.Value ?? string.Empty;
}
