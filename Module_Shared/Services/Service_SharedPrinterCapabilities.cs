using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing.Printing;
using System.Linq;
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
    private const string PaperTypeSettingName = "paper type";
    private const string OrientationSettingName = "orientation";
    private const string DriverSettingsSettingName = "driver settings";

    /// <summary>
    /// How long a printer description is trusted. One print asks the same printer the same questions
    /// several times — the pre-print checks, the preview render and the window's own printer list — and
    /// opening a network printer's settings costs hundreds of milliseconds each time. A short window
    /// collapses that to one open without hiding a printer that was just installed.
    /// </summary>
    private static readonly TimeSpan s_capabilitiesLifetime = TimeSpan.FromSeconds(30);

    private static readonly TimeSpan s_installedPrintersLifetime = TimeSpan.FromSeconds(30);

    private readonly ConcurrentDictionary<
        string,
        (DateTimeOffset CapturedAt, Model_PrinterCapabilities Value)
    > _capabilities = new(StringComparer.OrdinalIgnoreCase);

    private readonly object _installedPrintersLock = new();
    private (DateTimeOffset CapturedAt, IReadOnlyList<string> Value)? _installedPrinters;

    /// <inheritdoc />
    public IReadOnlyList<string> GetInstalledPrinters()
    {
        lock (_installedPrintersLock)
        {
            if (
                _installedPrinters is { } cached
                && DateTimeOffset.UtcNow - cached.CapturedAt < s_installedPrintersLifetime
            )
            {
                return cached.Value;
            }
        }

        IReadOnlyList<string> printers;

        try
        {
            var names = new List<string>();

            foreach (string printer in PrinterSettings.InstalledPrinters)
            {
                names.Add(printer);
            }

            printers = names;
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            printers = Array.Empty<string>();
        }

        lock (_installedPrintersLock)
        {
            _installedPrinters = (DateTimeOffset.UtcNow, printers);
        }

        return printers;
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

        if (
            _capabilities.TryGetValue(name, out var cached)
            && DateTimeOffset.UtcNow - cached.CapturedAt < s_capabilitiesLifetime
        )
        {
            return cached.Value;
        }

        var value = ReadCapabilities(name);
        _capabilities[name] = (DateTimeOffset.UtcNow, value);

        return value;
    }

    private static Model_PrinterCapabilities ReadCapabilities(string name)
    {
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
            var paperTypes = Helper_PrinterPaperTypes.Read(name);

            return new Model_PrinterCapabilities(
                name,
                true,
                papers,
                sources,
                settings.SupportsColor,
                area.Width,
                area.Height,
                paperTypes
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
            var probe = CreateSettings(printerName);

            if (probe is not null)
            {
                // The driver rarely spells a paper the way a person does: the same Letter sheet can be
                // "Letter" or "8 1/2x11", so the setup is matched the same way the job applies it.
                if (!string.IsNullOrWhiteSpace(setup.PaperName) && ResolvePaper(probe, setup) is null)
                {
                    failing.Add(PaperSettingName);
                }

                if (
                    definition.UsesTray
                    && !string.IsNullOrWhiteSpace(setup.PaperSourceName)
                    && ResolvePaperSource(probe, setup) is null
                )
                {
                    failing.Add(TraySettingName);
                }

                if (
                    definition.UsesTray
                    && (capabilities.PaperTypes ?? []).Count > 0
                    && (
                        !string.IsNullOrWhiteSpace(setup.PaperTypeName)
                        || setup.PaperTypeRawKind > 0
                    )
                    && Helper_PrinterMediaMatch.FindPaperType(
                        capabilities.PaperTypes ?? [],
                        setup
                    ) is null
                )
                {
                    failing.Add(PaperTypeSettingName);
                }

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

            // A driver block that cannot be re-applied is dropped rather than failing the job: the paper,
            // tray and rotation below still describe the page, and the preview already told the operator
            // which saved setting no longer fits (FR-008, FR-062).
            var devMode = setup.GetDevMode();

            if (devMode is { Length: > 0 })
            {
                try
                {
                    Helper_PrinterDevMode.TryApply(settings, devMode);
                }
                catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
                {
                    // The printer's own defaults stand in for a block this driver will not take.
                }
            }

            settings.Copies = (short)setup.ResolveCopies();

            var pageSettings = document.DefaultPageSettings;
            pageSettings.Landscape = setup.Landscape;

            if (!string.IsNullOrWhiteSpace(setup.PaperName))
            {
                var paper = ResolvePaper(settings, setup);

                if (paper is not null)
                {
                    pageSettings.PaperSize = paper;

                    // Setting the paper can put the orientation back, so the rotation is set again.
                    pageSettings.Landscape = setup.Landscape;
                }
            }

            if (!string.IsNullOrWhiteSpace(setup.PaperSourceName))
            {
                var source = ResolvePaperSource(settings, setup);

                if (source is not null)
                {
                    pageSettings.PaperSource = source;
                }
            }

            // Colour is a job setting rather than a driver one, so it is set last and always
            // (FR-008: the job is greyscale, not only the picture of it).
            pageSettings.Color = !setup.Grayscale;

            if (
                !string.IsNullOrWhiteSpace(setup.PaperTypeName) || setup.PaperTypeRawKind > 0
            )
            {
                var paperType = Helper_PrinterMediaMatch.FindPaperType(
                    GetCapabilities(setup.PrinterName).PaperTypes ?? [],
                    setup
                );
                var rawKind = paperType?.RawKind ?? setup.PaperTypeRawKind;

                if (rawKind > 0)
                {
                    Helper_PrinterDevMode.TrySetMediaType(settings, rawKind);
                }
            }

            // The spooler merges the settings through the driver, and only what is in the block before
            // that merge reaches the driver's private part. Without this the chosen tray is patched
            // afterwards and the driver keeps feeding from the tray the earlier block named.
            Helper_PrinterDevMode.TryWritePageSettings(settings, pageSettings);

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

    private static PaperSize? ResolvePaper(PrinterSettings settings, Model_PrintSetup setup) =>
        Helper_PrinterMediaMatch.FindPaper(settings.PaperSizes.Cast<PaperSize>(), setup);

    private static PaperSource? ResolvePaperSource(PrinterSettings settings, Model_PrintSetup setup) =>
        Helper_PrinterMediaMatch.FindSource(settings.PaperSources.Cast<PaperSource>(), setup);

    private static Model_PrinterCapabilities Invalid(string printerName) =>
        new(printerName, false, Array.Empty<string>(), Array.Empty<string>(), false);
}
