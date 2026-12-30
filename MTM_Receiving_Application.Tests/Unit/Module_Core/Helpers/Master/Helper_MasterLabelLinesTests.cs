using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Core.Helpers.Master;
using MTM_Receiving_Application.Module_Core.Models.Master;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Core.Helpers.Master;

public sealed class Helper_MasterLabelLinesTests
{
    [Fact]
    public void Group_ShouldSumRowsIntoOneLine_WhenTheRowsSharePartAndPoIgnoringCase()
    {
        var rows = new[]
        {
            Row(partId: "TEST-PART-A", poNumber: "TEST-PO-A", quantity: 48m),
            Row(partId: "test-part-a", poNumber: "test-po-a", quantity: 96m),
            Row(partId: "TEST-PART-A", poNumber: "TEST-PO-B", quantity: 12m),
        };

        var lines = Helper_MasterLabelLines.Group(rows);

        lines.Should().HaveCount(2);
        lines[0].PartId.Should().Be("TEST-PART-A");
        lines[0].PoNumber.Should().Be("TEST-PO-A");
        lines[0].PieceQuantity.Should().Be(144m);
        lines[1].PoNumber.Should().Be("TEST-PO-B");
        lines[1].PieceQuantity.Should().Be(12m);
    }

    [Fact]
    public void Group_ShouldReturnNoLines_WhenThereAreNoRows()
    {
        Helper_MasterLabelLines.Group(rows: null).Should().BeEmpty();
        Helper_MasterLabelLines.Group(new List<Model_MasterLabelSourceRow>()).Should().BeEmpty();
    }

    [Fact]
    public void BuildLineData_ShouldWriteOneRecordPerLineInOrder_WhenTheLinesAreGiven()
    {
        var lines = new[]
        {
            new Model_MasterLabelLine { PartId = "TEST-PART-A", PoNumber = "TEST-PO-A", PieceQuantity = 48m },
            new Model_MasterLabelLine { PartId = "TEST-PART-B", PoNumber = "TEST-PO-B", PieceQuantity = 48.5m },
        };

        var text = Helper_MasterLabelLines.BuildLineData(lines);

        text.Should().Be("TEST-PART-A|48|TEST-PO-A\nTEST-PART-B|48.5|TEST-PO-B");
    }

    [Fact]
    public void Parse_ShouldRoundTripTheBuiltLines_WhenTheLineDataIsReadBack()
    {
        var lines = new[]
        {
            new Model_MasterLabelLine { PartId = "TEST-PART-A", PoNumber = "TEST-PO-A", PieceQuantity = 48m },
            new Model_MasterLabelLine { PartId = "TEST-PART-B", PoNumber = "TEST-PO-B", PieceQuantity = 48.5m },
        };

        var parsed = Helper_MasterLabelLines.Parse(Helper_MasterLabelLines.BuildLineData(lines));

        parsed.Should().HaveCount(2);
        parsed[0].PartId.Should().Be("TEST-PART-A");
        parsed[0].PoNumber.Should().Be("TEST-PO-A");
        parsed[0].PieceQuantity.Should().Be(48m);
        parsed[1].PieceQuantity.Should().Be(48.5m);
    }

    [Fact]
    public void Parse_ShouldFallBackToTheRowValues_WhenTheStoredLineDataIsEmpty()
    {
        var parsed = Helper_MasterLabelLines.Parse(string.Empty, "TEST-PART", "TEST-PO", 192m);

        var line = parsed.Should().ContainSingle().Subject;
        line.PartId.Should().Be("TEST-PART");
        line.PoNumber.Should().Be("TEST-PO");
        line.PieceQuantity.Should().Be(192m);
    }

    [Fact]
    public void JoinDistinct_ShouldKeepFirstSeenOrderAndSkipBlanks_WhenValuesRepeat()
    {
        var joined = Helper_MasterLabelLines.JoinDistinct(
            (string?[])[" TEST-PO-A ", "test-po-a", "", null, "TEST-PO-B", "TEST-PO-A"]
        );

        joined.Should().Be("TEST-PO-A, TEST-PO-B");
    }

    private static Model_MasterLabelSourceRow Row(string partId, string poNumber, decimal quantity) =>
        new()
        {
            SourceRowId = partId + poNumber + quantity,
            PartId = partId,
            PoNumber = poNumber,
            WeightQuantity = quantity,
        };
}
