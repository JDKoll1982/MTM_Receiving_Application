using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers.Master;

public sealed class Helper_MasterLabelPayloadTests
{
    [Fact]
    public void BuildLotNumbers_ShouldKeepOneEntryPerRow_WhenEveryRowHasALot()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("12", 48m, "HEAT-1", "A-01"),
            Row("13", 48m, "HEAT-2", "A-02"),
            Row("14", 48m, "HEAT-3", "A-02"),
        };

        Helper_MasterLabelPayload.BuildLotNumbers(rows).Should().Be("HEAT-1|HEAT-2|HEAT-3");
    }

    [Fact]
    public void BuildLotNumbers_ShouldLeaveAnEmptyEntry_WhenOneRowHasNoLot()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("12", 48m, "HEAT-1", "A-01"),
            Row("13", 48m, "", "A-02"),
            Row("14", 48m, "HEAT-4", "A-02"),
        };

        var result = Helper_MasterLabelPayload.BuildLotNumbers(rows);

        result.Should().Be("HEAT-1||HEAT-4", "an empty lot still occupies its own entry");
        result.Split('|').Should().HaveCount(3, "the entry count must equal the row count");
    }

    [Fact]
    public void BuildRowData_ShouldJoinRecordsWithANewline_WhenThereAreSeveralRows()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("12", 48m, "HEAT-1", "A-01"),
            Row("13", 48m, "HEAT-2", "A-02"),
        };

        var result = Helper_MasterLabelPayload.BuildRowData(rows);

        result.Should().Be("12|48|HEAT-1|A-01\n13|48|HEAT-2|A-02");
        result.Should().NotEndWith("\n", "a trailing newline would create an empty final record");
    }

    [Fact]
    public void BuildRowData_ShouldKeepThePinnedFieldOrder_WhenAValueWouldMove()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("LOAD-9", 12.5m, "LOT-9", "LOC-9"),
        };

        Helper_MasterLabelPayload
            .BuildRowData(rows)
            .Should()
            .Be("LOAD-9|12.5|LOT-9|LOC-9", "the order is LoadNumber|WeightQuantity|HeatLotNumber|InitialLocation");
    }

    [Fact]
    public void Clean_ShouldKeepAComma_WhenTheValueContainsOne()
    {
        Helper_MasterLabelPayload.Clean(" LOT, 1 ").Should().Be("LOT, 1");
    }

    [Fact]
    public void Clean_ShouldReplaceEachSeparatorCharacter_WhenTheValueContainsPipesOrBreaks()
    {
        Helper_MasterLabelPayload.Clean("A|B").Should().Be("A B");
        Helper_MasterLabelPayload.Clean("A\rB").Should().Be("A B");
        Helper_MasterLabelPayload.Clean("A\nB").Should().Be("A B");
    }

    [Fact]
    public void BuildRowData_ShouldNotSplitARecord_WhenAValueContainsAPipe()
    {
        var rows = new List<Model_MasterLabelSourceRow>
        {
            Row("12|13", 48m, "HEAT-1", "A-01"),
        };

        var result = Helper_MasterLabelPayload.BuildRowData(rows);

        result.Should().Be("12 13|48|HEAT-1|A-01");
        result.Split('|').Should().HaveCount(4, "a pipe inside a value must not add a field");
    }

    [Theory]
    [InlineData(48, "48")]
    [InlineData(48.5, "48.5")]
    [InlineData(0.25, "0.25")]
    public void FormatQuantity_ShouldTrimTrailingZeros_WhenTheQuantityIsInvariant(
        decimal quantity,
        string expected
    )
    {
        Helper_MasterLabelPayload.FormatQuantity(quantity).Should().Be(expected);
    }

    [Fact]
    public void BuildLotNumbers_ShouldReturnAnEmptyString_WhenThereAreNoRows()
    {
        Helper_MasterLabelPayload.BuildLotNumbers(Enumerable.Empty<Model_MasterLabelSourceRow>())
            .Should()
            .BeEmpty();
    }

    private static Model_MasterLabelSourceRow Row(
        string loadNumber,
        decimal weightQuantity,
        string heatLotNumber,
        string initialLocation
    ) =>
        new()
        {
            Module = "Receiving",
            SourceRowId = $"TEST-{loadNumber}",
            LoadNumber = loadNumber,
            WeightQuantity = weightQuantity,
            HeatLotNumber = heatLotNumber,
            InitialLocation = initialLocation,
            PoNumber = "TEST-PO",
            PartId = "TEST-PART",
            Location = initialLocation,
            OperatorEmployeeNumber = 6229,
        };
}
