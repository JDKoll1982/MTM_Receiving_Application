using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

/// <summary>
/// Covers the selection summary, which is the number the operator trusts to be the number of rows
/// they ticked.
/// </summary>
public sealed class Helper_ReceivingBatchSelectionTests
{
    [Fact]
    public void Build_ShouldBeEmpty_WhenNothingIsTicked()
    {
        var summary = Helper_ReceivingBatchSelection.Build(Page());

        summary.IsEmpty.Should().BeTrue();
        summary.Count.Should().Be(0);
        summary.CombinedTotal.Should().Be(0m);
    }

    [Fact]
    public void Build_ShouldCountEveryTickedRow_EvenBeyondTheVisiblePage()
    {
        // Three ticked rows in a forty-row collection stands in for ticks made before paging away.
        var summary = Helper_ReceivingBatchSelection.Build(
            Page(ticked: [0, 19, 39], perPart: _ => "MMC000659")
        );

        summary.Count.Should().Be(3);
    }

    [Fact]
    public void Build_ShouldSumTheWeight_AcrossTheSelection()
    {
        var summary = Helper_ReceivingBatchSelection.Build(
            Page(ticked: [0, 1, 2], weight: 45000m)
        );

        summary.CombinedTotal.Should().Be(135000m);
    }

    [Fact]
    public void Build_ShouldStillCountAZeroWeightSkid_WhenItIsTicked()
    {
        var loads = Page(ticked: [0, 1]);
        loads[1].WeightQuantity = 0m;

        var summary = Helper_ReceivingBatchSelection.Build(loads);

        summary.Count.Should().Be(2, "a zero-weight skid is still a skid in the batch");
        summary.CombinedTotal.Should().Be(loads[0].WeightQuantity);
    }

    [Fact]
    public void Build_ShouldListDistinctPartsAndLocations_WithoutDuplicates()
    {
        var loads = Page(ticked: [0, 1, 2]);
        loads[0].PartID = "MMC000659";
        loads[1].PartID = "MMC000659";
        loads[2].PartID = "MMC000767";
        loads[0].InitialLocation = "V-F0-07";
        loads[1].InitialLocation = "V-F0-07";
        loads[2].InitialLocation = "V-F0-09";

        var summary = Helper_ReceivingBatchSelection.Build(loads);

        summary.DistinctParts.Should().BeEquivalentTo(["MMC000659", "MMC000767"]);
        summary.DistinctLocations.Should().BeEquivalentTo(["V-F0-07", "V-F0-09"]);
    }

    [Fact]
    public void Build_ShouldCountBlankAsItsOwnDistinctValue_WhenSomeRowsHaveNoHeatLot()
    {
        var loads = Page(ticked: [0, 1, 2]);
        loads[0].HeatLotNumber = "25-1043";
        loads[1].HeatLotNumber = "25-1043";
        loads[2].HeatLotNumber = string.Empty;

        var summary = Helper_ReceivingBatchSelection.Build(loads);

        summary
            .DistinctValueCounts[Enum_ReceivingBatchFieldKey.HeatLot]
            .Should()
            .Be(2, "blank is a value the operator has to see, not an absence to ignore");
    }

    /// <summary>
    /// Forty rows stand in for a filtered list spread over several pages.
    /// </summary>
    private static List<Model_ReceivingLoad> Page(
        int[]? ticked = null,
        decimal weight = 1000m,
        System.Func<int, string>? perPart = null)
    {
        var tickedSet = (ticked ?? []).ToHashSet();

        return Enumerable
            .Range(0, 40)
            .Select(index => new Model_ReceivingLoad
            {
                LoadNumber = index + 1,
                PartID = perPart?.Invoke(index) ?? "MMC000659",
                WeightQuantity = weight,
                InitialLocation = "V-F0-07",
                IsSelected = tickedSet.Contains(index),
            })
            .ToList();
    }
}
