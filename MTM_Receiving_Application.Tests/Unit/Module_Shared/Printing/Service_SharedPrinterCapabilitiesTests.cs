using System;
using System.Drawing.Printing;
using System.Linq;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

public sealed class Service_SharedPrinterCapabilitiesTests
{
    [Fact]
    public void GetCapabilities_ShouldReportInvalid_WhenThePrinterDoesNotExist()
    {
        var service = new Service_SharedPrinterCapabilities();

        var capabilities = service.GetCapabilities("MTM No Such Printer 0001");

        capabilities.IsValid.Should().BeFalse();
        capabilities.PrinterName.Should().Be("MTM No Such Printer 0001");
    }

    [Fact]
    public void GetCapabilities_ShouldReportInvalid_WhenTheNameIsBlank()
    {
        var service = new Service_SharedPrinterCapabilities();

        service.GetCapabilities("   ").IsValid.Should().BeFalse();
    }

    [Fact]
    public void GetCapabilities_ShouldReadThePrinterOnce_WhenItIsAskedTwiceInARow()
    {
        var service = new Service_SharedPrinterCapabilities();

        var first = service.GetCapabilities("MTM No Such Printer 0002");
        var second = service.GetCapabilities("MTM No Such Printer 0002");

        second.Should().BeSameAs(first);
    }

    [Fact]
    public void GetInstalledPrinters_ShouldEnumerateOnce_WhenItIsAskedTwiceInARow()
    {
        var service = new Service_SharedPrinterCapabilities();

        var first = service.GetInstalledPrinters();
        var second = service.GetInstalledPrinters();

        second.Should().BeSameAs(first);
    }

    [Fact]
    public void GetFavoriteSettings_ShouldOfferDefaultSettingOnly_WhenThePrinterIsUnknown()
    {
        var service = new Service_SharedPrinterCapabilities();

        var favorites = service.GetFavoriteSettings("MTM No Such Printer 0003");

        favorites.Should().ContainSingle().Which.Name.Should()
            .Be(Model_PrinterFavoriteSetting.DefaultSettingName);
    }

    [Fact]
    public void Resolve_ShouldNameThePrinterAndNotApply_WhenTheSavedPrinterNoLongerExists()
    {
        var service = new Service_SharedPrinterCapabilities();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup { PrinterName = "MTM No Such Printer 0001", Copies = 2 }
        );

        resolution.Applies.Should().BeFalse();
        resolution.FailingSettings.Should().Contain("printer");
    }

    [SkippableFact]
    public void Resolve_ShouldNameTheFavorite_WhenThePrinterDoesNotOfferIt()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                FavoriteSettingName = "MTM No Such Favorite Setting 0001",
            }
        );

        resolution.Applies.Should().BeFalse();
        resolution.FailingSettings.Should().Contain("favorite setting");
    }

    [SkippableFact]
    public void Resolve_ShouldApply_WhenThePrinterAndDefaultFavoriteExist()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                FavoriteSettingName = Model_PrinterFavoriteSetting.DefaultSettingName,
            }
        );

        resolution.Applies.Should().BeTrue();
    }

    [Fact]
    public void Resolve_ShouldFailThePrinter_WhenNoneIsChosen()
    {
        var service = new Service_SharedPrinterCapabilities();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup()
        );

        resolution.Applies.Should().BeFalse();
        resolution.FailingSettings.Should().Contain("printer");
    }

    [Fact]
    public void GetDefaultPrinter_ShouldNotThrow_WhenTheMachineHasNoDefaultPrinter()
    {
        var service = new Service_SharedPrinterCapabilities();

        var defaultPrinter = service.GetDefaultPrinter();

        (defaultPrinter is null || defaultPrinter.Length > 0).Should().BeTrue();
    }

    [SkippableFact]
    public void ApplyToJob_ShouldSetTheCopies_WhenThePrinterAndFavoriteApply()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();
        using var document = new PrintDocument();

        var applied = service.ApplyToJob(
            document,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                FavoriteSettingName = Model_PrinterFavoriteSetting.DefaultSettingName,
                Copies = 3,
            }
        );

        applied.Should().BeTrue();
        document.PrinterSettings.Copies.Should().Be(3);
    }

    [Fact]
    public void ApplyToJob_ShouldReturnFalse_WhenThePrinterIsNotInstalled()
    {
        var service = new Service_SharedPrinterCapabilities();
        using var document = new PrintDocument();

        var applied = service.ApplyToJob(
            document,
            new Model_PrintSetup { PrinterName = "MTM No Such Printer 0001" }
        );

        applied.Should().BeFalse();
    }

    private static string? DefaultPrinterName()
    {
        using var probe = new PrintDocument();

        try
        {
            var name = probe.PrinterSettings.PrinterName;

            return string.IsNullOrWhiteSpace(name) || !probe.PrinterSettings.IsValid ? null : name;
        }
        catch (InvalidPrinterException)
        {
            return null;
        }
    }
}