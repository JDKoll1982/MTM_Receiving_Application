using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Helpers;

/// <summary>
/// Narrows Edit Mode's loaded rows by text, over every column the row is read from the
/// database with rather than only the columns the grid happens to show.
/// </summary>
/// <remarks>
/// A clerk chasing one skid usually knows a value that is not on screen - the PO status, the
/// package count, the user who entered it, the quality-hold flag. Searching only the visible
/// columns makes those rows unreachable without re-sorting the grid by something else. Every
/// match is a case-insensitive substring test over the value as the clerk would read it, and
/// nothing is compared numerically, so "1" finds 10070 as well as load 1.
/// </remarks>
public static class Helper_ReceivingLoadSearch
{
    /// <summary>The option that searches every column, and the value a fresh page starts on.</summary>
    public const string AllFieldsKey = "All Fields";

    private static readonly string[] s_columnKeysInOrder =
    [
        AllFieldsKey,
        "Part ID",
        "Part Description",
        "Part Type",
        "PO Number",
        "PO Line",
        "PO Status",
        "PO Due Date",
        "Qty Ordered",
        "Unit of Measure",
        "Vendor",
        "Heat/Lot",
        "Heat Shape",
        "Heat Color",
        "Location",
        "Load #",
        "Weight/Qty",
        "Remaining Qty",
        "Packages/Load",
        "Weight/Package",
        "Package Type",
        "Received Date",
        "Created At",
        "User",
        "Employee #",
        "Quality Hold Required",
        "Quality Hold Acknowledged",
        "Hold Restriction",
    ];

    /// <summary>The columns the Find picker offers, all-fields first.</summary>
    public static IReadOnlyList<string> ColumnKeys { get; } = s_columnKeysInOrder;

    /// <summary>
    /// Tests one row against the Find picker's selection.
    /// </summary>
    /// <param name="load">The row to test.</param>
    /// <param name="columnKey">The picker's selection; an unknown or empty key searches every column.</param>
    /// <param name="term">What the clerk typed.</param>
    /// <param name="tokenDelimiter">The character separating search terms, from the user setting.</param>
    /// <returns>True when the row matches every term in the chosen column.</returns>
    public static bool Matches(
        Model_ReceivingLoad load,
        string? columnKey,
        string? term,
        char tokenDelimiter = Helper_SearchTokens.DefaultDelimiter
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        var values = ValuesFor(load, columnKey).ToList();
        return Helper_SearchTokens.MatchesAll(
            term,
            tokenDelimiter,
            wanted => values.Any(value => value.Contains(wanted, StringComparison.OrdinalIgnoreCase))
        );
    }

    /// <summary>
    /// Reads the column a key names, or every column when the key is the all-fields option
    /// or one this build no longer offers.
    /// </summary>
    private static IEnumerable<string> ValuesFor(Model_ReceivingLoad load, string? columnKey) =>
        (columnKey?.Trim() ?? string.Empty) switch
        {
            "Part ID" => (string[])[load.PartID],
            "Part Description" => (string[])[load.PartDescription],
            "Part Type" => (string[])[load.PartType],
            "PO Number" => (string[])[load.PoNumber ?? string.Empty],
            "PO Line" => (string[])[load.PoLineNumber],
            "PO Status" => (string[])[load.PoStatus],
            "PO Due Date" => Dates(load.PoDueDate),
            "Qty Ordered" => Number(load.QtyOrdered),
            "Unit of Measure" => (string[])[load.UnitOfMeasure],
            "Vendor" => (string[])[load.PoVendor],
            "Heat/Lot" => (string[])[load.HeatLotNumber],
            "Heat Shape" => (string[])[load.HeatShapeCode],
            "Heat Color" => (string[])[load.HeatColorCode],
            "Location" => (string[])[load.InitialLocation],
            "Load #" => Number(load.LoadNumber),
            "Weight/Qty" => Number(load.WeightQuantity),
            "Remaining Qty" => Number(load.RemainingQuantity),
            "Packages/Load" => Number(load.PackagesPerLoad),
            "Weight/Package" => Number(load.WeightPerPackage),
            "Package Type" => (string[])[load.PackageTypeName, load.PackageType.ToString()],
            "Received Date" => Dates(load.ReceivedDate),
            "Created At" => Dates(load.CreatedAt),
            "User" => (string[])[load.UserId ?? string.Empty],
            "Employee #" => Number(load.EmployeeNumber),
            "Quality Hold Required" => YesNo(load.IsQualityHoldRequired),
            "Quality Hold Acknowledged" => YesNo(load.IsQualityHoldAcknowledged),
            "Hold Restriction" => (string[])[load.QualityHoldRestrictionType],
            _ => EveryColumn(load),
        };

    private static IEnumerable<string> EveryColumn(Model_ReceivingLoad load) =>
        s_columnKeysInOrder
            .Where(key => key != AllFieldsKey)
            .SelectMany(key => ValuesFor(load, key));

    private static IEnumerable<string> Dates(DateTime? value) =>
        value is { } moment
            ?
            (string[])[
                moment.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
                moment.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture),
            ]
            : (string[])[string.Empty];

    private static IEnumerable<string> Dates(DateTime value) => Dates((DateTime?)value);

    private static IEnumerable<string> Number(decimal value) =>
        (string[])[
            value.ToString("0.##", CultureInfo.InvariantCulture),
            value.ToString("0.00", CultureInfo.InvariantCulture),
        ];

    private static IEnumerable<string> Number(int value) =>
        (string[])[value.ToString(CultureInfo.InvariantCulture)];

    private static IEnumerable<string> YesNo(bool value) => (string[])[value ? "yes" : "no"];
}
