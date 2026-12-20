using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Data.InforVisual;

public sealed class Service_InforVisualMirrorFreshnessReaderTests
{
    [Fact]
    public async Task GetFreshnessAsync_ShouldCallFreshnessProcedureWithNullShapeKey_WhenNoShapeIsRequested()
    {
        var mirror = new RecordingMirrorReader();
        var reader = new Service_InforVisualMirrorFreshnessReader(mirror);

        await reader.GetFreshnessAsync();

        mirror.Calls.Should().ContainSingle();
        mirror.Calls[0].ProcedureName.Should().Be("sp_visual_read_shape_freshness_get");
        mirror.Calls[0].Parameters.Should().ContainKey("p_shape_key");
        mirror.Calls[0].Parameters["p_shape_key"].Should().BeNull();
    }

    [Fact]
    public async Task GetFreshnessAsync_ShouldPassShapeKeyToFreshnessProcedure_WhenAShapeIsRequested()
    {
        var mirror = new RecordingMirrorReader();
        var reader = new Service_InforVisualMirrorFreshnessReader(mirror);

        await reader.GetFreshnessAsync("receiving_po_with_parts");

        mirror.Calls.Should().ContainSingle();
        mirror.Calls[0].ProcedureName.Should().Be("sp_visual_read_shape_freshness_get");
        mirror.Calls[0].Parameters["p_shape_key"].Should().Be("receiving_po_with_parts");
    }

    [Fact]
    public async Task GetFreshnessAsync_ShouldMapFreshnessColumns_WhenTheProcedureReturnsARefreshedShape()
    {
        var refreshedUtc = new DateTime(2026, 12, 19, 18, 30, 0, DateTimeKind.Utc);
        var mirror = new RecordingMirrorReader
        {
            RowsFactory = _ =>
                (IReadOnlyDictionary<string, object?>[])
                    [
                        new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["shape_key"] = "receiving_po_with_parts",
                            ["refreshed_utc"] = refreshedUtc,
                            ["is_seed_content"] = 0,
                            ["row_count"] = 42,
                        },
                    ],
        };
        var reader = new Service_InforVisualMirrorFreshnessReader(mirror);

        var result = await reader.GetFreshnessAsync();

        result.Should().ContainSingle();
        result[0].ShapeKey.Should().Be("receiving_po_with_parts");
        result[0].RefreshedUtc.Should().Be(refreshedUtc);
        result[0].RefreshedUtc!.Value.Kind.Should().Be(DateTimeKind.Utc);
        result[0].IsSeedContentOnly.Should().BeFalse();
        result[0].RowCount.Should().Be(42);
    }

    [Fact]
    public async Task GetFreshnessAsync_ShouldMapSeedOnlyShape_WhenTheMirrorHasNoRefreshedRow()
    {
        var mirror = new RecordingMirrorReader
        {
            RowsFactory = _ =>
                (IReadOnlyDictionary<string, object?>[])
                    [
                        new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase)
                        {
                            ["shape_key"] = "receiving_recent_receivers",
                            ["refreshed_utc"] = DBNull.Value,
                            ["is_seed_content"] = 1,
                            ["row_count"] = 0,
                        },
                    ],
        };
        var reader = new Service_InforVisualMirrorFreshnessReader(mirror);

        var result = await reader.GetFreshnessAsync();

        result.Should().ContainSingle();
        result[0].ShapeKey.Should().Be("receiving_recent_receivers");
        result[0].RefreshedUtc.Should().BeNull();
        result[0].IsSeedContentOnly.Should().BeTrue();
        result[0].RowCount.Should().Be(0);
    }
}
