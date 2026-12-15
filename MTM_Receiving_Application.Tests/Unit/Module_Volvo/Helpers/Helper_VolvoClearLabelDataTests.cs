using FluentAssertions;
using MTM_Receiving_Application.Module_Volvo.Helpers;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_Volvo.Helpers;

public sealed class Helper_VolvoClearLabelDataTests
{
    [Fact]
    public void BuildItems_ShouldFilterOwnRows_WhenClearAllIsNotAllowed()
    {
        var rows = new[]
        {
            new Model_VolvoGeneratedLabelData
            {
                PartNumber = "VOL-100",
                PartDescription = "Bracket",
                Quantity = 8,
                ShipmentNumber = 12,
                ShipmentDate = new DateTime(2026, 12, 1),
                SkidNumber = 1,
                TotalSkids = 2,
                EmployeeNumber = 42,
            },
            new Model_VolvoGeneratedLabelData
            {
                PartNumber = "VOL-200",
                Quantity = 3,
                ShipmentNumber = 13,
                SkidNumber = 1,
                TotalSkids = 1,
                EmployeeNumber = 99,
            },
        };

        var items = Helper_VolvoClearLabelData.BuildItems(rows, clearAllRows: false, 42);

        items.Should().ContainSingle();
        items[0].Title.Should().Be("VOL-100");
        items[0].Subtitle.Should().Contain("Shipment #12");
        items[0].Subtitle.Should().Contain("12/01/2026");
        items[0].Subtitle.Should().Contain("Bracket");
        items[0].Detail.Should().Be("Qty 8 · Skid 1 of 2");
        items[0].Owner.Should().Be("Emp 42");
    }

    [Fact]
    public void BuildItems_ShouldReturnEveryoneRows_WhenClearAllIsAllowed()
    {
        var rows = new[]
        {
            new Model_VolvoGeneratedLabelData
            {
                PartNumber = "VOL-100",
                Quantity = 8,
                EmployeeNumber = 42,
            },
            new Model_VolvoGeneratedLabelData
            {
                PartNumber = "VOL-200",
                Quantity = 3,
                EmployeeNumber = 99,
            },
        };

        var items = Helper_VolvoClearLabelData.BuildItems(rows, clearAllRows: true, 42);

        items.Should().HaveCount(2);
        items.Should().Contain(item => item.Owner == "Emp 99");
    }
}
