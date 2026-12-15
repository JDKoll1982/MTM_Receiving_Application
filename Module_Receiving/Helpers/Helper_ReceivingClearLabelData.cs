using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Maps queued receiving rows into the shared Clear Label Data preview.
/// </summary>
public static class Helper_ReceivingClearLabelData
{
    public static IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> BuildItems(
        IEnumerable<Model_ReceivingLoad> rows,
        bool clearAllRows,
        int employeeNumber
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        return rows
            .Where(row => clearAllRows || row.EmployeeNumber == employeeNumber)
            .OrderBy(row => row.PartID, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.PoNumber ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.LoadNumber)
            .Select(BuildItem)
            .ToArray();
    }

    private static Model_Shared_ClearLabelDataDialogItem BuildItem(Model_ReceivingLoad row)
    {
        var subtitleParts = new List<string>
        {
            string.IsNullOrWhiteSpace(row.PoNumber) ? "Non-PO" : $"PO {row.PoNumber}",
        };

        if (!string.IsNullOrWhiteSpace(row.InitialLocation))
        {
            subtitleParts.Add($"Loc {row.InitialLocation.Trim()}");
        }

        if (row.LoadNumber > 0)
        {
            subtitleParts.Add($"Load {row.LoadNumber}");
        }

        var ownerParts = new List<string>();
        if (row.EmployeeNumber > 0)
        {
            ownerParts.Add($"Emp {row.EmployeeNumber}");
        }

        if (row.ReceivedDate != default)
        {
            ownerParts.Add(row.ReceivedDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture));
        }

        var quantity = row.WeightQuantity.ToString("0.##", CultureInfo.InvariantCulture);
        var unitOfMeasure = string.IsNullOrWhiteSpace(row.UnitOfMeasure)
            ? string.Empty
            : $" {row.UnitOfMeasure.Trim()}";

        return new Model_Shared_ClearLabelDataDialogItem
        {
            Title = string.IsNullOrWhiteSpace(row.PartID) ? "(no part)" : row.PartID.Trim(),
            Subtitle = string.Join(" · ", subtitleParts),
            Detail = $"Qty {quantity}{unitOfMeasure}",
            Owner = string.Join(" · ", ownerParts),
        };
    }
}
