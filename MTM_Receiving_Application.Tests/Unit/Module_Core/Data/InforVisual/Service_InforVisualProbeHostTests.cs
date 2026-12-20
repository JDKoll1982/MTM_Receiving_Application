using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualProbeHostTests
{
    [Fact]
    public async Task PrimeAsync_ShouldRefreshStatusAfterEachProbe_WhenTheSourceStaysUnreachable()
    {
        var detector = new SequencedDetector(false, false);
        var status = new CountingStatusProvider();
        var host = new Service_InforVisualProbeHost(detector, statusProvider: status);

        await host.PrimeAsync();

        detector.ProbeCount.Should().Be(2);
        status.RefreshCount.Should().Be(2);
    }

    [Fact]
    public async Task PrimeAsync_ShouldRefreshStatusOnce_WhenTheFirstProbeReachesLive()
    {
        var detector = new SequencedDetector(true);
        var status = new CountingStatusProvider();
        var host = new Service_InforVisualProbeHost(detector, statusProvider: status);

        await host.PrimeAsync();

        detector.ProbeCount.Should().Be(1);
        status.RefreshCount.Should().Be(1);
    }

    private sealed class SequencedDetector : Interface_InforVisualReachabilityDetector
    {
        private readonly Queue<bool> _results;

        public SequencedDetector(params bool[] results)
        {
            _results = new Queue<bool>(results);
        }

        public int ProbeCount { get; private set; }

        public Model_InforVisualReadStatus Current { get; private set; } =
            Model_InforVisualReadStatus.Unknown;

        public event EventHandler<Model_InforVisualReadStatus>? StateChanged;

        public Task ProbeAsync(CancellationToken cancellationToken = default)
        {
            ProbeCount++;
            var next = _results.Count > 0 && _results.Dequeue()
                ? Model_InforVisualReadStatus.Live
                : Model_InforVisualReadStatus.Cached;
            if (next != Current)
            {
                Current = next;
                StateChanged?.Invoke(this, next);
            }
            return Task.CompletedTask;
        }
    }

    private sealed class CountingStatusProvider : Interface_InforVisualCachedDataStatusProvider
    {
        public int RefreshCount { get; private set; }

        public Model_InforVisualCachedDataSnapshot Current { get; } = new();

        public event EventHandler<Model_InforVisualCachedDataSnapshot>? Changed
        {
            add { }
            remove { }
        }

        public Task RefreshAsync(CancellationToken cancellationToken = default)
        {
            RefreshCount++;
            return Task.CompletedTask;
        }
    }
}
