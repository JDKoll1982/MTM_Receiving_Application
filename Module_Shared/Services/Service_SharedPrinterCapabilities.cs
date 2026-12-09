using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Printing;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// The one owner of printer discovery, validity, offered media, saved-selection resolution and applying
/// a setup to one job. The DEVMODE interop stays in <see cref="Helper_PrinterDevMode"/>; this service
/// only decides which printer, paper and tray are offered and whether a saved setup still applies.
/// </summary>
public sealed class Service_SharedPrinterCapabilities : IService_SharedPrinterCapabilities
{
    private const string PrinterSettingName = "printer";
    private const string PaperSettingName = "paper";
    private const string TraySettingName = "tray";
    private const string OrientationSettingName = "orientation";
    private const string DriverSettingsSettingName = "driver settings";

    /// <inheritdoc />
    public IReadOnlyList<string> GetInstalledPrinters()
    {
        try
        {
            var printers = new List<string>();

            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                printers.Add(printer);
            }

            return printers;
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return Array.Empty<string>();
        }
    }

    /// <inheritdoc />
    public string? GetDefaultPrinter()
    {
        try
        {
            var defaultPrinter = new PrinterSettings().PrinterName;

            return string.IsNullOrWhiteSpace(defaultPrinter) ? null : defaultPrinter;
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public Model_PrinterCapabilities GetCapabilities(string printerName)
    {
        if (string.IsNullOrWhiteSpace(printerName))
        {
            return Invalid(printerName ?? string.Empty);
        }

        var name = printerName.Trim();

        try
        {
            var settings = new PrinterSettings { PrinterName = name };

            if (!settings.IsValid)
            {
                return Invalid(name);
            }

            var papers = new List<string>();

            foreach (PaperSize paper in settings.PaperSizes)
            {
                papers.Add(paper.PaperName);
            }

            var sources = new List<string>();

            foreach (PaperSource source in settings.PaperSources)
            {
                sources.Add(source.SourceName);
            }

            // The printable area is the one fact a page-fit check needs, so it is read here while the
            // printer is open rather than by every caller.
            var area = ReadPrintableArea(name);

            return new Model_PrinterCapabilities(
                name,
                true,
                papers,
                sources,
                settings.SupportsColor,
                area.Width,
                area.Height
            );
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return Invalid(name);
        }
    }

    /// <summary>
    /// Reads the area the printer can actually mark, in millimetres from the sheet's corner. A printer
    /// that will not report one answers zero, which the page-fit check treats as unknown.
    /// </summary>
    private static (float Width, float Height) ReadPrintableArea(string printerName)
    {
        try
        {
            using var document = new PrintDocument();
            document.PrinterSettings.PrinterName = printerName;

            var area = document.DefaultPageSettings.PrintableArea;

            return (area.Width / 100f * 25.4f, area.Height / 100f * 25.4f);
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return (0f, 0f);
        }
    }

    /// <inheritdoc />
    public Model_PrintResolution Resolve(string printTypeKey, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var definition = PrintTypeCatalog.Get(printTypeKey);
        var failing = new List<string>();
        var printerName = setup.PrinterName?.Trim();

        Model_PrinterCapabilities? capabilities = null;

        if (string.IsNullOrWhiteSpace(printerName))
        {
            failing.Add(PrinterSettingName);
        }
        else
        {
            capabilities = GetCapabilities(printerName);

            if (!capabilities.IsValid)
            {
                failing.Add(PrinterSettingName);
            }
        }

        var devModeApplied = false;

        if (capabilities is { IsValid: true } && printerName is not null)
        {
            if (
                !string.IsNullOrWhiteSpace(setup.PaperName)
                && !Offers(capabilities.PaperSizes, setup.PaperName)
            )
            {
                failing.Add(PaperSettingName);
            }

            if (
                definition.UsesTray
                && !string.IsNullOrWhiteSpace(setup.PaperSourceName)
                && !Offers(capabilities.PaperSources, setup.PaperSourceName)
            )
            {
                failing.Add(TraySettingName);
            }

            var probe = CreateSettings(printerName);

            if (probe is not null)
            {
                if (setup.Landscape && probe.LandscapeAngle == 0)
                {
                    failing.Add(OrientationSettingName);
                }

                var devMode = setup.GetDevMode();

                if (devMode is { Length: > 0 })
                {
                    var applied = false;

                    try
                    {
                        applied = Helper_PrinterDevMode.TryApply(probe, devMode);
                    }
                    catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
                    {
                        applied = false;
                    }

                    if (applied)
                    {
                        devModeApplied = true;
                    }
                    else
                    {
                        failing.Add(DriverSettingsSettingName);
                    }
                }
            }
        }

        if (failing.Count > 0)
        {
            return new Model_PrintResolution(false, failing);
        }

        var paperName = string.IsNullOrWhiteSpace(setup.PaperName) ? null : setup.PaperName;
        var paperSourceName =
            definition.UsesTray && !string.IsNullOrWhiteSpace(setup.PaperSourceName)
                ? setup.PaperSourceName
                : null;

        return new Model_PrintResolution(true, Array.Empty<string>(), paperName, paperSourceName, devModeApplied);
    }

    /// <inheritdoc />
    public bool ApplyToJob(PrintDocument document, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        if (string.IsNullOrWhiteSpace(setup.PrinterName))
        {
            return false;
        }

        try
        {
            var settings = document.PrinterSettings;
            settings.PrinterName = setup.PrinterName;

            if (!settings.IsValid)
            {
                return false;
            }

            var devMode = setup.GetDevMode();

            if (devMode is { Length: > 0 } && !Helper_PrinterDevMode.TryApply(settings, devMode))
            {
                return false;
            }

            settings.Copies = (short)setup.ResolveCopies();

            var pageSettings = document.DefaultPageSettings;
            pageSettings.Landscape = setup.Landscape;

            if (!string.IsNullOrWhiteSpace(setup.PaperName))
            {
                var paper = ResolvePaper(settings, setup.PaperName);

                if (paper is null)
                {
                    return false;
                }

                pageSettings.PaperSize = paper;

                // Setting the paper can put the orientation back, so the rotation is set again.
                pageSettings.Landscape = setup.Landscape;
            }

            if (!string.IsNullOrWhiteSpace(setup.PaperSourceName))
            {
                var source = ResolvePaperSource(settings, setup.PaperSourceName);

                if (source is null)
                {
                    return false;
                }

                pageSettings.PaperSource = source;
            }

            // Colour is a job setting rather than a driver one, so it is set last and always
            // (FR-008: the job is greyscale, not only the picture of it).
            pageSettings.Color = !setup.Grayscale;

            return true;
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return false;
        }
    }

    private static PrinterSettings? CreateSettings(string printerName)
    {
        try
        {
            var settings = new PrinterSettings { PrinterName = printerName };

            return settings.IsValid ? settings : null;
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return null;
        }
    }

    private static bool Offers(IReadOnlyList<string> offered, string wanted)
    {
        var wantedTrimmed = wanted.Trim();

        foreach (var candidate in offered)
        {
            if (string.Equals(candidate.Trim(), wantedTrimmed, StringComparison.OrdinalIgnoreCase))
            {
                return true;
            }
        }

        return false;
    }

    private static PaperSize? ResolvePaper(PrinterSettings settings, string paperName)
    {
        var wanted = paperName.Trim();

        foreach (PaperSize candidate in settings.PaperSizes)
        {
            if (string.Equals(candidate.PaperName.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static PaperSource? ResolvePaperSource(PrinterSettings settings, string sourceName)
    {
        var wanted = sourceName.Trim();

        foreach (PaperSource candidate in settings.PaperSources)
        {
            if (string.Equals(candidate.SourceName.Trim(), wanted, StringComparison.OrdinalIgnoreCase))
            {
                return candidate;
            }
        }

        return null;
    }

    private static Model_PrinterCapabilities Invalid(string printerName) =>
        new(printerName, false, Array.Empty<string>(), Array.Empty<string>(), false);
}
