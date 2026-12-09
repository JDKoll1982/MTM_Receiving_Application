using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Reporting.ViewModels;

namespace MTM_Receiving_Application.Module_Reporting.Views;

public sealed partial class View_Reporting_PreviewPage : Page
{
    private readonly IService_HeaderBackNavigation _headerBackNavigation;

    public ViewModel_Reporting_Main ViewModel { get; }

    public View_Reporting_PreviewPage(
        ViewModel_Reporting_Main viewModel,
        IService_HeaderBackNavigation headerBackNavigation
    )
    {
        ViewModel = viewModel;
        _headerBackNavigation = headerBackNavigation;

        InitializeComponent();
        DataContext = ViewModel;
        ViewModel.GetWindowHandle = GetMainWindowHandle;

        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    private async void OnSaveReportPdfClick(object sender, RoutedEventArgs e)
    {        try
        {
            // The destination folder comes from Settings > Reporting, so one click saves the
            // report and opens the folder that contains it.
            await ViewModel.SaveReportPdfAsync();
        }
        catch (Exception ex)
        {
            await ViewModel.ReportPdfSaveFailureAsync(ex);
        }
    }

    private async void OnBackToSelectionClick(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        await NavigateBackToReportingAsync();
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        _headerBackNavigation.RegisterBackAction(
            NavigateBackToReportingAsync,
            "Back to Report Setup"
        );
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _headerBackNavigation.ClearBackAction();

        // No TabView teardown is needed here. The tabs are generated from the
        // ViewModel-owned IncludedPreviewModuleCards collection via TabItemsSource,
        // so there is no page-owned tab tree to clear, and the TabView is unloaded
        // with the page. Clearing TabItems here throws a COMException during
        // teardown when the TabView is bound to a TabItemsSource.
    }

    private Task NavigateBackToReportingAsync()
    {
        if (App.MainWindow is not MainWindow mainWindow)
        {
            return Task.CompletedTask;
        }

        var reportingMainPage = App.GetService<View_Reporting_Main>();
        mainWindow.SetContentPage(reportingMainPage, "End of Day Reports");

        return Task.CompletedTask;
    }
}
