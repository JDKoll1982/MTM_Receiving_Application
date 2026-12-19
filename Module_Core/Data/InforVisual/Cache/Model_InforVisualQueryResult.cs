using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Classified outcome of one Infor Visual read attempt.
/// </summary>
public enum InforVisualQueryStatus
{
    Ok = 0,
    Unreachable = 1,
    Failed = 2,
}

/// <summary>
/// The result of a classified Infor Visual read: live rows, cached rows, or a surfaced failure.
/// </summary>
public sealed class Model_InforVisualQueryResult
{
    /// <summary>Classification of the attempt.</summary>
    public InforVisualQueryStatus Status { get; init; }

    /// <summary>The rows returned, keyed by column name (case-insensitive).</summary>
    public IReadOnlyList<IReadOnlyDictionary<string, object?>> Rows { get; init; } = [];

    /// <summary>Failure reason when <see cref="Status"/> is not <see cref="InforVisualQueryStatus.Ok"/>.</summary>
    public string? Reason { get; init; }

    /// <summary>Whether the rows were served from the <c>mtm_mock</c> mirror.</summary>
    public bool ServedFromCache { get; init; }

    public static Model_InforVisualQueryResult Ok(IReadOnlyList<IReadOnlyDictionary<string, object?>> rows, bool servedFromCache) =>
        new() { Status = InforVisualQueryStatus.Ok, Rows = rows, ServedFromCache = servedFromCache };

    public static Model_InforVisualQueryResult Unreachable(string reason) =>
        new() { Status = InforVisualQueryStatus.Unreachable, Reason = reason };

    public static Model_InforVisualQueryResult Failed(string reason) =>
        new() { Status = InforVisualQueryStatus.Failed, Reason = reason };
}
