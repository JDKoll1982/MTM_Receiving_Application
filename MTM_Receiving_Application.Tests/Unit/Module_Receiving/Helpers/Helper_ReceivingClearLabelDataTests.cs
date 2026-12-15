using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public sealed class Helper_ReceivingClearLabelDataTests
{
    [Fact]
    public void BuildItems_ShouldReturnOnlyOwnRows_WhenClearAllIsNotAllowed()
    {
        var rows = new[]
        {
            new Model_ReceivingLoad
            {
                PartID = "MMC0001",
                PoNumber = "PO-100",
                WeightQuantity = 12m,
                UnitOfMeasure = "EA",
                EmployeeNumber = 42,
                LoadNumber = 1,
            },
            new Model_ReceivingLoad
            {
                PartID = "MMC0002",
                PoNumber = "PO-200",
                WeightQuantity = 5m,
                UnitOfMeasure = "EA",
                EmployeeNumber = 99,
                LoadNumber = 2,
            },
        };

        var items = Helper_ReceivingClearLabelData.BuildItems(rows, clearAllRows: false, 42);

        items.Should().ContainSingle();
        items[0].Title.Should().Be("MMC0001");
        items[0].Detail.Should().Be("Qty 12 EA");
        items[0].Owner.Should().Contain("Emp 42");
    }

    [Fact]
    public void BuildItems_ShouldReturnEveryoneRows_WhenClearAllIsAllowed()
    {
        var rows = new[]
        {
            new Model_ReceivingLoad
            {
                PartID = "MMC0001",
                PoNumber = "PO-100",
                WeightQuantity = 12m,
                UnitOfMeasure = "EA",
                EmployeeNumber = 42,
            },
            new Model_ReceivingLoad
            {
                PartID = "MMC0002",
                PoNumber = "PO-200",
                WeightQuantity = 5m,
                UnitOfMeasure = "EA",
                EmployeeNumber = 99,
            },
        };

        var items = Helper_ReceivingClearLabelData.BuildItems(rows, clearAllRows: true, 42);

        items.Should().HaveCount(2);
        items.Should().Contain(item => item.Owner.Contains("Emp 99"));
    }

    [Fact]
    public void BuildItems_ShouldDescribeNonPoRow_WhenPoNumberIsBlank()
    {
        var rows = new[]
        {
            new Model_ReceivingLoad
            {
                PartID = "MMC0003",
                PoNumber = null,
                InitialLocation = "RECV",
                LoadNumber = 3,
                WeightQuantity = 7.5m,
                UnitOfMeasure = "EA",
                EmployeeNumber = 42,
            },
        };

        var items = Helper_ReceivingClearLabelData.BuildItems(rows, clearAllRows: false, 42);

        items.Should().ContainSingle();
        items[0].Subtitle.Should().Contain("Non-PO");
        items[0].Subtitle.Should().Contain("Loc RECV");
        items[0].Subtitle.Should().Contain("Load 3");
        items[0].Detail.Should().Be("Qty 7.5 EA");
    }
}
