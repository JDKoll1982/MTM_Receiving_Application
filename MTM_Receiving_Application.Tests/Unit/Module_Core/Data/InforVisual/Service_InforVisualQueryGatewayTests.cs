using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualQueryGatewayTests
{
    private const string UnreachableConnectionString =
        "Server=127.0.0.1,1;Database=MTMFG;User Id=sa;Password=not-a-real-password;Encrypt=False;TrustServerCertificate=True;ApplicationIntent=ReadOnly;ConnectTimeout=1;ConnectRetryCount=0";

    [Fact]
    public async Task ReadAsync_ShouldReadMirror_WhenLiveConnectionIsUnreachable()
    {
        var mirror = new RecordingMirrorReader
        {
            RowsFactory = _ =>
                (IReadOnlyDictionary<string, object?>[])
                    [
                        new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["PoNumber"] = "068202",
                        },
                    ],
        };
        var gateway = new Service_InforVisualQueryGateway(
            UnreachableConnectionString,
            detector: null,
            mirrorReader: mirror
        );
        var stopwatch = Stopwatch.StartNew();

        var result = await gateway.ReadAsync(
            "receiving_po_with_parts",
            "01_GetPOWithParts.sql",
            new Dictionary<string, object?> { ["@PoNumber"] = "068202" },
            new Dictionary<string, object?> { ["p_po_number"] = "068202" }
        );

        result.Status.Should().Be(InforVisualQueryStatus.Ok);
        result.ServedFromCache.Should().BeTrue();
        result.Rows.Should().ContainSingle();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_po_with_parts",
            "p_po_number"
        );
        stopwatch
            .Elapsed.Should()
            .BeLessThan(TimeSpan.FromSeconds(5), "an unreachable server must fail fast");
    }

    [Fact]
    public async Task ReadAsync_ShouldSkipLiveConnection_WhenDetectorIsCached()
    {
        var mirror = new RecordingMirrorReader();
        var gateway = new Service_InforVisualQueryGateway(
            UnreachableConnectionString,
            detector: new CachedReachabilityDetector(),
            mirrorReader: mirror
        );

        var result = await gateway.ReadAsync(
            "receiving_recent_receivers",
            "does-not-exist.sql",
            new Dictionary<string, object?>(),
            new Dictionary<string, object?> { ["p_max_rows"] = 10 }
        );

        result.Status.Should().Be(InforVisualQueryStatus.Ok);
        result.ServedFromCache.Should().BeTrue();
        InforVisualFallbackTestSupport.ShouldHaveReadMirror(
            mirror,
            "receiving_recent_receivers",
            "p_max_rows"
        );
    }

    [Fact]
    public async Task ReadAsync_ShouldSurfaceFailureWithoutMirror_WhenLiveScriptCannotBeLoaded()
    {
        var mirror = new RecordingMirrorReader();
        var gateway = new Service_InforVisualQueryGateway(
            UnreachableConnectionString,
            detector: null,
            mirrorReader: mirror
        );

        var result = await gateway.ReadAsync(
            "receiving_po_with_parts",
            "does-not-exist.sql",
            new Dictionary<string, object?>(),
            new Dictionary<string, object?> { ["p_po_number"] = "068202" }
        );

        result.Status.Should().Be(InforVisualQueryStatus.Failed);
        result.ServedFromCache.Should().BeFalse();
        mirror.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task ReadAsync_ShouldSurfaceFailureWithoutMirror_WhenCallerCancels()
    {
        var mirror = new RecordingMirrorReader();
        var gateway = new Service_InforVisualQueryGateway(
            UnreachableConnectionString,
            detector: null,
            mirrorReader: mirror
        );
        using var cancellation = new CancellationTokenSource();
        cancellation.Cancel();

        var act = () =>
            gateway.ReadAsync(
                "receiving_po_with_parts",
                "01_GetPOWithParts.sql",
                new Dictionary<string, object?>(),
                new Dictionary<string, object?> { ["p_po_number"] = "068202" },
                cancellation.Token
            );

        await act.Should().ThrowAsync<OperationCanceledException>();
        mirror.Calls.Should().BeEmpty();
    }

    [Fact]
    public async Task ReadAsync_ShouldReturnFailure_WhenMirrorProcedureFails()
    {
        var mirror = new RecordingMirrorReader
        {
            RowsFactory = _ => throw new InvalidOperationException("mirror unavailable"),
        };
        var gateway = new Service_InforVisualQueryGateway(
            UnreachableConnectionString,
            detector: new CachedReachabilityDetector(),
            mirrorReader: mirror
        );

        var result = await gateway.ReadAsync(
            "receiving_po_with_parts",
            "01_GetPOWithParts.sql",
            new Dictionary<string, object?>(),
            new Dictionary<string, object?> { ["p_po_number"] = "068202" }
        );

        result.Status.Should().Be(InforVisualQueryStatus.Failed);
        result.Reason.Should().Contain("cached read failed");
    }
}
