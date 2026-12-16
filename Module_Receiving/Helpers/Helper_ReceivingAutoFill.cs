using System.Collections.Generic;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Detects a partially entered load list and fills the blank rows from the row above, shared by
/// the Weight/Quantity, Heat/Lot, and Package Type steps and by the Next-step prompt.
/// </summary>
public static class Helper_ReceivingAutoFill
{
    /// <summary>True when some loads have a weight/quantity and others are still blank.</summary>
    public static bool HasPartialWeightQuantity(IReadOnlyList<Model_ReceivingLoad>? loads) =>
        HasPartial(loads, static load => load.WeightQuantity != 0m);

    /// <summary>Copies the entered weight/quantity into every blank row.</summary>
    public static void AutoFillWeightQuantity(IList<Model_ReceivingLoad> loads)
    {
        var firstEntered = 0m;
        foreach (var load in loads)
        {
            if (load.WeightQuantity != 0m)
            {
                firstEntered = load.WeightQuantity;
                break;
            }
        }

        if (firstEntered == 0m)
        {
            return;
        }

        var previous = firstEntered;
        foreach (var load in loads)
        {
            if (load.WeightQuantity == 0m)
            {
                load.WeightQuantity = previous;
            }
            else
            {
                previous = load.WeightQuantity;
            }
        }
    }

    /// <summary>True when some loads have a heat/lot value and others are still blank.</summary>
    public static bool HasPartialHeatLot(IReadOnlyList<Model_ReceivingLoad>? loads) =>
        HasPartial(loads, static load => !string.IsNullOrWhiteSpace(load.HeatLotNumber));

    /// <summary>Copies the entered heat/lot number into every blank row.</summary>
    public static void AutoFillHeatLot(IList<Model_ReceivingLoad> loads)
    {
        string? firstEntered = null;
        foreach (var load in loads)
        {
            if (!string.IsNullOrWhiteSpace(load.HeatLotNumber))
            {
                firstEntered = load.HeatLotNumber;
                break;
            }
        }

        if (string.IsNullOrWhiteSpace(firstEntered))
        {
            return;
        }

        var previous = firstEntered;
        foreach (var load in loads)
        {
            if (string.IsNullOrWhiteSpace(load.HeatLotNumber))
            {
                load.HeatLotNumber = previous;
            }
            else
            {
                previous = load.HeatLotNumber;
            }
        }
    }

    /// <summary>True when some loads have a package count and others are still blank.</summary>
    public static bool HasPartialPackagesPerLoad(IReadOnlyList<Model_ReceivingLoad>? loads) =>
        HasPartial(loads, static load => load.PackagesPerLoad != 0);

    /// <summary>Copies the entered package count into every blank row.</summary>
    public static void AutoFillPackagesPerLoad(IList<Model_ReceivingLoad> loads)
    {
        var firstEntered = 0;
        foreach (var load in loads)
        {
            if (load.PackagesPerLoad != 0)
            {
                firstEntered = load.PackagesPerLoad;
                break;
            }
        }

        if (firstEntered == 0)
        {
            return;
        }

        var previous = firstEntered;
        foreach (var load in loads)
        {
            if (load.PackagesPerLoad == 0)
            {
                load.PackagesPerLoad = previous;
            }
            else
            {
                previous = load.PackagesPerLoad;
            }
        }
    }

    private static bool HasPartial(
        IReadOnlyList<Model_ReceivingLoad>? loads,
        System.Func<Model_ReceivingLoad, bool> hasValue
    )
    {
        if (loads is null || loads.Count < 2)
        {
            return false;
        }

        var hasAnyValue = false;
        var hasBlankValue = false;

        foreach (var load in loads)
        {
            if (hasValue(load))
            {
                hasAnyValue = true;
            }
            else
            {
                hasBlankValue = true;
            }

            if (hasAnyValue && hasBlankValue)
            {
                return true;
            }
        }

        return false;
    }
}
