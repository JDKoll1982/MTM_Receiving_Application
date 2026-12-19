using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Lightweight connection-only Infor Visual reachability probe.
/// </summary>
public interface Interface_InforVisualConnectivityProbe
{
    /// <summary>Returns <see langword="true"/> when a connection can be opened right now.</summary>
    Task<bool> ProbeAsync(CancellationToken cancellationToken = default);
}
