using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Core.Views;

/// <summary>
/// The Printing page: what each print type prints on, and a test print that proves it (FR-041, FR-042,
/// FR-060). Everything it shows comes from the view model; this file only loads the page and opens help.
/// </summary>
public sealed partial class View_Settings_Printing : Page
{
    private readonly IService_Help _help;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the page.</summary>
    /// <param name="viewModel">The page's view model.</param>
    /// <param name="help">Where the printing topic is read from.</param>
    /// <param name="logger">Where a failed load is written.</param>
    public View_Settings_Printing(
        ViewModel_Settings_Printing viewModel,
        IService_Help help,
        IService_LoggingUtility logger
    )
    {
        InitializeComponent();

        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        _help = help ?? throw new ArgumentNullException(nameof(help));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));

        _ = LoadAsync();
        Unloaded += OnUnloaded;
    }

    /// <summary>The page's view model.</summary>
    public ViewModel_Settings_Printing ViewModel { get; }

    private async Task LoadAsync()
    {
        try
        {
            await ViewModel.LoadAsync();
        }
        catch (Exception exception)
        {
            _logger.LogError("The printing settings page could not be read.", exception, "Settings.Printing");
        }
    }

    private async void OnHelpClick(object sender, RoutedEventArgs e)
    {
        try
        {
            await _help.ShowHelpAsync("Printing.PrintControl");
        }
        catch (Exception exception)
        {
            _logger.LogWarning($"The printing help topic could not be shown: {exception.Message}", "Settings.Printing");
        }
    }

    private async void OnUnloaded(object sender, RoutedEventArgs e)
    {
        try
        {
            await ViewModel.SaveUnsavedAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The printing settings could not be saved while leaving the page: {exception.Message}",
                "Settings.Printing"
            );
        }
    }
}
