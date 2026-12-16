using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Reconciliation.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Reconciliation.Services;

/// <summary>
/// The movement selector admits only the evidence reachable from one group's own
/// seeds, and follows a chain to its end (FR-017, FR-030).
/// </summary>
public sealed class Service_ReconciliationMovementSelectorTests
{
    private static readonly DateOnly s_workingDay = new(2026, 11, 12);

    private readonly Service_ReconciliationMovementSelector _selector = new();

    [Fact]
    public void Select_ShouldAdmitMovementReachable_BySourceLocation()
    {
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 100));
        Model_ReconciliationMovement reachable = Movement("RECV", "SHIP", 40m, 1, 2);
        Model_ReconciliationMovement unrelated = Movement(
            "OTHER",
            "SOMEWHERE",
            60m,
            3,
            4,
            purchaseOrderNumber: "PO-099999"
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[reachable, unrelated]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(reachable);
    }

    [Fact]
    public void Select_ShouldAdmitMovementReachable_ByPurchaseOrderKey()
    {
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 100));
        Model_ReconciliationMovement byPurchaseOrder = Movement(
            "REMOTE",
            "SHIP",
            40m,
            1,
            2,
            purchaseOrderNumber: "066868",
            purchaseOrderLineNumber: "1"
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[byPurchaseOrder]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(byPurchaseOrder);
    }

    [Fact]
    public void Select_ShouldRepeatUntil_NothingMoreIsAdmitted()
    {
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 100));
        Model_ReconciliationMovement firstLeg = Movement("RECV", "SHIP", 40m, 1, 2);
        Model_ReconciliationMovement secondLeg = Movement("SHIP", "V-C0-01", 40m, 3, 4);
        Model_ReconciliationMovement thirdLeg = Movement("V-C0-01", "R-04", 40m, 5, 6);

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[thirdLeg, secondLeg, firstLeg]
        );

        selected.Should().HaveCount(3);
        selected.Should().ContainInOrder(firstLeg, secondLeg, thirdLeg);
    }

    [Fact]
    public void Select_ShouldDiscardMovementWhoseLegsAreTheSameLocation_WhenTheLocationsDifferOnlyByCase()
    {
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 100));
        Model_ReconciliationMovement sameLocation = Movement("RECV", "recv", 40m, 1, 2);

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[sameLocation]
        );

        selected.Should().BeEmpty();
    }

    [Fact]
    public void Select_ShouldReturnAStableOrder_ForTheSameMovementSet()
    {
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 100));
        Model_ReconciliationMovement later = Movement(
            "SHIP",
            "V-C0-01",
            10m,
            3,
            9,
            when: new DateTime(2026, 11, 13, 8, 0, 0, DateTimeKind.Unspecified)
        );
        Model_ReconciliationMovement earlier = Movement(
            "RECV",
            "SHIP",
            10m,
            1,
            2,
            when: new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Unspecified)
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[later, earlier]
        );

        selected.Should().ContainInOrder(earlier, later);
    }

    [Fact]
    public void Select_ShouldAdmitMovementWhoseDestinationIsTheSavedLocation_WhenTheMovementArrivesThere()
    {
        Model_ReconciliationGroup group = Group(["V-B3-22"], Row("V-B3-22", 24000));
        Model_ReconciliationMovement arrived = Movement(
            "RECV",
            "V-B3-22",
            24000m,
            3871709,
            3871710,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[arrived]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(arrived);
    }

    [Fact]
    public void Select_ShouldTraceBackwards_FromASavedDestinationToTheOrigin()
    {
        Model_ReconciliationGroup group = Group(["V-B3-22"], Row("V-B3-22", 24000));
        Model_ReconciliationMovement firstLeg = Movement(
            "RECV",
            "V-B1-14",
            12000m,
            3871707,
            3871708,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );
        Model_ReconciliationMovement secondLeg = Movement(
            "V-B1-14",
            "V-B3-22",
            12000m,
            3871709,
            3871710,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[secondLeg, firstLeg]
        );

        selected.Should().HaveCount(2);
        selected.Should().ContainInOrder(firstLeg, secondLeg);
    }

    [Fact]
    public void Select_ShouldRejectAnUnrelatedInboundTransfer_WhenTheDestinationAlsoReceivedTheGroupsOwnDelivery()
    {
        // MMC0000416 on 2026-12-04: 8,780 went RECV -> V-D0-09, and another
        // operator moved 4,660 from V-D0-06 into the same lane. The second move is
        // different material and must not be credited to this receipt.
        Model_ReconciliationGroup group = Group(["RECV"], Row("RECV", 8780));
        Model_ReconciliationMovement delivery = Movement(
            "RECV",
            "V-D0-09",
            8780m,
            3895569,
            3895570,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );
        Model_ReconciliationMovement unrelatedInflow = Movement(
            "V-D0-06",
            "V-D0-09",
            4660m,
            3895602,
            3895603,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[delivery, unrelatedInflow]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(delivery);
    }

    [Fact]
    public void Select_ShouldRejectMovement_TouchingNoKnownLocation()
    {
        Model_ReconciliationGroup group = Group(["V-B3-22"], Row("V-B3-22", 24000));
        Model_ReconciliationMovement unrelated = Movement(
            "OTHER",
            "SOMEWHERE",
            60m,
            1,
            2,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[unrelated]
        );

        selected.Should().BeEmpty();
    }

    [Fact]
    public void Select_ShouldNotAdmitEarlierOutbound_WhenTheSavedLocationWasReachedLaterByTheGroupsReceipt()
    {
        var receivedAt = new DateTime(
            2026,
            11,
            12,
            12,
            36,
            41,
            DateTimeKind.Unspecified
        );
        Model_ReconciliationGroup group = Group(
            ["V-F0-03"],
            Row("V-F0-03", 18_000, receivedAt: receivedAt)
        );
        var receipts = new List<Model_ReconciliationReceipt>
        {
            new()
            {
                PartId = "MMC0001000",
                WarehouseId = "W1",
                LocationId = "RECV",
                Quantity = 18_000m,
                PurchaseOrderNumber = "PO-066868",
                PurchaseOrderLineNumber = "1",
                ReceiptDateTime = new DateTime(
                    2026,
                    11,
                    12,
                    12,
                    35,
                    32,
                    DateTimeKind.Unspecified
                ),
                TransactionId = 1,
            },
        };
        Model_ReconciliationMovement earlierOutbound = Movement(
            "V-F0-03",
            "WC",
            1_799m,
            1,
            2,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty,
            bookedAt: new DateTime(2026, 11, 12, 14, 9, 15, DateTimeKind.Unspecified)
        );
        Model_ReconciliationMovement laterInbound = Movement(
            "RECV",
            "V-F0-03",
            18_000m,
            3,
            4,
            purchaseOrderNumber: string.Empty,
            purchaseOrderLineNumber: string.Empty,
            bookedAt: new DateTime(2026, 11, 12, 15, 21, 13, DateTimeKind.Unspecified)
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[earlierOutbound, laterInbound],
            receipts
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(laterInbound);
    }

    [Fact]
    public void Select_ShouldIgnoreMovementBooked_BeforeTheRowsWereReceived()
    {
        Model_ReconciliationGroup group = Group(
            ["RECV"],
            Row("RECV", 5970, receivedAt: new DateTime(2026, 11, 13, 13, 20, 0, DateTimeKind.Unspecified))
        );
        Model_ReconciliationMovement earlierByAnotherUser = Movement(
            "RECV",
            "WC",
            2200m,
            1,
            2,
            bookedAt: new DateTime(2026, 11, 13, 9, 5, 0, DateTimeKind.Unspecified)
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[earlierByAnotherUser]
        );

        selected.Should().BeEmpty();
    }

    [Fact]
    public void Select_ShouldAdmitMovementBooked_AfterTheRowsWereReceived()
    {
        Model_ReconciliationGroup group = Group(
            ["RECV"],
            Row("RECV", 5970, receivedAt: new DateTime(2026, 11, 13, 13, 20, 0, DateTimeKind.Unspecified))
        );
        Model_ReconciliationMovement afterReceipt = Movement(
            "RECV",
            "WC",
            5970m,
            3,
            4,
            bookedAt: new DateTime(2026, 11, 13, 13, 41, 0, DateTimeKind.Unspecified)
        );

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[afterReceipt]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(afterReceipt);
    }

    [Fact]
    public void Select_ShouldKeepDateOnlyMovement_WhenTheReceiptTimeIsKnown()
    {
        Model_ReconciliationGroup group = Group(
            ["RECV"],
            Row("RECV", 5970, receivedAt: new DateTime(2026, 11, 13, 13, 20, 0, DateTimeKind.Unspecified))
        );
        Model_ReconciliationMovement dateOnly = Movement("RECV", "WC", 5970m, 1, 2);

        IReadOnlyList<Model_ReconciliationMovement> selected = _selector.Select(
            group,
            (Model_ReconciliationMovement[])[dateOnly]
        );

        selected.Should().ContainSingle().Which.Should().BeSameAs(dateOnly);
    }

    private static Model_ReconciliationGroup Group(string[] locations, params Model_ReconciliationRow[] rows) =>
        new()
        {
            Key = new Model_ReconciliationGroupKey("PO-066868", "MMC0001000", s_workingDay, string.Empty),
            Rows = rows,
            SourceLocations = locations.ToHashSet(StringComparer.OrdinalIgnoreCase),
            ReceivingLocation = locations[0],
        };

    private static Model_ReconciliationRow Row(
        string savedLocation,
        int quantity,
        DateTime? receivedAt = null
    ) =>
        new()
        {
            PartId = "MMC0001000",
            PurchaseOrderNumber = "PO-066868",
            PurchaseOrderLineNumber = "1",
            TransactionDate = s_workingDay,
            ReceivedAt = receivedAt,
            Quantity = quantity,
            SavedLocation = savedLocation,
        };

    private static Model_ReconciliationMovement Movement(
        string source,
        string destination,
        decimal quantity,
        int sourceTransactionId,
        int destinationTransactionId,
        string purchaseOrderNumber = "PO-066868",
        string purchaseOrderLineNumber = "1",
        DateTime? when = null,
        DateTime? bookedAt = null
    ) =>
        new()
        {
            PartId = "MMC0001000",
            PurchaseOrderNumber = purchaseOrderNumber,
            PurchaseOrderLineNumber = purchaseOrderLineNumber,
            SourceWarehouseId = "W1",
            SourceLocationId = source,
            DestinationWarehouseId = "W1",
            DestinationLocationId = destination,
            Quantity = quantity,
            TransactionDate =
                when ?? new DateTime(2026, 11, 12, 8, 0, 0, DateTimeKind.Unspecified),
            MovementDateTime = bookedAt ?? default,
            TransactionUserId = "vuser",
            SourceTransactionId = sourceTransactionId,
            DestinationTransactionId = destinationTransactionId,
        };
}
