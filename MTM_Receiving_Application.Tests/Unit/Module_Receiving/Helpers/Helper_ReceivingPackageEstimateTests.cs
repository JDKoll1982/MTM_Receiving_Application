using System.Collections.Generic;
using FluentAssertions;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Helpers;

public sealed class Helper_ReceivingPackageEstimateTests
{
    [Fact]
    public void Compute_ShouldRoundUpExpectedPackages_WhenHistoryAverageExists()
    {
        var history = new Model_ReceivingPackageAverage
        {
            PartID = "TEST-A",
            LoadCount = 4,
            TotalWeightQuantity = 400m,
            PackageTypeName = "Coils",
        };

        var estimate = Helper_ReceivingPackageEstimate.Compute(
            "TEST-A",
            250m,
            "LB",
            history
        );

        estimate.HistoryLoadCount.Should().Be(4);
        estimate.AverageQuantityPerPackage.Should().Be(100m);
        estimate.RemainingQuantity.Should().Be(250m);
        estimate.EstimatedPackagesRemaining.Should().Be(3);
        estimate.HasAverage.Should().BeTrue();
    }

    [Fact]
    public void Compute_ShouldIncludeTransactionLoadsAndSubtractThem_WhenSupplied()
    {
        var history = new Model_ReceivingPackageAverage
        {
            PartID = "TEST-A",
            LoadCount = 4,
            TotalWeightQuantity = 400m,
            PackageTypeName = "Coils",
        };

        var estimate = Helper_ReceivingPackageEstimate.Compute(
            "TEST-A",
            500m,
            "LB",
            history,
            (decimal[])[100m, 50m],
            subtractTransactionFromRemaining: true,
            transactionPackageTypeName: "Coils"
        );

        estimate.SampleCount.Should().Be(6);
        estimate.TotalWeightQuantity.Should().Be(550m);
        estimate.AverageQuantityPerPackage.Should().BeApproximately(91.6667m, 0.0001m);
        estimate.RemainingQuantity.Should().Be(350m);
        estimate.EstimatedPackagesRemaining.Should().Be(4);
    }

    [Fact]
    public void Compute_ShouldFallBackToPartPrefixPackageType_WhenNoPackageTypeIsKnown()
    {
        var coil = Helper_ReceivingPackageEstimate.Compute(
            "MMCTEST1",
            100m,
            "LB",
            history: null,
            transactionQuantities: (decimal[])[50m]
        );
        var sheet = Helper_ReceivingPackageEstimate.Compute(
            "MMFTEST1",
            100m,
            "LB",
            history: null,
            transactionQuantities: (decimal[])[50m]
        );
        var other = Helper_ReceivingPackageEstimate.Compute(
            "TEST-OTHER",
            100m,
            "LB",
            history: null,
            transactionQuantities: (decimal[])[50m]
        );

        coil.PackageTypeName.Should().Be("Coils");
        sheet.PackageTypeName.Should().Be("Sheets");
        other.PackageTypeName.Should().Be("Skids");
    }

    [Fact]
    public void Compute_ShouldReportNoAverage_WhenThereIsNoHistoryOrTransactionLoad()
    {
        var estimate = Helper_ReceivingPackageEstimate.Compute(
            "TEST-A",
            100m,
            "LB",
            history: null
        );

        estimate.HasAverage.Should().BeFalse();
        Helper_ReceivingPackageEstimate.FormatAverage(estimate).Should().BeEmpty();
        Helper_ReceivingPackageEstimate.FormatExpectedCount(estimate).Should().BeEmpty();
    }

    [Fact]
    public void FormatAverage_ShouldRoundToWholeNumber_WhenAverageHasDecimals()
    {
        var estimate = Helper_ReceivingPackageEstimate.Compute(
            "TEST-A",
            250m,
            "LB",
            history: null,
            transactionQuantities: (decimal[])[100.4m, 100.4m, 100.6m]
        );

        Helper_ReceivingPackageEstimate.FormatAverage(estimate).Should().Be("100 LB");
    }

    [Fact]
    public void FormatExpectedCount_ShouldUseSingularPackageUnit_WhenOnePackageIsExpected()
    {
        var estimate = Helper_ReceivingPackageEstimate.Compute(
            "MMCTEST1",
            50m,
            "LB",
            history: null,
            transactionQuantities: (decimal[])[50m]
        );

        Helper_ReceivingPackageEstimate.FormatAverage(estimate).Should().Be("50 LB");
        Helper_ReceivingPackageEstimate.FormatExpectedCount(estimate).Should().Be("~1 Coil");
    }
}
