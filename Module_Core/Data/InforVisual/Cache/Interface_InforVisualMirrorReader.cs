using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Reads one shape's rows from the <c>mtm_mock</c> mirror through its get procedure.
/// </summary>
public interface Interface_InforVisualMirrorReader
{
    /// <summary>Calls the shape's get procedure and returns its rows keyed by column name.</summary>
    Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteQueryAsync(
        string procedureName,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default);
}
