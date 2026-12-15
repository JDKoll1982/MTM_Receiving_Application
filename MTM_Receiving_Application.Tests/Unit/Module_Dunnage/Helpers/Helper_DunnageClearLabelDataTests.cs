using FluentAssertions;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;

namespace MTM_Receiving_Application.Tests.Unit.Module_Dunnage.Helpers;

public sealed class Helper_DunnageClearLabelDataTests
{
    [Fact]
    public void BuildItems_ShouldFilterOwnRows_WhenClearAllIsNotAllowed()
    {
        var rows = new[]
        {
            new Model_DunnageLoad
            {
                PartId = "DUN-100",
                Quantity = 6m,
                QuantityType = "Boxes",
                TypeName = "Box",
                PoNumber = "PO-1",
                Location = "DOCK",
                LabelNumber = "L-12",
                CreatedBy = "jdoe",
                EmployeeNumber = 42,
            },
            new Model_DunnageLoad
            {
                PartId = "DUN-200",
                Quantity = 4m,
                QuantityType = "Crates",
                TypeName = "Crate",
                EmployeeNumber = 99,
            },
        };

        var items = Helper_DunnageClearLabelData.BuildItems(rows, clearAllRows: false, 42);

        items.Should().ContainSingle();
        items[0].Title.Should().Be("DUN-100");
        items[0].Subtitle.Should().Contain("Box");
        items[0].Subtitle.Should().Contain("PO PO-000001");
        items[0].Subtitle.Should().Contain("Loc DOCK");
        items[0].Subtitle.Should().Contain("Label L-12");
        items[0].Detail.Should().Be("Qty 6 Boxes");
        items[0].Owner.Should().StartWith("jdoe");
    }

    [Fact]
    public void BuildItems_ShouldReturnEveryoneRows_WhenClearAllIsAllowed()
    {
        var rows = new[]
        {
            new Model_DunnageLoad
            {
                PartId = "DUN-100",
                Quantity = 6m,
                EmployeeNumber = 42,
            },
            new Model_DunnageLoad
            {
                PartId = "DUN-200",
                Quantity = 4m,
                EmployeeNumber = 99,
            },
        };

        var items = Helper_DunnageClearLabelData.BuildItems(rows, clearAllRows: true, 42);

        items.Should().HaveCount(2);
        items.Should().Contain(item => item.Owner.Contains("Emp 99"));
    }
}
