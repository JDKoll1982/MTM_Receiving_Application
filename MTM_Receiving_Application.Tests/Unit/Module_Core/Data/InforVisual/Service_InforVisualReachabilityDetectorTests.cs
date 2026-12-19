using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualReachabilityDetectorTests
{
    [Fact]
    public async Task ProbeAsync_ShouldMoveToCached_WhenTwoConsecutiveProbesFail()
    {
        var probe = new SequenceProbe(false, false);
        var detector = new Service_InforVisualReachabilityDetector(probe);

        await detector.ProbeAsync();
        detector.Current.Should().Be(Model_InforVisualReadStatus.Unknown);

        await detector.ProbeAsync();
        detector.Current.Should().Be(Model_InforVisualReadStatus.Cached);
    }

    [Fact]
    public async Task ProbeAsync_ShouldReturnToLive_WhenASingleProbeSucceedsAfterCached()
    {
        var probe = new SequenceProbe(false, false, true);
        var detector = new Service_InforVisualReachabilityDetector(probe);

        await detector.ProbeAsync();
        await detector.ProbeAsync();
        detector.Current.Should().Be(Model_InforVisualReadStatus.Cached);

        await detector.ProbeAsync();
        detector.Current.Should().Be(Model_InforVisualReadStatus.Live);
    }

    [Fact]
    public async Task ProbeAsync_ShouldRaiseStateChanged_OnlyWhenTheStateChanges()
    {
        var probe = new SequenceProbe(true, true);
        var detector = new Service_InforVisualReachabilityDetector(probe);
        var changes = new List<Model_InforVisualReadStatus>();
        detector.StateChanged += (_, status) => changes.Add(status);

        await detector.ProbeAsync();
        await detector.ProbeAsync();

        changes.Should().Equal(Model_InforVisualReadStatus.Live);
    }

    [Fact]
    public void GetProcedureName_ShouldDeriveTheMirrorProcedure_ForEveryShippedShapeKey()
    {
        InforVisualCacheShapeCatalog.ShapeKeys.Should().HaveCount(32);
        InforVisualCacheShapeCatalog.ShapeKeys.Should().OnlyHaveUniqueItems();
        InforVisualCacheShapeCatalog.ShapeKeys.Should().OnlyContain(key =>
            InforVisualCacheShapeCatalog.GetProcedureName(key) == $"sp_visual_{key}_get");
    }

    private sealed class SequenceProbe : Interface_InforVisualConnectivityProbe
    {
        private readonly Queue<bool> _results;

        public SequenceProbe(params bool[] results)
        {
            _results = new Queue<bool>(results);
        }

        public Task<bool> ProbeAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult(_results.Dequeue());
    }
}
