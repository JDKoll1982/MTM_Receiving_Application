using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Reads shape freshness from the shared <c>mtm_mock</c> mirror through
/// <c>sp_visual_read_shape_freshness_get</c>.
/// </summary>
public sealed class Service_InforVisualMirrorFreshnessReader
    : Interface_InforVisualMirrorFreshnessReader
{
    /// <summary>Name of the freshness report procedure.</summary>
    public const string FreshnessProcedureName = "sp_visual_read_shape_freshness_get";

    private readonly Interface_InforVisualMirrorReader _mirrorReader;

    /// <summary>Creates the reader over the shared mirror reader.</summary>
    /// <param name="mirrorReader">Executes stored procedures against the cache schema.</param>
    public Service_InforVisualMirrorFreshnessReader(Interface_InforVisualMirrorReader mirrorReader)
    {
        _mirrorReader = mirrorReader ?? throw new ArgumentNullException(nameof(mirrorReader));
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<Model_InforVisualMirrorFreshness>> GetFreshnessAsync(
        string? shapeKey = null,
        CancellationToken cancellationToken = default
    )
    {
        var parameters = new Dictionary<string, object?>
        {
            ["p_shape_key"] = string.IsNullOrWhiteSpace(shapeKey) ? null : shapeKey,
        };

        var rows = await _mirrorReader
            .ExecuteQueryAsync(FreshnessProcedureName, parameters, cancellationToken)
            .ConfigureAwait(false);

        var results = new List<Model_InforVisualMirrorFreshness>(rows.Count);
        foreach (var row in rows)
        {
            results.Add(
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = ReadString(row, "shape_key"),
                    RefreshedUtc = ReadNullableUtc(row, "refreshed_utc"),
                    IsSeedContentOnly = ReadBoolean(row, "is_seed_content"),
                    RowCount = ReadInt(row, "row_count"),
                }
            );
        }

        return results;
    }

    private static string ReadString(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null
            ? Convert.ToString(value, CultureInfo.InvariantCulture) ?? string.Empty
            : string.Empty;

    private static DateTime? ReadNullableUtc(IReadOnlyDictionary<string, object?> row, string key)
    {
        if (
            !row.TryGetValue(key, out var value)
            || value is null
            || value is DBNull
        )
        {
            return null;
        }

        if (value is DateTime dateTime)
        {
            return DateTime.SpecifyKind(dateTime, DateTimeKind.Utc);
        }

        return DateTime.TryParse(
            Convert.ToString(value, CultureInfo.InvariantCulture),
            CultureInfo.InvariantCulture,
            DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal,
            out var parsed
        )
            ? parsed
            : null;
    }

    private static bool ReadBoolean(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value)
        && value is not null
        && Convert.ToInt64(value, CultureInfo.InvariantCulture) != 0;

    private static int ReadInt(IReadOnlyDictionary<string, object?> row, string key) =>
        row.TryGetValue(key, out var value) && value is not null
            ? Convert.ToInt32(value, CultureInfo.InvariantCulture)
            : 0;
}
