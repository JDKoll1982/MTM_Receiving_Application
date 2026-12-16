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
        int employeeNumber,
        DateTime? now = null
    )
    {
        ArgumentNullException.ThrowIfNull(rows);

        var relativeTo = now ?? DateTime.Now;

        return rows
            .Where(row => clearAllRows || (row.EmployeeNumber ?? 0) == employeeNumber)
            .OrderBy(row => row.PartId, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.PoNumber ?? string.Empty, StringComparer.OrdinalIgnoreCase)
            .ThenBy(row => row.LoadNumber)
            .Select(row => BuildItem(row, relativeTo))
            .ToArray();
    }

    private static Model_Shared_ClearLabelDataDialogItem BuildItem(
        Model_DunnageLoad row,
        DateTime relativeTo
    )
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

        var enteredAt = row.CreatedDate != default ? row.CreatedDate : row.ReceivedDate;
        if (enteredAt != default)
        {
            ownerParts.Add(enteredAt.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture));
            ownerParts.Add(FormatTime(enteredAt));
            ownerParts.Add(FormatRelativeAge(enteredAt, relativeTo));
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
            Owner = string.Join(" - ", ownerParts),
        };
    }

    private static string FormatTime(DateTime value) =>
        value
            .ToString("hh:mm tt", CultureInfo.InvariantCulture)
            .Replace("AM", "A.M.", StringComparison.Ordinal)
            .Replace("PM", "P.M.", StringComparison.Ordinal);

    private static string FormatRelativeAge(DateTime enteredAt, DateTime relativeTo)
    {
        var age = relativeTo - enteredAt;
        if (age < TimeSpan.Zero)
        {
            age = TimeSpan.Zero;
        }

        if (age.TotalMinutes < 1)
        {
            return "just now";
        }

        if (age.TotalHours < 1)
        {
            return FormatAgeAmount(age.TotalMinutes, "minute");
        }

        return age.TotalDays < 1
            ? FormatAgeAmount(age.TotalHours, "hour")
            : FormatAgeAmount(age.TotalDays, "day");
    }

    private static string FormatAgeAmount(double amount, string unit)
    {
        var rounded = Math.Round(amount, 2);
        var label = rounded == 1d ? unit : $"{unit}s";
        return $"{rounded.ToString("0.##", CultureInfo.InvariantCulture)} {label} ago";
    }
}
