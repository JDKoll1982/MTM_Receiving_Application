using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Models.Master;

namespace MTM_Receiving_Application.Module_Core.Helpers.Master;

/// <summary>
/// Summarizes the selected master-label rows as package types, total packages, and package sizes:
/// <c>Boxes: 6 (5 @ 60 EA, 1 @ 18 EA)</c>.
/// </summary>
public static class Helper_MasterLabelPackageSummary
{
    public static string Build(IReadOnlyList<Model_MasterLabelSourceRow>? rows)
    {
        if (rows is null || rows.Count == 0)
        {
            return string.Empty;
        }

        var groups = new List<PackageTypeGroup>();

        foreach (var row in rows)
        {
            var packageCount = PackageCount(row);
            if (packageCount <= 0)
            {
                continue;
            }

            var typeName = string.IsNullOrWhiteSpace(row.PackageTypeName)
                ? "Packages"
                : row.PackageTypeName.Trim();
            var unit = string.IsNullOrWhiteSpace(row.UnitOfMeasure)
                ? "EA"
                : row.UnitOfMeasure.Trim();
            var perPackage =
                row.WeightPerPackage > 0
                    ? row.WeightPerPackage
                    : row.WeightQuantity > 0
                        ? row.WeightQuantity / packageCount
                        : 0m;

            var group = groups.FirstOrDefault(candidate =>
                string.Equals(candidate.Name, typeName, StringComparison.OrdinalIgnoreCase)
            );
            if (group is null)
            {
                group = new PackageTypeGroup(typeName);
                groups.Add(group);
            }

            group.TotalPackages += packageCount;
            var detail = group.Details.FirstOrDefault(candidate =>
                candidate.PerPackage == perPackage
                && string.Equals(candidate.Unit, unit, StringComparison.OrdinalIgnoreCase)
            );
            if (detail is null)
            {
                group.Details.Add(new PackageDetail(packageCount, perPackage, unit));
            }
            else
            {
                detail.Count += packageCount;
            }
        }

        return string.Join(
            "; ",
            groups.Select(group =>
                $"{group.Name}: {group.TotalPackages} ({string.Join(", ", group.Details.Select(FormatDetail))})"
            )
        );
    }

    private static int PackageCount(Model_MasterLabelSourceRow row)
    {
        if (row.PackagesPerLoad > 0)
        {
            return row.PackagesPerLoad;
        }

        return row.WeightPerPackage > 0 && row.WeightQuantity > 0
            ? (int)Math.Ceiling(row.WeightQuantity / row.WeightPerPackage)
            : 0;
    }

    private static string FormatDetail(PackageDetail detail) =>
        $"{detail.Count} @ {FormatQuantity(detail.PerPackage)} {detail.Unit}";

    private static string FormatQuantity(decimal value) =>
        value.ToString("#,##0.##", CultureInfo.InvariantCulture);

    private sealed class PackageTypeGroup(string name)
    {
        public string Name { get; } = name;

        public int TotalPackages { get; set; }

        public List<PackageDetail> Details { get; } = [];
    }

    private sealed class PackageDetail(int count, decimal perPackage, string unit)
    {
        public int Count { get; set; } = count;

        public decimal PerPackage { get; } = perPackage;

        public string Unit { get; } = unit;
    }
}
