using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Reporting.ViewModels;
using MTM_Receiving_Application.Module_Reporting.Views;

namespace MTM_Receiving_Application.Module_Reporting.Views;

public sealed partial class View_Reporting_Main : Page
{
    public ViewModel_Reporting_Main ViewModel { get; }

    public View_Reporting_Main()
    {
        ViewModel = App.GetService<ViewModel_Reporting_Main>();
        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.PreviewRequested += OnPreviewRequested;
        ViewModel.GetWindowHandle = GetMainWindowHandle;
        Unloaded += OnUnloaded;
    }

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    private async void OnPreviewRequested(object? sender, System.EventArgs e)
    {
        _ = sender;
        _ = e;

        if (App.MainWindow is not MainWindow mainWindow)
        {
            return;
        }

        var previewPage = App.GetService<View_Reporting_PreviewPage>();
        mainWindow.SetContentPage(previewPage, string.Empty);
        await System.Threading.Tasks.Task.CompletedTask;
    }

    /// <summary>
    /// Applies the selected quick range preset and leaves the flyout open, so the dates can be
    /// checked with "Check these dates" before the areas are read.
    /// </summary>
    private void QuickRangePreset_Click(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        if (sender is Microsoft.UI.Xaml.FrameworkElement { Tag: string preset })
        {
            ViewModel.SelectedDateRangePreset = preset;
        }
    }

    private void DateRangeFlyout_Applied(object? sender, EventArgs e)
    {
        DateRangeFlyout?.Hide();
    }

    private void OnUnloaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        ViewModel.PreviewRequested -= OnPreviewRequested;
        Unloaded -= OnUnloaded;
    }

    private async void OnHelpClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var helpService = App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_Help>();
        await helpService.ShowHelpAsync("Reporting.Main");
    }
}
