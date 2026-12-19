using System;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Two consecutive probe failures move to <see cref="Model_InforVisualReadStatus.Cached"/>; one success
/// returns to <see cref="Model_InforVisualReadStatus.Live"/>.
/// </summary>
public sealed class Service_InforVisualReachabilityDetector : Interface_InforVisualReachabilityDetector
{
    internal const int FailuresBeforeCached = 2;

    private readonly Interface_InforVisualConnectivityProbe _probe;
    private readonly object _gate = new();
    private int _consecutiveFailures;
    private Model_InforVisualReadStatus _current = Model_InforVisualReadStatus.Unknown;

    public Service_InforVisualReachabilityDetector(Interface_InforVisualConnectivityProbe probe)
    {
        _probe = probe ?? throw new ArgumentNullException(nameof(probe));
    }

    public Model_InforVisualReadStatus Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    public event EventHandler<Model_InforVisualReadStatus>? StateChanged;

    public async Task ProbeAsync(CancellationToken cancellationToken = default)
    {
        var reachable = await _probe.ProbeAsync(cancellationToken).ConfigureAwait(false);

        Model_InforVisualReadStatus? changed = null;
        lock (_gate)
        {
            if (reachable)
            {
                _consecutiveFailures = 0;
                if (_current != Model_InforVisualReadStatus.Live)
                {
                    _current = Model_InforVisualReadStatus.Live;
                    changed = _current;
                }
            }
            else
            {
                _consecutiveFailures++;
                if (_consecutiveFailures >= FailuresBeforeCached && _current != Model_InforVisualReadStatus.Cached)
                {
                    _current = Model_InforVisualReadStatus.Cached;
                    changed = _current;
                }
            }
        }

        if (changed.HasValue)
        {
            StateChanged?.Invoke(this, changed.Value);
        }
    }
}
