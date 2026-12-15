using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_Volvo.Helpers;

/// <summary>
/// Maps queued Volvo generated-label rows into the shared Clear Label Data preview.
/// </summary>
public static class Helper_VolvoClearLabelData
{
    public static IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> BuildItems(
        IEnumerable<Model_VolvoGeneratedLabelData> rows,
        bool clearAllRows,
        int employeeNumber
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        return rows
            .Where(row => clearAllRows || (row.EmployeeNumber ?? 0) == employeeNumber)
            .OrderBy(row => row.PartNumber, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.ShipmentNumber)
            .ThenBy(row => row.SkidNumber)
            .Select(BuildItem)
            .ToArray();
    }

    private static Model_Shared_ClearLabelDataDialogItem BuildItem(
        Model_VolvoGeneratedLabelData row
    )
    {
        var subtitleParts = new List<string> { $"Shipment #{row.ShipmentNumber}" };

        if (row.ShipmentDate != default)
        {
            subtitleParts.Add(row.ShipmentDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture));
        }

        if (!string.IsNullOrWhiteSpace(row.PartDescription))
        {
            subtitleParts.Add(row.PartDescription.Trim());
        }

        return new Model_Shared_ClearLabelDataDialogItem
        {
            Title = string.IsNullOrWhiteSpace(row.PartNumber) ? "(no part)" : row.PartNumber.Trim(),
            Subtitle = string.Join(" · ", subtitleParts),
            Detail = $"Qty {row.Quantity} · Skid {row.SkidNumber} of {row.TotalSkids}",
            Owner = row.EmployeeNumber is > 0 ? $"Emp {row.EmployeeNumber}" : "Unassigned",
        };
    }
}
