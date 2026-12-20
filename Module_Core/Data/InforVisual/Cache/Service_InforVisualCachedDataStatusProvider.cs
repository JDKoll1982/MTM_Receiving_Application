using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Tracks the cached-data status the shell notice renders: the detector's reachability verdict and,
/// while cached, the mirror's last successful refresh time, age and seed-only state.
/// </summary>
/// <remarks>
/// Age is informational only. Data is never refused because it is old; a cache that cannot be read
/// leaves freshness unknown rather than hiding that Infor Visual is unreachable.
/// </remarks>
public sealed class Service_InforVisualCachedDataStatusProvider
    : Interface_InforVisualCachedDataStatusProvider
{
    private readonly Interface_InforVisualReachabilityDetector _detector;
    private readonly Interface_InforVisualMirrorFreshnessReader? _freshnessReader;
    private readonly TimeProvider _timeProvider;
    private readonly object _gate = new();
    private Model_InforVisualCachedDataSnapshot _current;

    /// <summary>Creates the provider.</summary>
    /// <param name="detector">The reachability detector whose state is published.</param>
    /// <param name="freshnessReader">
    /// Supplies cached-data age. Optional so the notice still works when the cache is not configured;
    /// the age is then unknown rather than wrong.
    /// </param>
    /// <param name="timeProvider">Time source for the age calculation.</param>
    public Service_InforVisualCachedDataStatusProvider(
        Interface_InforVisualReachabilityDetector detector,
        Interface_InforVisualMirrorFreshnessReader? freshnessReader = null,
        TimeProvider? timeProvider = null
    )
    {
        _detector = detector ?? throw new ArgumentNullException(nameof(detector));
        _freshnessReader = freshnessReader;
        _timeProvider = timeProvider ?? TimeProvider.System;
        _current = new Model_InforVisualCachedDataSnapshot { Status = detector.Current };
        _detector.StateChanged += OnDetectorStateChanged;
    }

    /// <inheritdoc />
    public Model_InforVisualCachedDataSnapshot Current
    {
        get
        {
            lock (_gate)
            {
                return _current;
            }
        }
    }

    /// <inheritdoc />
    public event EventHandler<Model_InforVisualCachedDataSnapshot>? Changed;

    /// <inheritdoc />
    public async Task RefreshAsync(CancellationToken cancellationToken = default)
    {
        var status = _detector.Current;
        var snapshot = new Model_InforVisualCachedDataSnapshot { Status = status };

        if (status == Model_InforVisualReadStatus.Cached && _freshnessReader is not null)
        {
            try
            {
                var freshness = await _freshnessReader
                    .GetFreshnessAsync(shapeKey: null, cancellationToken)
                    .ConfigureAwait(false);

                var (lastRefreshedUtc, isSeedContentOnly) = Summarize(freshness);
                TimeSpan? age = null;
                if (!isSeedContentOnly && lastRefreshedUtc is { } refreshedUtc)
                {
                    var elapsed = _timeProvider.GetUtcNow().UtcDateTime - refreshedUtc;
                    age = elapsed < TimeSpan.Zero ? TimeSpan.Zero : elapsed;
                }

                snapshot = new Model_InforVisualCachedDataSnapshot
                {
                    Status = status,
                    IsFreshnessAvailable = true,
                    LastRefreshedUtc = isSeedContentOnly ? null : lastRefreshedUtc,
                    CachedDataAge = age,
                    IsSeedContentOnly = isSeedContentOnly,
                };
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                throw;
            }
            catch (Exception)
            {
                // An unreadable cache must not hide the unreachable state: freshness stays unknown.
                snapshot = new Model_InforVisualCachedDataSnapshot { Status = status };
            }
        }

        Publish(snapshot);
    }

    private void OnDetectorStateChanged(
        object? sender,
        Model_InforVisualReadStatus status
    )
    {
        // Entering Cached waits for the probe host's RefreshAsync so the notice opens with freshness;
        // leaving Cached clears the notice immediately.
        if (status != Model_InforVisualReadStatus.Cached)
        {
            Publish(new Model_InforVisualCachedDataSnapshot { Status = status });
        }
    }

    private void Publish(Model_InforVisualCachedDataSnapshot snapshot)
    {
        bool changed;
        lock (_gate)
        {
            changed = !AreEquivalent(_current, snapshot);
            _current = snapshot;
        }

        if (changed)
        {
            Changed?.Invoke(this, snapshot);
        }
    }

    internal static (DateTime? LastRefreshedUtc, bool IsSeedContentOnly) Summarize(
        IReadOnlyList<Model_InforVisualMirrorFreshness> freshness
    )
    {
        ArgumentNullException.ThrowIfNull(freshness);

        var refreshes = freshness
            .Where(entry => entry.RefreshedUtc.HasValue)
            .Select(entry => entry.RefreshedUtc!.Value)
            .ToList();

        return (
            refreshes.Count == 0 ? null : refreshes.Max(),
            freshness.Count == 0 || freshness.All(entry => entry.IsSeedContentOnly)
        );
    }

    private static bool AreEquivalent(
        Model_InforVisualCachedDataSnapshot left,
        Model_InforVisualCachedDataSnapshot right
    ) =>
        left.Status == right.Status
        && left.IsFreshnessAvailable == right.IsFreshnessAvailable
        && left.LastRefreshedUtc == right.LastRefreshedUtc
        && left.CachedDataAge == right.CachedDataAge
        && left.IsSeedContentOnly == right.IsSeedContentOnly;
}
