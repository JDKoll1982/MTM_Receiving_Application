using System;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Tracks Infor Visual reachability with hysteresis, driven only by the connectivity probe.
/// </summary>
public interface Interface_InforVisualReachabilityDetector
{
    /// <summary>The current settled reachability state.</summary>
    Model_InforVisualReadStatus Current { get; }

    /// <summary>Raised when the state changes.</summary>
    event EventHandler<Model_InforVisualReadStatus>? StateChanged;

    /// <summary>Runs one probe and updates the state.</summary>
    Task ProbeAsync(CancellationToken cancellationToken = default);
}
