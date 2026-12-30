using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// One row of the Printing page: one print type, the printer it goes to and that printer's Favorite
/// Setting, with its Test print and Save actions.
/// </summary>
public partial class ViewModel_SettingsPrintingRow : ObservableObject
{
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _testPrint;
    private readonly Func<ViewModel_SettingsPrintingRow, Task> _save;
    private readonly Func<string, IReadOnlyList<Model_PrinterFavoriteSetting>> _favoritesForPrinter;
    private IReadOnlyList<Model_PrinterFavoriteSetting> _offeredFavorites = [];
    private string _savedSetupSnapshot = string.Empty;
    private bool _isLoading;

    /// <summary>Creates a row for one print type.</summary>
    /// <param name="printType">The catalogue entry the row stands for.</param>
    /// <param name="setup">The saved setup the row opens on.</param>
    /// <param name="printers">The printers that can be chosen.</param>
    /// <param name="testPrint">How the page prints one page for this row.</param>
    /// <param name="save">How the page keeps this row's choice.</param>
    /// <param name="favoritesForPrinter">The Favorite Settings a chosen printer offers.</param>
    public ViewModel_SettingsPrintingRow(
        Model_PrintTypeDefinition printType,
        Model_PrintSetup setup,
        IReadOnlyList<string> printers,
        Func<ViewModel_SettingsPrintingRow, Task> testPrint,
        Func<ViewModel_SettingsPrintingRow, Task> save,
        Func<string, IReadOnlyList<Model_PrinterFavoriteSetting>> favoritesForPrinter
    )
    {
        ArgumentNullException.ThrowIfNull(printType);
        ArgumentNullException.ThrowIfNull(setup);

        _testPrint = testPrint ?? throw new ArgumentNullException(nameof(testPrint));
        _save = save ?? throw new ArgumentNullException(nameof(save));
        _favoritesForPrinter =
            favoritesForPrinter
            ?? throw new ArgumentNullException(nameof(favoritesForPrinter));

        PrintType = printType;
        Setup = setup;
        PrinterNames = printers ?? (string[])[];

        _isLoading = true;
        SelectedPrinter = setup.PrinterName;
        LoadFavoriteSettings(setup.PrinterName);
        _isLoading = false;
        _savedSetupSnapshot = CaptureSetupSnapshot();
    }

    /// <summary>The print type the row stands for.</summary>
    public Model_PrintTypeDefinition PrintType { get; }

    /// <summary>The saved setup, kept up to date as the row is edited.</summary>
    public Model_PrintSetup Setup { get; }

    /// <summary>The printers the row can choose from.</summary>
    public IReadOnlyList<string> PrinterNames { get; }

    /// <summary>The row's title.</summary>
    public string DisplayName => PrintType.DisplayName;

    /// <summary>The Favorite Settings offered by the chosen printer.</summary>
    [ObservableProperty]
    public partial IReadOnlyList<string> FavoriteSettingNames { get; set; } = (string[])[];

    /// <summary>The printer this print type goes to.</summary>
    [ObservableProperty]
    public partial string SelectedPrinter { get; set; } = string.Empty;

    /// <summary>The printer Favorite Setting this print type uses.</summary>
    [ObservableProperty]
    public partial string SelectedFavoriteSetting { get; set; } = string.Empty;

    /// <summary>Whether the Favorite Setting box can be used: a printer must be chosen first.</summary>
    public bool IsFavoriteEnabled => IsConfigured && FavoriteSettingNames.Count > 0;

    /// <summary>The chosen favorite's description, or the help text while the row is incomplete.</summary>
    public string DefaultsText
    {
        get
        {
            if (string.IsNullOrWhiteSpace(SelectedPrinter))
            {
                return "Choose a printer, then one of its Favorite Settings.";
            }

            var selected = _offeredFavorites.FirstOrDefault(item =>
                string.Equals(
                    item.Name,
                    Setup.FavoriteSettingName,
                    StringComparison.OrdinalIgnoreCase
                )
            );

            return string.IsNullOrWhiteSpace(selected?.Summary)
                ? $"Favorite Setting: {Setup.FavoriteSettingName}"
                : $"Favorite Setting: {Setup.FavoriteSettingName} · {selected.Summary}";
        }
    }

    /// <summary>True when the row holds a choice that has not yet been saved.</summary>
    public bool HasUnsavedChanges =>
        !string.Equals(_savedSetupSnapshot, CaptureSetupSnapshot(), StringComparison.Ordinal);

    /// <summary>True when the row names a printer and a Favorite Setting, which Save and Test print need.</summary>
    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(SelectedPrinter)
        && !string.IsNullOrWhiteSpace(SelectedFavoriteSetting);

    /// <summary>Records that the row's current choices have been saved.</summary>
    public void MarkSaved()
    {
        _savedSetupSnapshot = CaptureSetupSnapshot();
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnSelectedPrinterChanged(string value)
    {
        if (_isLoading)
        {
            return;
        }

        Setup.PrinterName = value ?? string.Empty;
        LoadFavoriteSettings(Setup.PrinterName);
        OnPropertyChanged(nameof(IsConfigured));
        OnPropertyChanged(nameof(IsFavoriteEnabled));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    partial void OnSelectedFavoriteSettingChanged(string value)
    {
        if (_isLoading)
        {
            return;
        }

        Setup.FavoriteSettingName = string.IsNullOrWhiteSpace(value)
            ? Model_PrinterFavoriteSetting.DefaultSettingName
            : value;
        OnPropertyChanged(nameof(DefaultsText));
        OnPropertyChanged(nameof(IsConfigured));
        OnPropertyChanged(nameof(HasUnsavedChanges));
    }

    private void LoadFavoriteSettings(string printerName)
    {
        IReadOnlyList<Model_PrinterFavoriteSetting> offered;

        try
        {
            offered = string.IsNullOrWhiteSpace(printerName)
                ? (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default]
                : _favoritesForPrinter(printerName.Trim());
        }
        catch (Exception)
        {
            offered = (Model_PrinterFavoriteSetting[])[Model_PrinterFavoriteSetting.Default];
        }

        _offeredFavorites = offered;

        FavoriteSettingNames = offered.Select(item => item.Name).ToList();

        var match = offered.FirstOrDefault(item =>
                string.Equals(
                    item.Name,
                    Setup.FavoriteSettingName,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            ?? offered.FirstOrDefault(item => item.IsDefault)
            ?? offered.FirstOrDefault();

        Setup.FavoriteSettingName =
            match?.Name ?? Model_PrinterFavoriteSetting.DefaultSettingName;
        SelectedFavoriteSetting =
            string.IsNullOrWhiteSpace(printerName)
                ? string.Empty
                : Setup.FavoriteSettingName;

        OnPropertyChanged(nameof(SelectedFavoriteSetting));
        OnPropertyChanged(nameof(IsFavoriteEnabled));
        OnPropertyChanged(nameof(DefaultsText));
        OnPropertyChanged(nameof(IsConfigured));
    }

    private string CaptureSetupSnapshot()
    {
        var copy = Setup.Clone();
        copy.SavedAt = null;
        return copy.ToJson();
    }

    /// <summary>Prints one page on this row's printer.</summary>
    /// <returns>A task that completes when the outcome has been reported.</returns>
    [RelayCommand]
    public Task TestPrintAsync() => _testPrint(this);

    /// <summary>Keeps this row's choice.</summary>
    /// <returns>A task that completes when the choice has been saved.</returns>
    [RelayCommand]
    public Task SaveAsync() => _save(this);
}