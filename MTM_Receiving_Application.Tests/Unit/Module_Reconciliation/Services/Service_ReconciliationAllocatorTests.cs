using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Reconciliation.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.Services;

/// <summary>
/// Allocation is deterministic, exact and unit-blind (FR-018, FR-026, FR-028, FR-029).
/// </summary>
public sealed class Service_ReconciliationAllocatorTests
{
    private readonly Service_ReconciliationAllocator _allocator = new();

    [Fact]
    public void Allocate_ShouldBindSavedLocation_BeforeTheGeneralPass()
    {
        var savedBucket = Bucket("V-C0-01", 2_500m);
        var otherBucket = Bucket("SHIP", 2_500m);
        Model_ReconciliationRow row = Row(2_500, savedLocation: "V-C0-01");

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[row],
            (Model_ReconciliationDestinationBucket[])[otherBucket, savedBucket]
        );

        allocations.Should().ContainSingle();
        allocations[0].Bucket.Should().BeSameAs(savedBucket);
        allocations[0].BoundBySavedLocation.Should().BeTrue();
    }

    [Fact]
    public void Allocate_ShouldPreferAnExactFitOverASmallerConsumingBucket_WhenABucketMatchesExactly()
    {
        var largeBucket = Bucket("SHIP", 20m);
        var exactBucket = Bucket("V-C0-01", 5m);
        Model_ReconciliationRow row = Row(5, savedLocation: "RECV");

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[row],
            (Model_ReconciliationDestinationBucket[])[largeBucket, exactBucket]
        );

        allocations.Should().ContainSingle();
        allocations[0].Bucket.Should().BeSameAs(exactBucket);
        allocations[0].MatchedExactly.Should().BeTrue();
        largeBucket.RemainingQuantity.Should().Be(20m);
    }

    [Fact]
    public void Allocate_ShouldOtherwiseTakeTheSmallestSufficientBucket_WhenNoBucketFitsExactly()
    {
        var largerBucket = Bucket("SHIP", 20m);
        var smallerSufficient = Bucket("V-C0-01", 8m);
        Model_ReconciliationRow row = Row(5, savedLocation: "RECV");

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[row],
            (Model_ReconciliationDestinationBucket[])[largerBucket, smallerSufficient]
        );

        allocations.Should().ContainSingle();
        allocations[0].Bucket.Should().BeSameAs(smallerSufficient);
        allocations[0].MatchedExactly.Should().BeFalse();
    }

    [Fact]
    public void Allocate_ShouldOrderRows_ByQuantityThenLoadNumberThenLoadId()
    {
        var bucket = Bucket("SHIP", 50m);
        Model_ReconciliationRow higherLoadNumber = Row(50, loadNumber: 2, loadId: Guid.Parse("00000000-0000-0000-0000-000000000001"));
        Model_ReconciliationRow lowerLoadNumber = Row(50, loadNumber: 1, loadId: Guid.Parse("00000000-0000-0000-0000-000000000002"));

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[higherLoadNumber, lowerLoadNumber],
            (Model_ReconciliationDestinationBucket[])[bucket]
        );

        allocations.Should().ContainSingle();
        allocations[0].Row.Should().BeSameAs(lowerLoadNumber);
    }

    [Fact]
    public void Allocate_ShouldNeverGate_OnUnitOfMeasure()
    {
        var bucket = Bucket("SHIP", 40m);
        Model_ReconciliationRow pounds = Row(40, unitOfMeasure: "LB");
        Model_ReconciliationRow each = Row(0, unitOfMeasure: "EA");

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[pounds, each],
            (Model_ReconciliationDestinationBucket[])[bucket]
        );

        allocations.Should().ContainSingle();
        allocations[0].Row.Should().BeSameAs(pounds);
    }

    [Fact]
    public void Allocate_ShouldLeaveRowUnallocated_WhenNothingCoversIt()
    {
        var bucket = Bucket("SHIP", 10m);
        Model_ReconciliationRow tooLarge = Row(50);

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[tooLarge],
            (Model_ReconciliationDestinationBucket[])[bucket]
        );

        allocations.Should().BeEmpty();
        bucket.RemainingQuantity.Should().Be(10m);
    }

    [Fact]
    public void Allocate_ShouldNeverDriveABucketBelowZero_WhenRowsExceedSupply()
    {
        var bucket = Bucket("SHIP", 30m);

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            (Model_ReconciliationRow[])[Row(20), Row(20), Row(10)],
            (Model_ReconciliationDestinationBucket[])[bucket]
        );

        bucket.RemainingQuantity.Should().Be(0m);
        allocations.Sum(allocation => allocation.Quantity).Should().Be(30m);
    }

    [Fact]
    public void Allocate_ShouldFillEveryBucketExactly_WhenASubsetPartitionExists()
    {
        int[] quantities =
        [
            3718, 3766, 3954, 3742, 3894, 3812, 3916, 3704, 3772, 3516, 3480,
            3282, 3140, 3750, 3530, 3794, 3690, 3422, 3710, 3532, 3544,
        ];
        List<Model_ReconciliationRow> rows = quantities
            .Select((quantity, index) => Row(quantity, loadNumber: index + 1))
            .ToList();
        var mainBucket = Bucket("V-F0-07", 70_048m);
        var wcBucket = Bucket("WC", 6_620m);

        IReadOnlyList<Model_ReconciliationAllocation> allocations = Allocate(
            rows,
            (Model_ReconciliationDestinationBucket[])[mainBucket, wcBucket]
        );

        allocations.Should().HaveCount(rows.Count);
        mainBucket.RemainingQuantity.Should().Be(0m);
        mainBucket.AllocatedQuantity.Should().Be(70_048m);
        wcBucket.RemainingQuantity.Should().Be(0m);
        wcBucket.AllocatedQuantity.Should().Be(6_620m);
        allocations
            .Where(allocation => ReferenceEquals(allocation.Bucket, wcBucket))
            .Sum(allocation => allocation.Quantity)
            .Should()
            .Be(6_620m);
    }

    private IReadOnlyList<Model_ReconciliationAllocation> Allocate(
        IReadOnlyList<Model_ReconciliationRow> rows,
        IReadOnlyList<Model_ReconciliationDestinationBucket> buckets
    )
    {
        var result = _allocator.Allocate(rows, buckets);
        result.IsSuccess.Should().BeTrue();

        return result.Data ?? (Model_ReconciliationAllocation[])[];
    }

    private static Model_ReconciliationDestinationBucket Bucket(string location, decimal quantity) =>
        new()
        {
            WarehouseId = "W1",
            LocationId = location,
            NetQuantity = quantity,
            RemainingQuantity = quantity,
            LatestMovementAt = new DateTime(2026, 11, 12, 10, 0, 0, DateTimeKind.Unspecified),
        };

    private static Model_ReconciliationRow Row(
        int quantity,
        string savedLocation = "RECV",
        int? loadNumber = null,
        Guid? loadId = null,
        string unitOfMeasure = "EA"
    ) =>
        new()
        {
            PartId = "MMC0001000",
            PurchaseOrderNumber = "PO-066868",
            PurchaseOrderLineNumber = "1",
            TransactionDate = new DateOnly(2026, 11, 12),
            Quantity = quantity,
            SavedLocation = savedLocation,
            LoadNumber = loadNumber,
            LoadId = loadId,
            UnitOfMeasure = unitOfMeasure,
        };
}
