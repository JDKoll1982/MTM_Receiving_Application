using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualCachedDataStatusProviderTests
{
    private static readonly DateTimeOffset s_now = new(2026, 12, 19, 19, 0, 0, TimeSpan.Zero);

    [Fact]
    public async Task RefreshAsync_ShouldPublishLatestRefreshAndAge_WhenDetectorIsCached()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Cached);
        var freshness = new StubFreshnessReader
        {
            Rows =
            [
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = "shape_a",
                    RefreshedUtc = s_now.UtcDateTime.AddMinutes(-30),
                },
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = "shape_b",
                    RefreshedUtc = s_now.UtcDateTime.AddMinutes(-10),
                },
            ],
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );
        var changes = new List<Model_InforVisualCachedDataSnapshot>();
        provider.Changed += (_, snapshot) => changes.Add(snapshot);

        await provider.RefreshAsync();

        changes.Should().ContainSingle();
        var snapshot = changes[0];
        snapshot.IsCachedDataInUse.Should().BeTrue();
        snapshot.IsFreshnessAvailable.Should().BeTrue();
        snapshot.LastRefreshedUtc.Should().Be(s_now.UtcDateTime.AddMinutes(-10));
        snapshot.CachedDataAge.Should().Be(TimeSpan.FromMinutes(10));
        snapshot.IsSeedContentOnly.Should().BeFalse();
        freshness.LastShapeKey.Should().BeNull();
    }

    [Fact]
    public async Task RefreshAsync_ShouldReportSeedContentOnly_WhenNoShapeHasARefreshedRow()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Cached);
        var freshness = new StubFreshnessReader
        {
            Rows =
            [
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = "shape_a",
                    RefreshedUtc = null,
                    IsSeedContentOnly = true,
                },
            ],
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );

        await provider.RefreshAsync();

        var snapshot = provider.Current;
        snapshot.IsFreshnessAvailable.Should().BeTrue();
        snapshot.IsSeedContentOnly.Should().BeTrue();
        snapshot.LastRefreshedUtc.Should().BeNull();
        snapshot.CachedDataAge.Should().BeNull();
    }

    [Fact]
    public async Task RefreshAsync_ShouldLeaveFreshnessUnavailable_WhenFreshnessReadFails()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Cached);
        var freshness = new StubFreshnessReader
        {
            ExceptionToThrow = new InvalidOperationException("mirror unavailable"),
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );

        await provider.RefreshAsync();

        var snapshot = provider.Current;
        snapshot.IsCachedDataInUse.Should().BeTrue();
        snapshot.IsFreshnessAvailable.Should().BeFalse();
        snapshot.LastRefreshedUtc.Should().BeNull();
        snapshot.CachedDataAge.Should().BeNull();
        snapshot.IsSeedContentOnly.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshAsync_ShouldNotReadFreshness_WhenDetectorIsLive()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Live);
        var freshness = new StubFreshnessReader
        {
            ExceptionToThrow = new InvalidOperationException("must not be called"),
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );

        await provider.RefreshAsync();

        freshness.CallCount.Should().Be(0);
        provider.Current.Status.Should().Be(Model_InforVisualReadStatus.Live);
        provider.Current.IsFreshnessAvailable.Should().BeFalse();
    }

    [Fact]
    public async Task RefreshAsync_ShouldRaiseChangedOnce_WhenTheSnapshotDoesNotChange()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Cached);
        var freshness = new StubFreshnessReader
        {
            Rows =
            [
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = "shape_a",
                    RefreshedUtc = s_now.UtcDateTime.AddMinutes(-5),
                },
            ],
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );
        var changeCount = 0;
        provider.Changed += (_, _) => changeCount++;

        await provider.RefreshAsync();
        await provider.RefreshAsync();

        changeCount.Should().Be(1);
    }

    [Fact]
    public async Task RefreshAsync_ShouldClearCachedStatus_WhenDetectorReturnsToLive()
    {
        var detector = new StubDetector(Model_InforVisualReadStatus.Cached);
        var freshness = new StubFreshnessReader
        {
            Rows =
            [
                new Model_InforVisualMirrorFreshness
                {
                    ShapeKey = "shape_a",
                    RefreshedUtc = s_now.UtcDateTime.AddMinutes(-5),
                },
            ],
        };
        var provider = new Service_InforVisualCachedDataStatusProvider(
            detector,
            freshness,
            new FixedTimeProvider(s_now)
        );
        await provider.RefreshAsync();
        provider.Current.IsCachedDataInUse.Should().BeTrue();

        detector.Set(Model_InforVisualReadStatus.Live);

        provider.Current.Status.Should().Be(Model_InforVisualReadStatus.Live);
        provider.Current.IsCachedDataInUse.Should().BeFalse();
    }

    private sealed class FixedTimeProvider : TimeProvider
    {
        private readonly DateTimeOffset _utcNow;

        public FixedTimeProvider(DateTimeOffset utcNow)
        {
            _utcNow = utcNow;
        }

        public override DateTimeOffset GetUtcNow() => _utcNow;
    }

    private sealed class StubDetector : Interface_InforVisualReachabilityDetector
    {
        private Model_InforVisualReadStatus _current;

        public StubDetector(Model_InforVisualReadStatus initial)
        {
            _current = initial;
        }

        public Model_InforVisualReadStatus Current => _current;

        public event EventHandler<Model_InforVisualReadStatus>? StateChanged;

        public Task ProbeAsync(CancellationToken cancellationToken = default) =>
            Task.CompletedTask;

        public void Set(Model_InforVisualReadStatus status)
        {
            if (_current == status)
            {
                return;
            }
            _current = status;
            StateChanged?.Invoke(this, status);
        }
    }

    private sealed class StubFreshnessReader : Interface_InforVisualMirrorFreshnessReader
    {
        public Model_InforVisualMirrorFreshness[] Rows { get; set; } = [];

        public Exception? ExceptionToThrow { get; set; }

        public string? LastShapeKey { get; private set; }

        public int CallCount { get; private set; }

        public Task<IReadOnlyList<Model_InforVisualMirrorFreshness>> GetFreshnessAsync(
            string? shapeKey = null,
            CancellationToken cancellationToken = default
        )
        {
            CallCount++;
            LastShapeKey = shapeKey;
            if (ExceptionToThrow is not null)
            {
                throw ExceptionToThrow;
            }
            return Task.FromResult<IReadOnlyList<Model_InforVisualMirrorFreshness>>(Rows);
        }
    }
}
