using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_LabelPrinting.Services;

public sealed class Helper_DieLocationGroupingTests
{
    [Fact]
    public void BuildLabels_ShouldReturnNoLabels_WhenNoEntriesAreGiven()
    {
        var labels = Helper_DieLocationGrouping.BuildLabels(
            (Model_DieLocationPartEntry[])[]
        );

        labels.Should().BeEmpty();
    }

    [Fact]
    public void BuildLabels_ShouldKeepTwoDiesAtTheSameLocationOnOneLabel_WhenEntriesShareALocation()
    {
        var labels = Helper_DieLocationGrouping.BuildLabels(
            (Model_DieLocationPartEntry[])[
                new("777395", "FGT0085-01", "R-H0-00"),
                new("812404", "FGT0142-01", "R-H0-00"),
            ]
        );

        labels.Should().ContainSingle();
        labels[0].Location.Should().Be("R-H0-00");
        labels[0].DieCount.Should().Be(2);
        labels[0].Dies.Select(die => die.PartNumber).Should().Equal("777395", "812404");
    }

    [Fact]
    public void BuildLabels_ShouldSplitFiveDiesAtOneLocationIntoFourAndOne_WhenTheLocationExceedsFourDies()
    {
        var entries = Enumerable
            .Range(1, 5)
            .Select(number => new Model_DieLocationPartEntry(
                $"PART-{number}",
                $"FGT000{number}-01",
                "R-H0-00"
            ))
            .ToList();

        var labels = Helper_DieLocationGrouping.BuildLabels(entries);

        labels.Should().HaveCount(2);
        labels[0].DieCount.Should().Be(4);
        labels[1].DieCount.Should().Be(1);
        labels.Should().OnlyContain(label => label.Location == "R-H0-00");
        labels[1].Dies.Single().PartNumber.Should().Be("PART-5");
    }

    [Fact]
    public void BuildLabels_ShouldCreateFurtherLabelsForEveryFourDies_WhenALocationHoldsNineDies()
    {
        var entries = Enumerable
            .Range(1, 9)
            .Select(number => new Model_DieLocationPartEntry(
                $"PART-{number}",
                $"FGT000{number}-01",
                "W-C0-19"
            ))
            .ToList();

        var labels = Helper_DieLocationGrouping.BuildLabels(entries);

        labels.Select(label => label.DieCount).Should().Equal(4, 4, 1);
        labels.Select(label => label.Dies[0].PartNumber).Should().Equal("PART-1", "PART-5", "PART-9");
        labels.Should().OnlyContain(label => label.Location == "W-C0-19");
    }

    [Fact]
    public void BuildLabels_ShouldOrderLabelsByFirstLocationAppearance_WhenEntriesInterleaveLocations()
    {
        var labels = Helper_DieLocationGrouping.BuildLabels(
            (Model_DieLocationPartEntry[])[
                new("A-1", "FGT0002-01", "R-H0-00"),
                new("B-1", "FGT0003-01", "X-L2-06"),
                new("A-2", "FGT0004-01", "R-H0-00"),
            ]
        );

        labels.Should().HaveCount(2);
        labels[0].Location.Should().Be("R-H0-00");
        labels[0].Dies.Select(die => die.PartNumber).Should().Equal("A-1", "A-2");
        labels[1].Location.Should().Be("X-L2-06");
        labels[1].Dies.Select(die => die.PartNumber).Should().Equal("B-1");
    }

    [Fact]
    public void BuildLabels_ShouldIgnoreIncompleteEntries_WhenAnEntryHasAMissingValue()
    {
        var labels = Helper_DieLocationGrouping.BuildLabels(
            (Model_DieLocationPartEntry[])[
                new("A-1", "FGT0002-01", "R-H0-00"),
                new("", "FGT0003-01", "R-H0-00"),
                new("B-1", "", "R-H0-00"),
                new("C-1", "FGT0004-01", ""),
            ]
        );

        labels.Should().ContainSingle();
        labels[0].DieCount.Should().Be(1);
    }
}
