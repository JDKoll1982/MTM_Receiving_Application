using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Reads per-shape freshness from the shared <c>mtm_mock</c> mirror.
/// </summary>
public interface Interface_InforVisualMirrorFreshnessReader
{
    /// <summary>
    /// Returns freshness for one shape, or for every shape when <paramref name="shapeKey"/> is null or empty.
    /// </summary>
    /// <param name="shapeKey">Optional shape key to filter by.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    Task<IReadOnlyList<Model_InforVisualMirrorFreshness>> GetFreshnessAsync(
        string? shapeKey = null,
        CancellationToken cancellationToken = default
    );
}
