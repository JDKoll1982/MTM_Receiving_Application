using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Views;

/// <summary>
/// Delivery Schedule tool view. All business logic lives in the ViewModel;
/// this code-behind supplies the window a print is parented to, closes the filter popover, and sets
/// the DataContext.
/// </summary>
public sealed partial class View_Tool_DeliverySchedule : Page
{
    public ViewModel_Tool_DeliverySchedule ViewModel { get; }

    public View_Tool_DeliverySchedule(ViewModel_Tool_DeliverySchedule viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.GetWindowHandle = GetMainWindowHandle;
    }

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    private async void OnHelpClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var helpService = App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_Help>();
        await helpService.ShowHelpAsync("ShipRecTools.DeliverySchedule", XamlRoot);
    }

    /// <summary>
    /// Applies the popover filter selections: closes the flyout and re-runs the search.
    /// </summary>
    private void ApplyFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        if (FiltersButton.Flyout is FlyoutBase flyout)
        {
            flyout.Hide();
        }

        ViewModel.SearchCommand.Execute(null);
    }

    // ------------------------------------------------------------------ date range flyout
    /// <summary>Executes the command attached to a flyout button's Tag, then closes the flyout.</summary>
    private void DateRangeFilter_Applied(object? sender, EventArgs e)
    {
        DateRangeFlyout?.Hide();
    }
}
