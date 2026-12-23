using System;
using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// The edit tracker keys every row on its persisted identity and builds the pending edit set from the
/// fields that differ, so an untouched row is never written (FR-004, FR-005).
/// </summary>
public sealed class Helper_Receiving_EditDiffTests
{
    [Fact]
    public void TryGetPersistedKey_ShouldKeepDistinctKeys_WhenTwoImportedHistoryRowsShareNoApplicationIdentifier()
    {
        var first = ImportedHistoryRow(4101);
        var second = ImportedHistoryRow(4102);

        var firstKey = Helper_Receiving_EditDiff.TryGetPersistedKey(first);
        var secondKey = Helper_Receiving_EditDiff.TryGetPersistedKey(second);

        first.LoadID.Should().Be(Guid.Empty, "an imported record carries no application identifier");
        firstKey.Should().Be("history:4101");
        secondKey.Should().Be("history:4102");
        firstKey.Should().NotBe(secondKey);
    }

    [Fact]
    public void BuildPendingEditSet_ShouldFail_WhenARowHasNoRecordNumberQueueNumberOrIdentifier()
    {
        var anonymous = new Model_ReceivingLoad
        {
            LoadNumber = 1,
            PartID = "TEST-PART-ANON",
            LoadID = Guid.Empty,
            WeightQuantity = 10m,
            InitialLocation = "V-F0-07",
        };
        var imported = ImportedHistoryRow(4101);

        var pending = Helper_Receiving_EditDiff.BuildPendingEditSet(
            new[] { anonymous, imported },
            new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal)
        );

        pending.HasFailure.Should()
            .BeTrue("a row with no identity must fail instead of sharing an empty key with another row");
        pending.ChangedRows.Should().BeEmpty("nothing may be written for a set that could not be keyed");
        pending.HasPendingWork.Should().BeFalse();

        var getKey = () => Helper_Receiving_EditDiff.GetPersistedKey(anonymous);
        getKey.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void BuildPendingEditSet_ShouldChangeOnlyTheEditedRows_WhenSomeLoadedRowsWereEdited()
    {
        var rows = new List<Model_ReceivingLoad>
        {
            ImportedHistoryRow(5001, "TEST-PART-A", heatLotNumber: "LOT-1"),
            ImportedHistoryRow(5002, "TEST-PART-B", heatLotNumber: string.Empty),
            ImportedHistoryRow(5003, "TEST-PART-C", heatLotNumber: "LOT-3"),
        };
        var snapshots = CaptureSnapshots(rows);

        rows[0].InitialLocation = "V-NEW-01";
        rows[2].HeatLotNumber = "LOT-9";

        var pending = Helper_Receiving_EditDiff.BuildPendingEditSet(rows, snapshots);

        pending.HasFailure.Should().BeFalse();
        pending.HasPendingWork.Should().BeTrue();
        pending.ChangedRows.Should().Equal(rows[0], rows[2]);
        pending
            .ChangedFieldsByKey["history:5001"]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.InitialLocation));
        pending
            .ChangedFieldsByKey["history:5003"]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.HeatLotNumber));
    }

    [Fact]
    public void BuildPendingEditSet_ShouldMarkOnlyTheEditedPartAndPoCells_WhenThoseCellsChanged()
    {
        var rows = new List<Model_ReceivingLoad>
        {
            ImportedHistoryRow(5101, "TEST-PART-A"),
            ImportedHistoryRow(5102, "TEST-PART-B"),
            ImportedHistoryRow(5103, "TEST-PART-C"),
        };
        rows[1].PoNumber = "PO-100001";
        var snapshots = CaptureSnapshots(rows);

        rows[0].PartID = "TEST-PART-EDITED";
        rows[1].PoNumber = "PO-100002";

        var pending = Helper_Receiving_EditDiff.BuildPendingEditSet(rows, snapshots);

        pending.HasFailure.Should().BeFalse();
        pending.ChangedRows.Should().Equal(rows[0], rows[1]);
        pending
            .ChangedFieldsByKey["history:5101"]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.PartID));
        pending
            .ChangedFieldsByKey["history:5102"]
            .Should()
            .Equal(nameof(Model_ReceivingLoad.PoNumber));
    }

    [Fact]
    public void BuildPendingEditSet_ShouldReturnZeroUpdates_WhenOnlyUntouchedRowsAreLoaded()
    {
        // Every loaded row is scanned, including the rows the grid's filter hides and the row whose
        // heat/lot is blank: none of them was edited, so none of them may be written (FR-005).
        var rows = new List<Model_ReceivingLoad>
        {
            ImportedHistoryRow(6001, "TEST-PART-A", heatLotNumber: "LOT-1"),
            ImportedHistoryRow(6002, "TEST-PART-B", heatLotNumber: string.Empty),
            ImportedHistoryRow(6003, "TEST-PART-C", heatLotNumber: "LOT-3"),
        };
        var snapshots = CaptureSnapshots(rows);

        var pending = Helper_Receiving_EditDiff.BuildPendingEditSet(rows, snapshots);

        pending.HasFailure.Should().BeFalse();
        pending.ChangedRows.Should().BeEmpty();
        pending.DeletedRows.Should().BeEmpty();
        pending.HasPendingWork.Should().BeFalse();
    }

    private static Model_ReceivingLoad ImportedHistoryRow(
        int historyRecordId,
        string partId = "TEST-PART-IMPORTED",
        string heatLotNumber = "LOT-1"
    ) =>
        new()
        {
            LoadNumber = 1,
            HistoryRecordID = historyRecordId,
            LoadID = Guid.Empty,
            PartID = partId,
            WeightQuantity = 1000m,
            HeatLotNumber = heatLotNumber,
            InitialLocation = "V-F0-07",
            PackagesPerLoad = 1,
        };

    private static Dictionary<string, Model_ReceivingEditSnapshot> CaptureSnapshots(
        IEnumerable<Model_ReceivingLoad> rows
    )
    {
        var snapshots = new Dictionary<string, Model_ReceivingEditSnapshot>(StringComparer.Ordinal);

        foreach (var row in rows)
        {
            var snapshot = Model_ReceivingEditSnapshot.Capture(row);
            snapshots[snapshot.Key] = snapshot;
        }

        return snapshots;
    }
}
