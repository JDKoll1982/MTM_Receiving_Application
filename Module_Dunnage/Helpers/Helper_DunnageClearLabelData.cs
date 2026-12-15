using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Shared.Models.Dialogs;

namespace MTM_Receiving_Application.Module_Dunnage.Helpers;

/// <summary>
/// Maps queued non-inventoried label rows into the shared Clear Label Data preview.
/// </summary>
public static class Helper_DunnageClearLabelData
{
    public static IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> BuildItems(
        IEnumerable<Model_DunnageLoad> rows,
        bool clearAllRows,
        int employeeNumber
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        return rows
            .Where(row => clearAllRows || (row.EmployeeNumber ?? 0) == employeeNumber)
            .OrderBy(row => row.PartId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.PoNumber ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.LoadNumber)
            .Select(BuildItem)
            .ToArray();
    }

    private static Model_Shared_ClearLabelDataDialogItem BuildItem(Model_DunnageLoad row)
    {
        var subtitleParts = new List<string>();
        var typeName = string.IsNullOrWhiteSpace(row.TypeName) ? row.DunnageType : row.TypeName;
        if (!string.IsNullOrWhiteSpace(typeName))
        {
            subtitleParts.Add(typeName.Trim());
        }

        if (!string.IsNullOrWhiteSpace(row.PoNumber))
        {
            subtitleParts.Add($"PO {row.PoNumber.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(row.Location))
        {
            subtitleParts.Add($"Loc {row.Location.Trim()}");
        }

        if (!string.IsNullOrWhiteSpace(row.LabelNumber))
        {
            subtitleParts.Add($"Label {row.LabelNumber.Trim()}");
        }

        var ownerParts = new List<string>();
        if (!string.IsNullOrWhiteSpace(row.CreatedBy))
        {
            ownerParts.Add(row.CreatedBy.Trim());
        }
        else if (row.EmployeeNumber is > 0)
        {
            ownerParts.Add($"Emp {row.EmployeeNumber}");
        }

        if (row.ReceivedDate != default)
        {
            ownerParts.Add(row.ReceivedDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture));
        }

        var detail = $"Qty {row.QuantityDisplay}";
        if (
            !string.IsNullOrWhiteSpace(row.QuantityType)
            && !row.QuantityType.Equals("Quantity", StringComparison.OrdinalIgnoreCase)
        )
        {
            detail += $" {row.QuantityType.Trim()}";
        }

        return new Model_Shared_ClearLabelDataDialogItem
        {
            Title = string.IsNullOrWhiteSpace(row.PartId) ? "(no part)" : row.PartId.Trim(),
            Subtitle = string.Join(" · ", subtitleParts),
            Detail = detail,
            Owner = string.Join(" · ", ownerParts),
        };
    }
}
