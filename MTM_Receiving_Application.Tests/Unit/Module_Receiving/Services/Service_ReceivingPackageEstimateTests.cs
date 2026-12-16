using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Services;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Receiving.Services;

public sealed class Service_ReceivingPackageEstimateTests
{
    [Fact]
    public async Task GetAveragesByPartAsync_ShouldIndexPartsCaseInsensitively_WhenLookupsLoad()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .Setup(service => service.GetPartPackageAveragesAsync())
            .ReturnsAsync(
                new Model_Dao_Result<List<Model_ReceivingPackageAverage>>
                {
                    Success = true,
                    Data =
                    [
                        new Model_ReceivingPackageAverage
                        {
                            PartID = "TEST-A",
                            LoadCount = 2,
                            TotalWeightQuantity = 200m,
                            PackageTypeName = "Coils",
                        },
                    ],
                }
            );
        var service = Create(mysql);

        var averages = await service.GetAveragesByPartAsync();

        averages.Should().ContainKey("test-a");
        averages["TEST-A"].AverageWeightQuantity.Should().Be(100m);
    }

    [Fact]
    public async Task GetAveragesByPartAsync_ShouldReturnEmptyMap_WhenLookupFails()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        mysql
            .Setup(service => service.GetPartPackageAveragesAsync())
            .ReturnsAsync(
                new Model_Dao_Result<List<Model_ReceivingPackageAverage>>
                {
                    Success = false,
                    ErrorMessage = "test failure",
                }
            );
        var service = Create(mysql);

        var averages = await service.GetAveragesByPartAsync();

        averages.Should().BeEmpty();
    }

    [Fact]
    public void BuildTransactionEstimates_ShouldIncludeAndSubtractTransactionLoads_WhenPartHasHistory()
    {
        var mysql = new Mock<IService_MySQL_Receiving>();
        var service = Create(mysql);
        var averages = new Dictionary<string, Model_ReceivingPackageAverage>(
            StringComparer.OrdinalIgnoreCase
        )
        {
            ["TEST-A"] = new()
            {
                PartID = "TEST-A",
                LoadCount = 4,
                TotalWeightQuantity = 400m,
                PackageTypeName = "Coils",
            },
        };
        var loads = new List<Model_ReceivingLoad>
        {
            new()
            {
                PartID = "TEST-A",
                RemainingQuantity = 500,
                WeightQuantity = 100m,
                PackageTypeName = "Coils",
                UnitOfMeasure = "LB",
            },
            new()
            {
                PartID = "test-a",
                RemainingQuantity = 500,
                WeightQuantity = 50m,
                PackageTypeName = "Coils",
                UnitOfMeasure = "LB",
            },
            new()
            {
                PartID = "TEST-A",
                RemainingQuantity = 500,
                WeightQuantity = 999m,
                IsNonPOItem = true,
            },
            new()
            {
                PartID = "TEST-B",
                RemainingQuantity = 100,
                WeightQuantity = 25m,
                IsNonPOItem = true,
            },
        };

        var estimates = service.BuildTransactionEstimates(loads, averages);

        estimates.Should().ContainSingle();
        var estimate = estimates.Single();
        estimate.PartID.Should().Be("TEST-A");
        estimate.HistoryLoadCount.Should().Be(4);
        estimate.TransactionLoadCount.Should().Be(2);
        estimate.TotalWeightQuantity.Should().Be(550m);
        estimate.RemainingQuantity.Should().Be(350m);
        estimate.EstimatedPackagesRemaining.Should().Be(4);
        estimate.PackageTypeName.Should().Be("Coils");
    }

    private static Service_ReceivingPackageEstimate Create(Mock<IService_MySQL_Receiving> mysql) =>
        new(mysql.Object, new Mock<IService_LoggingUtility>().Object);
}
