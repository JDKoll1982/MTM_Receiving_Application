using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Globalization;
using System.Linq;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Turns materialized Infor Visual / mirror rows into a <see cref="DbDataReader"/> so existing row
/// mapping code can read live and cached rows through one code path.
/// </summary>
public static class Helper_InforVisualRowData
{
    /// <summary>Builds a reader over rows that were already materialized.</summary>
    public static DbDataReader CreateReader(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows)
    {
        var table = new DataTable();
        if (rows.Count > 0)
        {
            foreach (var column in rows[0].Keys)
            {
                table.Columns.Add(column, typeof(object));
            }
        }

        foreach (var row in rows)
        {
            var dataRow = table.NewRow();
            foreach (var column in table.Columns.Cast<DataColumn>())
            {
                dataRow[column.ColumnName] = row.TryGetValue(column.ColumnName, out var value) && value is not null
                    ? value
                    : DBNull.Value;
            }

            table.Rows.Add(dataRow);
        }

        return table.CreateDataReader();
    }

    /// <summary>Reads a string value from a materialized row, or an empty string when absent/null.</summary>
    public static string GetString(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null && value is not DBNull
            ? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            : string.Empty;

    /// <summary>Reads a nullable string value from a materialized row.</summary>
    public static string? GetNullableString(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null && value is not DBNull
            ? Convert.ToString(value, CultureInfo.InvariantCulture)
            : null;
}
