using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Runs an Infor Visual read live-first and falls back to the shared <c>mtm_mock</c> mirror only on
/// confirmed unreachability.
/// </summary>
public interface Interface_InforVisualQueryGateway
{
    /// <summary>
    /// Executes an Infor Visual read shape.
    /// </summary>
    /// <param name="shapeKey">Stable shape key; its mirror procedure is <c>sp_visual_&lt;shapeKey&gt;_get</c>.</param>
    /// <param name="liveQueryResourcePath">Embedded query resource name (for example <c>01_GetPOWithParts.sql</c>).</param>
    /// <param name="liveParameters">Parameters for the live query, keyed without or with a leading @.</param>
    /// <param name="cacheParameters">Parameters for the mirror get procedure, keyed as <c>p_*</c>.</param>
    /// <param name="cancellationToken">Caller cancellation token.</param>
    Task<Model_InforVisualQueryResult> ReadAsync(
        string shapeKey,
        string liveQueryResourcePath,
        IReadOnlyDictionary<string, object?> liveParameters,
        IReadOnlyDictionary<string, object?> cacheParameters,
        CancellationToken cancellationToken = default);
}
