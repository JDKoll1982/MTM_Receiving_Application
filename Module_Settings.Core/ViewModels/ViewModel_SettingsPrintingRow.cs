using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// One row of the Printing page: one print type, the printer it goes to, its orientation and its
/// `Test print` (FR-041, FR-042, FR-043).
/// </summary>
public partial class ViewModel_SettingsPrintingRow : ObservableObject
{
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _testPrint;
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _save;

    /// <summary>Creates a row for one print type.</summary>
    /// <param name="printType">The catalogue entry the row stands for.</param>
    /// <param name="setup">The saved setup the row opens on.</param>
    /// <param name="printers">The printers that can be chosen.</param>
    /// <param name="testPrint">How the page prints one page for this row.</param>
    /// <param name="save">How the page keeps this row's choice.</param>
    public ViewModel_SettingsPrintingRow(
        Model_PrintTypeDefinition printType,
        Model_PrintSetup setup,
        IReadOnlyList<string> printers,
        Func<ViewModel_SettingsPrintingRow, Task> testPrint,
        Func<ViewModel_SettingsPrintingRow, Task> save
    )
    {
        ArgumentNullException.ThrowIfNull(printType);
        ArgumentNullException.ThrowIfNull(setup);

        _testPrint = testPrint ?? throw new ArgumentNullException(nameof(testPrint));
        _save = save ?? throw new ArgumentNullException(nameof(save));

        PrintType = printType;
        Setup = setup;
        PrinterNames = printers ?? [];
        _selectedPrinter = setup.PrinterName;
        _landscape = setup.Landscape;
    }

    /// <summary>The print type the row stands for.</summary>
    public Model_PrintTypeDefinition PrintType { get; }

    /// <summary>The saved setup, kept up to date as the row is edited.</summary>
    public Model_PrintSetup Setup { get; }

    /// <summary>The printer the row shows and saves.</summary>
    public IReadOnlyList<string> PrinterNames { get; }

    /// <summary>The row's title.</summary>
    public string DisplayName => PrintType.DisplayName;

    /// <summary>The page and orientation defaults the row states.</summary>
    public string DefaultsText =>
        $"{(string.IsNullOrWhiteSpace(Setup.PaperName) ? "the printer's own stock" : Setup.PaperName)} · "
        + $"{(Landscape ? "landscape" : "portrait")}";

    /// <summary>The printer this print type goes to.</summary>
    [ObservableProperty]
    private string _selectedPrinter = string.Empty;

    /// <summary>Whether this print type prints a quarter turn.</summary>
    [ObservableProperty]
    private bool _landscape;

    partial void OnSelectedPrinterChanged(string value)
    {
        Setup.PrinterName = value;
        OnPropertyChanged(nameof(IsConfigured));
    }

    partial void OnLandscapeChanged(bool value)
    {
        Setup.Landscape = value;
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
