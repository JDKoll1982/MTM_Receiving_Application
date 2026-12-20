using System;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Freshness of one <c>mtm_mock</c> mirror shape as reported by <c>sp_visual_read_shape_freshness_get</c>.
/// </summary>
public sealed class Model_InforVisualMirrorFreshness
{
    /// <summary>Stable snake_case shape key.</summary>
    public string ShapeKey { get; init; } = string.Empty;

    /// <summary>Latest successful refresh time in UTC, or null when the mirror holds no refreshed row.</summary>
    public DateTime? RefreshedUtc { get; init; }

    /// <summary>Whether the live mirror still holds only baseline seed content.</summary>
    public bool IsSeedContentOnly { get; init; }

    /// <summary>Number of rows currently in the live mirror.</summary>
    public int RowCount { get; init; }
}
