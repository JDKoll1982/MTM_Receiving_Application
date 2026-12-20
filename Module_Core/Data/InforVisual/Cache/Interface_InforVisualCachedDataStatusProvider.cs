using System;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Exposes the cached-data status the shell notice renders.
/// </summary>
public interface Interface_InforVisualCachedDataStatusProvider
{
    /// <summary>The latest snapshot.</summary>
    Model_InforVisualCachedDataSnapshot Current { get; }

    /// <summary>Raised whenever the snapshot changes.</summary>
    event EventHandler<Model_InforVisualCachedDataSnapshot>? Changed;

    /// <summary>Re-reads the reachability state and, when cached, the mirror freshness.</summary>
    Task RefreshAsync(CancellationToken cancellationToken = default);
}
