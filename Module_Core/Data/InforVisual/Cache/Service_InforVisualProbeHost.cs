using System;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Runs the connectivity probe independently of the read path so outage hysteresis and recovery are driven
/// only by probes. Never refreshes the mirror and never throws into startup.
/// </summary>
public sealed class Service_InforVisualProbeHost : IAsyncDisposable
{
    public static readonly TimeSpan LiveProbeInterval = TimeSpan.FromSeconds(30);
    public static readonly TimeSpan CachedProbeInterval = TimeSpan.FromMinutes(5);

    private readonly Interface_InforVisualReachabilityDetector _detector;
    private readonly Interface_InforVisualCachedDataStatusProvider? _statusProvider;
    private readonly TimeSpan _liveInterval;
    private readonly TimeSpan _cachedInterval;
    private readonly SemaphoreSlim _probeGate = new(1, 1);
    private Task? _loop;
    private CancellationTokenSource? _loopSource;

    public Service_InforVisualProbeHost(
        Interface_InforVisualReachabilityDetector detector,
        TimeSpan? liveInterval = null,
        TimeSpan? cachedInterval = null,
        Interface_InforVisualCachedDataStatusProvider? statusProvider = null)
    {
        _detector = detector ?? throw new ArgumentNullException(nameof(detector));
        _liveInterval = liveInterval ?? LiveProbeInterval;
        _cachedInterval = cachedInterval ?? CachedProbeInterval;
        _statusProvider = statusProvider;
    }

    /// <summary>Whether the background probe loop is running.</summary>
    public bool IsRunning => _loop is { IsCompleted: false };

    /// <summary>Starts the probe loop; the first probe runs immediately.</summary>
    public void Start(CancellationToken cancellationToken = default)
    {
        if (IsRunning)
        {
            return;
        }

        _loopSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        var token = _loopSource.Token;
        _loop = Task.Run(() => RunAsync(token), CancellationToken.None);
    }

    /// <summary>
    /// Establishes the first verdict before normal workflow reads where feasible: up to the failure threshold
    /// back-to-back probes. Must never throw and never refreshes the mirror.
    /// </summary>
    public async Task PrimeAsync(CancellationToken cancellationToken = default)
    {
        try
        {
            for (var attempt = 0; attempt < Service_InforVisualReachabilityDetector.FailuresBeforeCached; attempt++)
            {
                await ProbeOnceAsync(cancellationToken).ConfigureAwait(false);
                if (_detector.Current == Model_InforVisualReadStatus.Live)
                {
                    return;
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
        }
        catch
        {
            // Priming must not throw into application startup.
        }
    }

    private async Task RunAsync(CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            try
            {
                await ProbeOnceAsync(cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                break;
            }
            catch
            {
                // Losing reachability visibility must never take the application down.
            }

            var delay = _detector.Current == Model_InforVisualReadStatus.Cached ? _cachedInterval : _liveInterval;
            try
            {
                await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
                break;
            }
        }
    }

    private async Task ProbeOnceAsync(CancellationToken cancellationToken)
    {
        await _probeGate.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            await _detector.ProbeAsync(cancellationToken).ConfigureAwait(false);

            if (_statusProvider is not null)
            {
                await _statusProvider.RefreshAsync(cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _probeGate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_loopSource is not null)
        {
            await _loopSource.CancelAsync().ConfigureAwait(false);
        }

        if (_loop is not null)
        {
            try
            {
                await _loop.ConfigureAwait(false);
            }
            catch (OperationCanceledException)
            {
            }
        }

        _loopSource?.Dispose();
        _probeGate.Dispose();
    }
}
