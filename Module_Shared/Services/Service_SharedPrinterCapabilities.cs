using System;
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
/// The one owner of printer discovery, Favorite Setting discovery, validity and applying a setup to one
/// job. The application never asks the driver for individual trays or paper types: the operator chooses
/// a printer and one of that printer's Favorite Settings.
/// </summary>
public sealed class Service_SharedPrinterCapabilities : IService_SharedPrinterCapabilities
{
    private const string PrinterSettingName = "printer";
    private const string FavoriteSettingName = "favorite setting";

    private static readonly TimeSpan s_capabilitiesLifetime = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan s_installedPrintersLifetime = TimeSpan.FromSeconds(30);

    private readonly System.Collections.Concurrent.ConcurrentDictionary<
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

    /// <inheritdoc />
    public IReadOnlyList<Model_PrinterFavoriteSetting> GetFavoriteSettings(string printerName) =>
        Helper_PrinterFavoriteSettings.Read(printerName);

    private static Model_PrinterCapabilities ReadCapabilities(string name)
    {
        try
        {
            var settings = new PrinterSettings { PrinterName = name };

            if (!settings.IsValid)
            {
                return Invalid(name);
            }

            var area = ReadPrintableArea(name);

            return new Model_PrinterCapabilities(name, true, area.Width, area.Height);
        }
        catch (Exception ex) when (ex is InvalidPrinterException or Win32Exception)
        {
            return Invalid(name);
        }
    }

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
        _ = PrintTypeCatalog.Get(printTypeKey);

        var failing = new List<string>();
        var printerName = setup.PrinterName?.Trim();

        if (string.IsNullOrWhiteSpace(printerName))
        {
            failing.Add(PrinterSettingName);
        }
        else
        {
            var capabilities = GetCapabilities(printerName);

            if (!capabilities.IsValid)
            {
                failing.Add(PrinterSettingName);
            }
            else if (!OffersFavorite(printerName, setup.FavoriteSettingName))
            {
                failing.Add(FavoriteSettingName);
            }
        }

        return new Model_PrintResolution(failing.Count == 0, failing);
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
            settings.PrinterName = setup.PrinterName.Trim();

            if (!settings.IsValid)
            {
                return false;
            }

            var favorite = ResolveFavorite(settings.PrinterName, setup.FavoriteSettingName);

            if (favorite is null || !Helper_PrinterDevMode.TryApplyFavorite(settings, favorite))
            {
                return false;
            }

            settings.Copies = (short)setup.ResolveCopies();
            return true;
        }
        catch (Exception ex)
            when (ex is InvalidPrinterException or Win32Exception or ArgumentException)
        {
            return false;
        }
    }

    private bool OffersFavorite(string printerName, string? favoriteName)
    {
        var wanted = string.IsNullOrWhiteSpace(favoriteName)
            ? Model_PrinterFavoriteSetting.DefaultSettingName
            : favoriteName.Trim();

        return GetFavoriteSettings(printerName)
            .Any(item => string.Equals(item.Name, wanted, StringComparison.OrdinalIgnoreCase));
    }

    private Model_PrinterFavoriteSetting? ResolveFavorite(
        string printerName,
        string? favoriteName
    )
    {
        var wanted = string.IsNullOrWhiteSpace(favoriteName)
            ? Model_PrinterFavoriteSetting.DefaultSettingName
            : favoriteName.Trim();

        return GetFavoriteSettings(printerName)
            .FirstOrDefault(item =>
                string.Equals(item.Name, wanted, StringComparison.OrdinalIgnoreCase)
            );
    }

    private static Model_PrinterCapabilities Invalid(string printerName) =>
        new(printerName, false);
}