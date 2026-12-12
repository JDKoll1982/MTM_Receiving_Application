using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Volvo.ViewModels;

namespace MTM_Receiving_Application.Module_Volvo.Views;

/// <summary>
/// Page for viewing and managing Volvo shipment history
/// </summary>
public sealed partial class View_Volvo_History : Page
{
    public ViewModel_Volvo_History ViewModel { get; }

    public View_Volvo_History()
    {
        ViewModel = App.GetService<ViewModel_Volvo_History>();
        InitializeComponent();
    }

    private void DateRangeFilter_Applied(object? sender, System.EventArgs e)
    {
        DateRangeFlyout?.Hide();
    }

    private async void OnHelpClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var helpService = App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_Help>();
        await helpService.ShowHelpAsync("Volvo.History");
    }

    private async void OnPageLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        // Load recent shipments on page load (last 30 days)
        await ViewModel.LoadRecentShipmentsCommand.ExecuteAsync(null);
    }
}
