using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

internal sealed class RecordingMirrorReader : Interface_InforVisualMirrorReader
{
    private readonly List<(string ProcedureName, IReadOnlyDictionary<string, object?> Parameters)> _calls = [];

    public IReadOnlyList<(string ProcedureName, IReadOnlyDictionary<string, object?> Parameters)> Calls =>
        _calls;

    public Func<string, IReadOnlyList<IReadOnlyDictionary<string, object?>>> RowsFactory { get; set; } =
        _ => (IReadOnlyDictionary<string, object?>[])[];

    public Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteQueryAsync(
        string procedureName,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default
    )
    {
        _calls.Add((procedureName, new Dictionary<string, object?>(parameters)));
        return Task.FromResult(RowsFactory(procedureName));
    }
}

internal sealed class CachedReachabilityDetector : Interface_InforVisualReachabilityDetector
{
    public Model_InforVisualReadStatus Current => Model_InforVisualReadStatus.Cached;

    public event EventHandler<Model_InforVisualReadStatus>? StateChanged
    {
        add { }
        remove { }
    }

    public Task ProbeAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
}

internal static class InforVisualFallbackTestSupport
{
    public const string ReadOnlyConnectionString =
        "Server=VISUAL;Database=MTMFG;ApplicationIntent=ReadOnly";

    public static Service_InforVisualQueryGateway CreateCachedGateway(
        RecordingMirrorReader mirror
    ) =>
        new(
            ReadOnlyConnectionString,
            detector: new CachedReachabilityDetector(),
            mirrorReader: mirror
        );

    public static void ShouldHaveReadMirror(
        RecordingMirrorReader mirror,
        string expectedShapeKey,
        params string[] expectedParameterNames
    )
    {
        mirror
            .Calls.Should()
            .ContainSingle("the call must resolve to exactly one mock database read");
        var call = mirror.Calls[0];
        call.ProcedureName.Should()
            .Be(InforVisualCacheShapeCatalog.GetProcedureName(expectedShapeKey));
        foreach (var parameterName in expectedParameterNames)
        {
            call.Parameters.Keys.Should().Contain(parameterName);
        }
    }
}
