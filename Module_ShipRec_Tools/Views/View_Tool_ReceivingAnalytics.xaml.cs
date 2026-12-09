using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Controls.Primitives;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Views;

/// <summary>
/// Receiving Analytics tool view: ERP Data is the page as it was, wrapped in a tab, App Data
/// is the module's own completed work, and Record Days ranks the busiest app-recorded days per
/// item type. All business logic lives in the ViewModels; this code-behind supplies the window a
/// print is parented to, closes the filter popover, hands the hosted view models to their controls,
/// and sets the DataContext.
/// </summary>
public sealed partial class View_Tool_ReceivingAnalytics : Page
{
    public ViewModel_Tool_ReceivingAnalytics ViewModel { get; }

    public View_Tool_ReceivingAnalytics(
        ViewModel_Tool_ReceivingAnalytics viewModel,
        ViewModel_Tool_ReceivingAnalyticsApp appViewModel,
        ViewModel_Tool_ReceivingAnalyticsTopDays topDaysViewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(appViewModel);
        ArgumentNullException.ThrowIfNull(topDaysViewModel);
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.GetWindowHandle = GetMainWindowHandle;
        AppDataHost.Content = new View_Tool_ReceivingAnalyticsApp(appViewModel);
        RecordDaysHost.Content = new View_Tool_ReceivingAnalyticsTopDays(topDaysViewModel);
        topDaysViewModel.ActivateView();
    }

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    private async void OnHelpClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var helpService = App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_Help>();
        await helpService.ShowHelpAsync("ShipRecTools.ReceivingAnalytics", XamlRoot);
    }

    /// <summary>
    /// Applies the popover filter selections: closes the flyout and re-runs the load.
    /// </summary>
    private void ApplyFiltersButton_Click(object sender, RoutedEventArgs e)
    {
        if (FiltersButton.Flyout is FlyoutBase flyout)
        {
            flyout.Hide();
        }

        ViewModel.LoadCommand.Execute(null);
    }

    // ------------------------------------------------------------------ date range flyout
    /// <summary>Executes the command attached to a flyout button's Tag, then closes the flyout.</summary>
    private void DateRangeFilter_Applied(object? sender, EventArgs e)
    {
        DateRangeFlyout?.Hide();
    }

    /// <summary>Applies a quick date-type preset (the list varies by view mode) and closes the flyout.</summary>
    private async void DateTypeActionButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string dateType })
        {
            await ViewModel.ApplyDateTypeAsync(dateType);
        }

        DateRangeFlyout?.Hide();
    }
}
