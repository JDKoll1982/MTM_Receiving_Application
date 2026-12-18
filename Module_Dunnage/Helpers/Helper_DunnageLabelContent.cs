using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_Dunnage.Helpers;

/// <summary>
/// Reads one dunnage load into the values its tag prints.
/// </summary>
/// <remarks>
/// The tag's expressions reach into the load's ten user-defined slots and expect each slot's column name
/// beside its value, so the names travel with the numbers. A dunnage type that declares no fields prints the
/// slot number in place of a name, which is what the dunnage page already shows an operator for such a type.
/// </remarks>
public static class Helper_DunnageLabelContent
{
    /// <summary>Builds the values one tag prints.</summary>
    /// <param name="load">The load the tag describes.</param>
    /// <param name="labelSequence">Which tag of the run this is, counting from 1.</param>
    /// <param name="labelTotal">How many tags the run makes.</param>
    /// <returns>The tag's values.</returns>
    /// <exception cref="ArgumentNullException">The load is missing.</exception>
    public static Model_DunnageLabelContent Build(
        Model_DunnageLoad load,
        int labelSequence,
        int labelTotal
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        return new Model_DunnageLabelContent
        {
            PartId = load.PartId ?? string.Empty,
            DunnageTypeName = DunningTypeName(load),
            Quantity = load.Quantity,
            QuantityTypeName = load.QuantityType ?? string.Empty,
            PoNumber = load.PoNumber ?? string.Empty,
            CreatedAt = load.ReceivedDate,
            EmployeeNumber = load.EmployeeNumber ?? 0,
            Location = load.Location ?? string.Empty,
            LabelSequence = labelSequence,
            LabelTotal = labelTotal,
            PartInventoryStatus = load.InventoryMethod ?? string.Empty,
            Udcs = ReadUdcs(load),
        };
    }

    /// <summary>
    /// Builds one tag per load, numbering them the way the label's "x of y" line expects.
    /// </summary>
    /// <param name="loads">The loads to describe.</param>
    /// <returns>One entry per load, in the order supplied.</returns>
    /// <exception cref="ArgumentNullException">The loads are missing.</exception>
    public static IReadOnlyList<Model_DunnageLabelContent> BuildAll(
        IReadOnlyList<Model_DunnageLoad> loads
    )
    {
        ArgumentNullException.ThrowIfNull(loads);

        return loads
            .Select((load, index) => Build(load, index + 1, loads.Count))
            .ToList();
    }

    /// <summary>The dunnage type's name, falling back to its code when the type carries no name.</summary>
    private static string DunningTypeName(Model_DunnageLoad load) =>
        string.IsNullOrWhiteSpace(load.TypeName) ? load.DunnageType ?? string.Empty : load.TypeName;

    /// <summary>
    /// The declared fields with their values, or only the slots that hold a value when the type declares
    /// none. A type without custom fields must not invent empty UDC1..UDC10 lines on the printed tag.
    /// </summary>
    private static IReadOnlyList<Model_DunnageUdc> ReadUdcs(Model_DunnageLoad load)
    {
        var declared = load.UdcFields;

        if (declared is { Count: > 0 })
        {
            return declared
                .Where(field => field.DisplayOrder is >= 1 and <= 10)
                .OrderBy(field => field.DisplayOrder)
                .Select(field =>
                    new Model_DunnageUdc(
                        field.DisplayOrder,
                        field.FieldName ?? string.Empty,
                        load.GetUdcValue(field.DisplayOrder) ?? string.Empty
                    )
                )
                .ToList();
        }

        return Enumerable
            .Range(1, 10)
            .Select(slot => new Model_DunnageUdc(
                slot,
                "UDC" + slot.ToString(CultureInfo.InvariantCulture),
                load.GetUdcValue(slot) ?? string.Empty
            ))
            .Where(udc => !string.IsNullOrWhiteSpace(udc.Value))
            .ToList();
    }
}
