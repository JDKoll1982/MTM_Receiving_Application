using System.Collections.Generic;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public sealed class Helper_ReceivingAutoFillTests
{
    [Fact]
    public void AutoFillWeightQuantity_ShouldCopyPreviousValueIntoBlankRows_WhenPartiallyEntered()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { WeightQuantity = 100m },
            new Model_ReceivingLoad { WeightQuantity = 0m },
            new Model_ReceivingLoad { WeightQuantity = 0m },
        ];

        Helper_ReceivingAutoFill.HasPartialWeightQuantity((List<Model_ReceivingLoad>)loads).Should().BeTrue();
        Helper_ReceivingAutoFill.AutoFillWeightQuantity(loads);

        loads.Should().OnlyContain(load => load.WeightQuantity == 100m);
    }

    [Fact]
    public void AutoFillWeightQuantity_ShouldFillLeadingBlankRows_WhenOnlyALaterRowHasAValue()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { WeightQuantity = 0m },
            new Model_ReceivingLoad { WeightQuantity = 0m },
            new Model_ReceivingLoad { WeightQuantity = 125m },
        ];

        Helper_ReceivingAutoFill.AutoFillWeightQuantity(loads);

        loads.Should().OnlyContain(load => load.WeightQuantity == 125m);
    }

    [Fact]
    public void AutoFillHeatLot_ShouldFillLeadingBlankRows_WhenOnlyALaterRowHasAValue()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { HeatLotNumber = string.Empty },
            new Model_ReceivingLoad { HeatLotNumber = "TEST-LOT-9" },
            new Model_ReceivingLoad { HeatLotNumber = string.Empty },
        ];

        Helper_ReceivingAutoFill.AutoFillHeatLot(loads);

        loads.Select(load => load.HeatLotNumber)
            .Should()
            .Equal("TEST-LOT-9", "TEST-LOT-9", "TEST-LOT-9");
    }

    [Fact]
    public void AutoFillPackagesPerLoad_ShouldFillLeadingBlankRows_WhenOnlyALaterRowHasAValue()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { PackagesPerLoad = 0 },
            new Model_ReceivingLoad { PackagesPerLoad = 3 },
            new Model_ReceivingLoad { PackagesPerLoad = 0 },
        ];

        Helper_ReceivingAutoFill.AutoFillPackagesPerLoad(loads);

        loads.Should().OnlyContain(load => load.PackagesPerLoad == 3);
    }

    [Fact]
    public void HasPartialWeightQuantity_ShouldReturnFalse_WhenAllRowsAreBlankOrFilled()
    {
        var allBlank = new List<Model_ReceivingLoad>
        {
            new() { WeightQuantity = 0m },
            new() { WeightQuantity = 0m },
        };
        var allFilled = new List<Model_ReceivingLoad>
        {
            new() { WeightQuantity = 100m },
            new() { WeightQuantity = 95m },
        };

        Helper_ReceivingAutoFill.HasPartialWeightQuantity(allBlank).Should().BeFalse();
        Helper_ReceivingAutoFill.HasPartialWeightQuantity(allFilled).Should().BeFalse();
    }

    [Fact]
    public void AutoFillHeatLot_ShouldFillBlankRowsAndLeaveExistingValuesAlone_WhenPartiallyEntered()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { HeatLotNumber = "TEST-LOT-1" },
            new Model_ReceivingLoad { HeatLotNumber = "TEST-LOT-2" },
            new Model_ReceivingLoad { HeatLotNumber = string.Empty },
        ];

        Helper_ReceivingAutoFill.HasPartialHeatLot((List<Model_ReceivingLoad>)loads).Should().BeTrue();
        Helper_ReceivingAutoFill.AutoFillHeatLot(loads);

        loads.Select(load => load.HeatLotNumber)
            .Should()
            .Equal("TEST-LOT-1", "TEST-LOT-2", "TEST-LOT-2");
    }

    [Fact]
    public void AutoFillPackagesPerLoad_ShouldFillBlankRows_WhenPartiallyEntered()
    {
        IList<Model_ReceivingLoad> loads =
        [
            new Model_ReceivingLoad { PackagesPerLoad = 4 },
            new Model_ReceivingLoad { PackagesPerLoad = 0 },
            new Model_ReceivingLoad { PackagesPerLoad = 0 },
        ];

        Helper_ReceivingAutoFill.HasPartialPackagesPerLoad((List<Model_ReceivingLoad>)loads).Should().BeTrue();
        Helper_ReceivingAutoFill.AutoFillPackagesPerLoad(loads);

        loads.Should().OnlyContain(load => load.PackagesPerLoad == 4);
    }
}
