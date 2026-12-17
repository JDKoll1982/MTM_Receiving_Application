using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using FluentAssertions;
using Moq;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// The startup check the shell runs once: which print types still have no printer saved, so the operator is
/// taken to the Printing settings page instead of finding out at the first print (FR-006, FR-041).
/// </summary>
public sealed class Service_SharedPrintSetupReadinessTests
{
    [Fact]
    public async Task FindUnconfiguredPrintTypesAsync_ShouldNameEveryPrintType_WhenNoPrinterIsSaved()
    {
        var service = new Service_SharedPrintSetupReadiness(Store(new Model_PrintSetup()));

        var unconfigured = await service.FindUnconfiguredPrintTypesAsync();

        unconfigured.Select(printType => printType.Key)
            .Should()
            .Equal(PrintTypeCatalog.All.Select(printType => printType.Key));
    }

    [Fact]
    public async Task FindUnconfiguredPrintTypesAsync_ShouldReturnNoPrintType_WhenEveryOneHasAPrinter()
    {
        var service = new Service_SharedPrintSetupReadiness(
            Store(new Model_PrintSetup { PrinterName = "Receiving Printer" })
        );

        var unconfigured = await service.FindUnconfiguredPrintTypesAsync();

        unconfigured.Should().BeEmpty();
    }

    [Fact]
    public async Task FindUnconfiguredPrintTypesAsync_ShouldNameOnlyTheMissingOnes_WhenSomeAreConfigured()
    {
        var service = new Service_SharedPrintSetupReadiness(
            Store(
                new Model_PrintSetup { PrinterName = "Receiving Printer" },
                key => key == PrintTypeCatalog.NormalLabelsKey
            )
        );

        var unconfigured = await service.FindUnconfiguredPrintTypesAsync();

        unconfigured.Select(printType => printType.Key)
            .Should()
            .Equal(
                PrintTypeCatalog.MiniLabelsKey,
                PrintTypeCatalog.RackLabelsKey,
                PrintTypeCatalog.NormalPrintPaperKey
            );
    }

    [Fact]
    public async Task FindUnconfiguredPrintTypesAsync_ShouldTreatAnUnreadableStoreAsUnconfigured_WhenTheReadThrows()
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ThrowsAsync(new InvalidOperationException("The settings core is unreachable."));

        var service = new Service_SharedPrintSetupReadiness(settings.Object);

        var unconfigured = await service.FindUnconfiguredPrintTypesAsync();

        unconfigured.Should().HaveCount(PrintTypeCatalog.All.Count);
    }

    private static IService_SharedPrintSettings Store(
        Model_PrintSetup setup,
        Func<string, bool>? hasPrinter = null
    )
    {
        var settings = new Mock<IService_SharedPrintSettings>();
        settings
            .Setup(store => store.GetAsync(It.IsAny<string>()))
            .ReturnsAsync(
                (string key) =>
                    hasPrinter is null || hasPrinter(key)
                        ? setup
                        : new Model_PrintSetup()
            );

        return settings.Object;
    }
}
