using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// The Printing page: every print type once, with the printer it goes to, its page and orientation
/// defaults, and a `Test print` that proves one page without spending a real job (FR-041, FR-042,
/// FR-043, SC-006).
/// </summary>
public partial class ViewModel_Settings_Printing : ObservableObject
{
    private readonly IService_SharedPrintSettings _settings;
    private readonly IService_SharedPrinterCapabilities _capabilities;
    private readonly IService_SharedPrintTestPage _testPage;
    private readonly IService_UserSessionManager _sessionManager;

    /// <summary>Creates the page's view model.</summary>
    /// <param name="settings">Where each print type's setup is kept.</param>
    /// <param name="capabilities">The one owner of printer capabilities.</param>
    /// <param name="testPage">What prints the one-page test.</param>
    /// <param name="sessionManager">Who is signed in, for the test page and for the saved setups.</param>
    public ViewModel_Settings_Printing(
        IService_SharedPrintSettings settings,
        IService_SharedPrinterCapabilities capabilities,
        IService_SharedPrintTestPage testPage,
        IService_UserSessionManager sessionManager
    )
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
        _testPage = testPage ?? throw new ArgumentNullException(nameof(testPage));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
    }

    /// <summary>One row per catalogue entry, in the catalogue's order.</summary>
    public ObservableCollection<ViewModel_SettingsPrintingRow> Rows { get; } = [];

    /// <summary>The sentence the page shows in place after an action.</summary>
    [ObservableProperty]
    public partial string ResultText { get; set; } = string.Empty;

    /// <summary>
    /// Fills the page: every print type the application prints, once, on the setup it is saved with.
    /// </summary>
    /// <returns>A task that completes when the page has been read.</returns>
    public async Task LoadAsync()
    {
        var printers = _capabilities.GetInstalledPrinters();

        Rows.Clear();

        foreach (var printType in PrintTypeCatalog.All)
        {
            var setup = await _settings.GetAsync(printType.Key);

            Rows.Add(
                new ViewModel_SettingsPrintingRow(
                    printType,
                    setup,
                    printers,
                    TestPrintAsync,
                    SaveAsync,
                    TraysForPrinter,
                    PaperTypesForPrinter
                )
            );
        }
    }

    /// <summary>
    /// The trays a printer offers, which is empty for a printer that names none or cannot be asked, so the
    /// box is disabled rather than the page failing to load.
    /// </summary>
    private IReadOnlyList<string> TraysForPrinter(string printerName)
    {
        try
        {
            return _capabilities.GetCapabilities(printerName)?.PaperSources ?? (string[])[];
        }
        catch (Exception)
        {
            return (string[])[];
        }
    }

    /// <summary>
    /// The paper types a printer offers, which is empty for a printer that names none or cannot be asked,
    /// so the box is disabled rather than the page failing to load.
    /// </summary>
    private IReadOnlyList<Model_PrinterPaperType> PaperTypesForPrinter(string printerName)
    {
        try
        {
            return _capabilities.GetCapabilities(printerName)?.PaperTypes
                ?? (Model_PrinterPaperType[])[];
        }
        catch (Exception)
        {
            return (Model_PrinterPaperType[])[];
        }
    }

    /// <summary>Reloads the page.</summary>
    /// <returns>A task that completes when the page has been re-read.</returns>
    [RelayCommand]
    public Task RefreshAsync() => LoadAsync();

    /// <summary>Keeps every row's choice.</summary>
    /// <returns>A task that completes when the choices have been saved.</returns>
    [RelayCommand]
    public async Task SaveAllAsync()
    {
        foreach (var row in Rows)
        {
            await SaveAsync(row);
        }
    }

    /// <summary>
    /// Keeps every row that the operator edited, so leaving the page does not discard a changed printer,
    /// tray, paper type or orientation.
    /// </summary>
    /// <returns>A task that completes when the edited rows have been saved.</returns>
    public async Task SaveUnsavedAsync()
    {
        foreach (var row in Rows.Where(candidate => candidate.HasUnsavedChanges))
        {
            await SaveAsync(row);
        }
    }

    private async Task SaveAsync(ViewModel_SettingsPrintingRow row)
    {
        row.Setup.SavedAt = DateTimeOffset.UtcNow;

        var saved = await _settings.SaveAsync(row.PrintType.Key, row.Setup);

        if (saved?.Success == false)
        {
            ResultText = $"The {row.DisplayName} setup was not kept: {saved.ErrorMessage}";
            return;
        }

        row.MarkSaved();
        ResultText = $"The {row.DisplayName} setup was kept for {OperatorName()}: {row.SelectedPrinter}.";
    }

    private async Task TestPrintAsync(ViewModel_SettingsPrintingRow row)
    {
        var result = await _testPage.PrintOnePageAsync(
            row.PrintType.Key,
            row.Setup,
            OperatorName(),
            System.Threading.CancellationToken.None
        );

        // The outcome is reported here, in place, so the page is never left without an answer
        // (FR-042, SC-010).
        ResultText = result.Outcome == Module_Shared.Enums.Enum_PrintJobOutcome.Sent
            ? $"{row.DisplayName}: one page was sent to {row.SelectedPrinter}. {Helper_SharedPrintResultText.Describe(result)}"
            : Helper_SharedPrintResultText.Describe(result);
    }

    private string OperatorName() =>
        _sessionManager.CurrentSession?.User?.EmployeeNumber.ToString(
            System.Globalization.CultureInfo.InvariantCulture
        ) ?? string.Empty;
}
