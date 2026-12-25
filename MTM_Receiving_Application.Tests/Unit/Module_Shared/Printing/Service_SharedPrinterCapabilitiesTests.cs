using System;
using System.Drawing.Printing;
using System.Linq;
using System.Runtime.InteropServices;
using FluentAssertions;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;
using Xunit;

namespace MTM_Receiving_Application.Tests.Unit.Module_Shared.Printing;

/// <summary>
/// One owner of what a printer reports and whether a saved setup still applies to it: a removed printer
/// resolves as not applicable with it named, a tray it does not offer fails the resolution, and the
/// Zebra type never resolves a tray at all (FR-061, FR-062, FR-063).
/// </summary>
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
        // One print asks the same printer the same questions several times — the pre-print checks, the
        // preview render and the window's own list — and opening a network printer's settings costs
        // hundreds of milliseconds each time. The cached answer is the same object, which is how the
        // second ask can be seen to have skipped the driver.
        var service = new Service_SharedPrinterCapabilities();

        var first = service.GetCapabilities("MTM No Such Printer 0002");
        var second = service.GetCapabilities("MTM No Such Printer 0002");

        second.Should().BeSameAs(first, "a second ask within the cache window must not re-open the driver");
    }

    [Fact]
    public void GetInstalledPrinters_ShouldEnumerateOnce_WhenItIsAskedTwiceInARow()
    {
        var service = new Service_SharedPrinterCapabilities();

        var first = service.GetInstalledPrinters();
        var second = service.GetInstalledPrinters();

        second.Should().BeSameAs(first, "the list is kept for a short window rather than rebuilt per ask");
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
    public void Resolve_ShouldFailOnTheTray_WhenThePrinterDoesNotOfferIt()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();
        var offeredPaper = service.GetCapabilities(printerName).PaperSizes.FirstOrDefault();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                PaperName = offeredPaper ?? "Letter",
                PaperSourceName = "MTM No Such Tray",
                PaperSourceRawKind = 999,
            }
        );

        resolution.Applies.Should().BeFalse();
        resolution.FailingSettings.Should().Contain("tray");
    }

    [SkippableFact]
    public void Resolve_ShouldNeverResolveATray_WhenTheTypeUsesNoTray()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();
        var offeredPaper = service.GetCapabilities(printerName).PaperSizes.FirstOrDefault();

        var resolution = service.Resolve(
            PrintTypeCatalog.MiniLabelsKey,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                PaperName = offeredPaper ?? "Letter",
                PaperSourceName = "MTM No Such Tray",
                PaperSourceRawKind = 999,
            }
        );

        resolution.FailingSettings.Should().NotContain("tray");
        resolution.PaperSourceName.Should().BeNull();
    }

    [SkippableFact]
    public void Resolve_ShouldFailWholeResolution_WhenTheSavedDriverBlockWillNotApply()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var service = new Service_SharedPrinterCapabilities();
        var offeredPaper = service.GetCapabilities(printerName).PaperSizes.FirstOrDefault();

        var resolution = service.Resolve(
            PrintTypeCatalog.NormalLabelsKey,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                PaperName = offeredPaper ?? "Letter",
                DevModeBase64 = Convert.ToBase64String(new byte[220]),
            }
        );

        resolution.Applies.Should().BeFalse();
        resolution.FailingSettings.Should().Contain("driver settings");
    }

    [Fact]
    public void GetDefaultPrinter_ShouldNotThrow_WhenTheMachineHasNoDefaultPrinter()
    {
        var service = new Service_SharedPrinterCapabilities();

        var defaultPrinter = service.GetDefaultPrinter();

        // Either a printer name or null: what matters is that the machine is asked without an exception.
        (defaultPrinter is null || defaultPrinter.Length > 0).Should().BeTrue();
    }

    [SkippableFact]
    public void ApplyToJob_ShouldWriteTheChosenTrayIntoTheJobBlock_WhenTheSetupNamesATray()
    {
        var printerName = DefaultPrinterName();
        Skip.If(printerName is null, "No installed printer is available.");

        var probe = new PrinterSettings { PrinterName = printerName };
        var currentTray = ReadJobTray(probe.GetHdevmode());
        var chosen = probe
            .PaperSources.Cast<PaperSource>()
            .FirstOrDefault(source => (short)source.RawKind != currentTray);
        Skip.If(chosen is null, "The default printer offers only one tray.");

        var service = new Service_SharedPrinterCapabilities();
        using var document = new PrintDocument();

        var applied = service.ApplyToJob(
            document,
            new Model_PrintSetup
            {
                PrinterName = printerName,
                PaperName = string.Empty,
                PaperSourceName = chosen.SourceName,
                PaperSourceRawKind = (short)chosen.RawKind,
            }
        );

        applied.Should().BeTrue();
        ReadJobTray(document.PrinterSettings.GetHdevmode(document.DefaultPageSettings))
            .Should()
            .Be((short)chosen.RawKind);
    }

    private static short? ReadJobTray(IntPtr handle)
    {
        if (handle == IntPtr.Zero)
        {
            return null;
        }

        var target = GlobalLock(handle);

        try
        {
            if (target == IntPtr.Zero)
            {
                return null;
            }

            var block = new byte[220];
            Marshal.Copy(target, block, 0, block.Length);
            return Helper_PrinterDevMode.ReadPaperSource(block);
        }
        finally
        {
            if (target != IntPtr.Zero)
            {
                GlobalUnlock(handle);
            }

            GlobalFree(handle);
        }
    }

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalFree(IntPtr handle);

    [DllImport("kernel32.dll")]
    private static extern IntPtr GlobalLock(IntPtr handle);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GlobalUnlock(IntPtr handle);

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
