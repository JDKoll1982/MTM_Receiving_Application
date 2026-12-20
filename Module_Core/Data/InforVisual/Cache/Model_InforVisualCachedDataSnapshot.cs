using System;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Cached-data status shown by the shell notice: reachability, mirror freshness and age.
/// </summary>
public sealed class Model_InforVisualCachedDataSnapshot
{
    /// <summary>Settled Infor Visual reachability state.</summary>
    public Model_InforVisualReadStatus Status { get; init; }

    /// <summary>Whether the status could read freshness from the mirror.</summary>
    public bool IsFreshnessAvailable { get; init; }

    /// <summary>Latest successful mirror refresh in UTC, when one has landed.</summary>
    public DateTime? LastRefreshedUtc { get; init; }

    /// <summary>Age of the cached data at the time the status was refreshed.</summary>
    public TimeSpan? CachedDataAge { get; init; }

    /// <summary>Whether every shape still holds baseline seed content only.</summary>
    public bool IsSeedContentOnly { get; init; }

    /// <summary>Whether the notice should be shown because cached data is in use.</summary>
    public bool IsCachedDataInUse => Status == Model_InforVisualReadStatus.Cached;
}
