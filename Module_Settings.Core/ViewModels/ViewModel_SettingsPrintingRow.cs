using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// One row of the Printing page: one print type, the printer it goes to, the tray and paper type it
/// uses, its orientation and its `Test print` (FR-041, FR-042, FR-043).
/// </summary>
public partial class ViewModel_SettingsPrintingRow : ObservableObject
{
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _testPrint;
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _save;
    private readonly Func<string, IReadOnlyList<string>> _traysForPrinter;
    private readonly Func<string, IReadOnlyList<Model_PrinterPaperType>> _paperTypesForPrinter;
    private IReadOnlyList<Model_PrinterPaperType> _offeredPaperTypes = [];
    private string _savedSetupSnapshot = string.Empty;

    /// <summary>Creates a row for one print type.</summary>
    /// <param name="printType">The catalogue entry the row stands for.</param>
    /// <param name="setup">The saved setup the row opens on.</param>
    /// <param name="printers">The printers that can be chosen.</param>
    /// <param name="testPrint">How the page prints one page for this row.</param>
    /// <param name="save">How the page keeps this row's choice.</param>
    /// <param name="traysForPrinter">The trays a chosen printer offers.</param>
    /// <param name="paperTypesForPrinter">The paper types a chosen printer offers.</param>
    public ViewModel_SettingsPrintingRow(
        Model_PrintTypeDefinition printType,
        Model_PrintSetup setup,
        IReadOnlyList<string> printers,
        Func<ViewModel_SettingsPrintingRow, Task> testPrint,
        Func<ViewModel_SettingsPrintingRow, Task> save,
        Func<string, IReadOnlyList<string>> traysForPrinter,
        Func<string, IReadOnlyList<Model_PrinterPaperType>> paperTypesForPrinter
    )
    {
        ArgumentNullException.ThrowIfNull(printType);
        ArgumentNullException.ThrowIfNull(setup);

        _testPrint = testPrint ?? throw new ArgumentNullException(nameof(testPrint));
        _save = save ?? throw new ArgumentNullException(nameof(save));
        _traysForPrinter =
            traysForPrinter ?? throw new ArgumentNullException(nameof(traysForPrinter));
        _paperTypesForPrinter =
            paperTypesForPrinter
            ?? throw new ArgumentNullException(nameof(paperTypesForPrinter));

        PrintType = printType;
        Setup = setup;
        PrinterNames = printers ?? (string[])[];
        SelectedPrinter = setup.PrinterName;
        Landscape = setup.Landscape;

        LoadTrays(setup.PrinterName);
        LoadPaperTypes(setup.PrinterName);
        _savedSetupSnapshot = CaptureSetupSnapshot();
    }

    /// <summary>The print type the row stands for.</summary>
    public Model_PrintTypeDefinition PrintType { get; }

    /// <summary>The saved setup, kept up to date as the row is edited.</summary>
    public Model_PrintSetup Setup { get; }

    /// <summary>The printer the row shows and saves.</summary>
    public IReadOnlyList<string> PrinterNames { get; }

    /// <summary>The row's title.</summary>
    public string DisplayName => PrintType.DisplayName;

    /// <summary>The row a tray box shows when the printer's own choice is kept.</summary>
    public const string DefaultTrayOption = "(printer's own tray)";

    /// <summary>The row a paper type box shows when the printer's own choice is kept.</summary>
    public const string DefaultPaperTypeOption = "(printer's own paper type)";

    /// <summary>The page and orientation defaults the row states.</summary>
    public string DefaultsText =>
        $"{(string.IsNullOrWhiteSpace(Setup.PaperName) ? "the printer's own stock" : Setup.PaperName)} · "
        + $"{(Landscape ? "landscape" : "portrait")}"
        + $"{(string.IsNullOrWhiteSpace(Setup.PaperTypeName) ? string.Empty : $" · {Setup.PaperTypeName}")}"
        + $"{(string.IsNullOrWhiteSpace(Setup.PaperSourceName) ? string.Empty : $" · {Setup.PaperSourceName}")}";

    /// <summary>The printer this print type goes to.</summary>
    [ObservableProperty]
    public partial string SelectedPrinter { get; set; } = string.Empty;

    /// <summary>Whether this print type prints a quarter turn.</summary>
    [ObservableProperty]
    public partial bool Landscape { get; set; }

    /// <summary>The trays the chosen printer offers, or none when no printer is chosen yet.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> TrayNames { get; set; } = (string[])[];

    /// <summary>
    /// The tray this print type feeds from, or empty to let the printer use its own. A label that does
    /// not print on sheet stock never resolves a tray, so its choice is neither offered nor saved.
    /// </summary>
    [ObservableProperty]
    public partial string SelectedTray { get; set; } = string.Empty;

    /// <summary>The paper types the chosen printer offers, or none when no printer is chosen yet.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> PaperTypeNames { get; set; } = (string[])[];

    /// <summary>
    /// The paper type this print type uses, or empty to let the printer use its own. A label that does
    /// not print on sheet stock never resolves a paper type, so its choice is neither offered nor saved.
    /// </summary>
    [ObservableProperty]
    public partial string SelectedPaperType { get; set; } = string.Empty;

    /// <summary>
    /// True when the operator may choose a tray: the print type uses sheet stock, a printer is chosen, and
    /// that printer reports at least one tray. Everything else leaves the choice to the printer (FR-063).
    /// </summary>
    public bool IsTrayEnabled =>
        PrintType.UsesTray && IsConfigured && TrayNames.Count > 0;

    /// <summary>What the tray box says when it cannot be used, or empty when it can.</summary>
    public string TrayHint =>
        !PrintType.UsesTray
            ? "This label uses the printer's own stock."
            : !IsConfigured
                ? "Choose a printer first."
                : TrayNames.Count == 0
                    ? "This printer does not offer a tray choice."
                    : string.Empty;

    /// <summary>
    /// True when the operator may choose a paper type: the print type uses sheet stock, a printer is
    /// chosen, and that printer reports at least one paper type.
    /// </summary>
    public bool IsPaperTypeEnabled =>
        PrintType.UsesTray && IsConfigured && PaperTypeNames.Count > 0;

    /// <summary>What the paper type box says when it cannot be used, or empty when it can.</summary>
    public string PaperTypeHint =>
        !PrintType.UsesTray
            ? "This label uses the printer's own stock."
            : !IsConfigured
                ? "Choose a printer first."
                : PaperTypeNames.Count == 0
                    ? "This printer does not offer a paper type choice."
                    : string.Empty;

    /// <summary>True when the row holds a choice that has not yet been saved.</summary>
    public bool HasUnsavedChanges =>
        !string.Equals(_savedSetupSnapshot, CaptureSetupSnapshot(), StringComparison.Ordinal);

    /// <summary>Records that the row's current choices have been saved.</summary>
    public void MarkSaved()
    {
        _savedSetupSnapshot = CaptureSetupSnapshot();
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnSelectedPrinterChanged(string value)
    {
        Setup.PrinterName = value;
        LoadTrays(value);
        LoadPaperTypes(value);
        OnPropertyChanged(nameof(IsConfigured));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnLandscapeChanged(bool value)
    {
        Setup.Landscape = value;
        OnPropertyChanged(nameof(DefaultsText));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnSelectedTrayChanged(string value)
    {
        Setup.PaperSourceName =
            string.IsNullOrWhiteSpace(value) || value == DefaultTrayOption ? string.Empty : value;

        // The name is what the driver was asked for; a number from a printer that earlier named the tray
        // no longer describes this one.
        Setup.PaperSourceRawKind = 0;
        OnPropertyChanged(nameof(DefaultsText));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnSelectedPaperTypeChanged(string value)
    {
        var chosen =
            string.IsNullOrWhiteSpace(value) || value == DefaultPaperTypeOption
                ? null
                : _offeredPaperTypes.FirstOrDefault(type =>
                    string.Equals(type.Name, value, StringComparison.OrdinalIgnoreCase)
                );

        Setup.PaperTypeName = chosen?.Name ?? string.Empty;
        Setup.PaperTypeRawKind = chosen?.RawKind ?? 0;
        OnPropertyChanged(nameof(DefaultsText));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private string CaptureSetupSnapshot()
    {
        var copy = Setup.Clone();
        copy.SavedAt = null;
        return copy.ToJson();
    }

    /// <summary>
    /// Reads the trays the chosen printer offers, keeping a saved one only when that printer still has it.
    /// </summary>
    private void LoadTrays(string printerName)
    {
        IReadOnlyList<string> offered = string.IsNullOrWhiteSpace(printerName)
            ? Array.Empty<string>()
            : _traysForPrinter(printerName.Trim());

        TrayNames =
            offered.Count == 0
                ? []
                : new[] { DefaultTrayOption }.Concat(offered).ToList();

        if (offered.Count == 0)
        {
            SelectedTray = string.Empty;
        }
        else
        {
            // A tray the printer no longer offers is dropped from the setup here rather than left to fail
            // the pre-print check, so the page repairs the row while the operator is looking at it.
            var match = string.IsNullOrWhiteSpace(Setup.PaperSourceName)
                ? null
                : offered.FirstOrDefault(tray =>
                    string.Equals(tray, Setup.PaperSourceName, StringComparison.OrdinalIgnoreCase)
                );

            Setup.PaperSourceName = match ?? string.Empty;
            SelectedTray = match ?? DefaultTrayOption;
        }

        OnPropertyChanged(nameof(SelectedTray));
        OnPropertyChanged(nameof(IsTrayEnabled));
        OnPropertyChanged(nameof(TrayHint));
        OnPropertyChanged(nameof(DefaultsText));
    }

    /// <summary>
    /// Reads the paper types the chosen printer offers, keeping a saved one only when that printer
    /// still has it.
    /// </summary>
    private void LoadPaperTypes(string printerName)
    {
        IReadOnlyList<Model_PrinterPaperType> offered = string.IsNullOrWhiteSpace(printerName)
            ? []
            : _paperTypesForPrinter(printerName.Trim());

        _offeredPaperTypes = offered;

        PaperTypeNames =
            offered.Count == 0
                ? []
                : new[] { DefaultPaperTypeOption }.Concat(offered.Select(type => type.Name)).ToList();

        var match =
            !PrintType.UsesTray || offered.Count == 0
                ? null
                : offered.FirstOrDefault(type =>
                    (
                        !string.IsNullOrWhiteSpace(Setup.PaperTypeName)
                        && string.Equals(
                            type.Name,
                            Setup.PaperTypeName,
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                    || (Setup.PaperTypeRawKind > 0 && type.RawKind == Setup.PaperTypeRawKind)
                );

        Setup.PaperTypeName = match?.Name ?? string.Empty;
        Setup.PaperTypeRawKind = match?.RawKind ?? 0;
        SelectedPaperType =
            offered.Count == 0
                ? string.Empty
                : match?.Name ?? DefaultPaperTypeOption;

        OnPropertyChanged(nameof(SelectedPaperType));
        OnPropertyChanged(nameof(IsPaperTypeEnabled));
        OnPropertyChanged(nameof(PaperTypeHint));
        OnPropertyChanged(nameof(DefaultsText));
    }

    /// <summary>True when the row names a printer, which is what Save and Test print need.</summary>
    public bool IsConfigured => !string.IsNullOrWhiteSpace(SelectedPrinter);

    /// <summary>Prints one page on this row's printer.</summary>
    /// <returns>A task that completes when the outcome has been reported.</returns>
    [RelayCommand]
    public Task TestPrintAsync() => _testPrint(this);

    /// <summary>Keeps this row's choice.</summary>
    /// <returns>A task that completes when the choice has been saved.</returns>
    [RelayCommand]
    public Task SaveAsync() => _save(this);
}

