using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Enums;

namespace MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

/// <summary>
/// The page that shows the setup this print type will use, and the one answer to a saved setup that no
/// longer applies to its printer: take this machine's printer defaults.
/// </summary>
public sealed partial class ViewModel_Shared_PrintWindowPageSettings
    : ViewModel_Shared_PrintWindowPage
{
    /// <summary>Creates the settings page for one surface's print control.</summary>
    /// <param name="printControl">The control whose print type the setup belongs to.</param>
    public ViewModel_Shared_PrintWindowPageSettings(ViewModel_Shared_PrintControl printControl)
        : base(printControl, Enum_PrintWindowPage.Settings) { }

    /// <inheritdoc />
    public override string Headline => "Print settings";

    /// <inheritdoc />
    public override string SummaryText => PrintControl.PrintType.DisplayName;

    /// <inheritdoc />
    public override string GuidanceText =>
        "The setup is kept per print type and per operator, so another person's choices stay their own. "
        + "It is changed here, or in the preview while a job is being sent.";

    /// <summary>The setup page owns no job, so the window's footer offers nothing to print from it.</summary>
    public override bool OffersPrimaryPrint => false;

    /// <summary>True while the saved setup is being read.</summary>
    [ObservableProperty]
    private bool _isLoading;

    /// <summary>The printer the setup names, or the machine's usual one when nothing is saved.</summary>
    [ObservableProperty]
    private string _printerText = "Reading the saved setup…";

    /// <summary>The paper, orientation and copies the setup names.</summary>
    [ObservableProperty]
    private string _setupText = string.Empty;

    /// <summary>True when this operator has saved a setup for this print type.</summary>
    [ObservableProperty]
    private bool _hasStoredSetup;

    /// <summary>The line that says whether the setup was chosen or is the print type's own default.</summary>
    public string StoredSetupText => HasStoredSetup ? "Saved for you" : "Nothing saved yet";

    /// <summary>False while the setup is being read, so the defaults cannot be taken twice at once.</summary>
    public bool CanUseDefaults => !IsLoading;

    partial void OnIsLoadingChanged(bool value) => OnPropertyChanged(nameof(CanUseDefaults));

    /// <summary>Reads the saved setup so the page can show it back.</summary>
    /// <returns>A task that completes when the setup has been read.</returns>
    public async Task LoadAsync()
    {
        IsLoading = true;

        try
        {
            var setup = await PrintControl.ReadSetupAsync();

            PrinterText =
                setup is null || string.IsNullOrWhiteSpace(setup.PrinterName)
                    ? "This machine's usual printer"
                    : setup.PrinterName;
            SetupText = setup?.Describe() ?? "Uses print type defaults";
            HasStoredSetup = setup?.HasStoredSetup == true;
            OnPropertyChanged(nameof(StoredSetupText));
        }
        finally
        {
            IsLoading = false;
        }
    }

    /// <summary>Keeps this machine's printer defaults and shows the setup that is left.</summary>
    /// <returns>A task that completes when the defaults have been kept and read back.</returns>
    [RelayCommand]
    private async Task ResetToPrinterDefaultsAsync()
    {
        await PrintControl.UsePrinterDefaultsAsync();
        await LoadAsync();
    }
}
