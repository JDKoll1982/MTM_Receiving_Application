using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Reconciliation.ViewModels;

namespace MTM_Receiving_Application.Module_Reconciliation.Views;

/// <summary>
/// The working page. The code-behind carries view-only work: it loads the opening
/// day, forwards the date picker's change, and opens the attention window. No
/// business rule lives here (R-MVVM-02).
/// </summary>
public sealed partial class View_ReconciliationMain : Page
{
    /// <summary>The page's view model.</summary>
    public ViewModel_ReconciliationMain ViewModel { get; }

    /// <summary>Creates the page over its resolved view model.</summary>
    public View_ReconciliationMain()
    {
        ViewModel = App.GetService<ViewModel_ReconciliationMain>();

        InitializeComponent();

        DataContext = ViewModel;
    }

    /// <summary>
    /// Subscribes while the page is on screen. A page that is navigated away from is
    /// unloaded first, so a stale page can never open a second attention window.
    /// </summary>
    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        ViewModel.NeedsAttentionRequested -= OnNeedsAttentionRequested;
    }

    /// <summary>
    /// Opens the attention window. A window that cannot be created is reported and
    /// logged instead of escaping the click handler: an unhandled exception there
    /// terminates the application.
    /// </summary>
    private void OnNeedsAttentionRequested(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;

        try
        {
            var window = new View_ReconciliationNeedsAttentionWindow(App.MainWindow);
            window.Initialize(ViewModel.GetUnresolvedFindings());
            window.Activate();
        }
        catch (Exception ex)
        {
            App.GetService<IService_ErrorHandler>()
                .HandleException(
                    ex,
                    Enum_ErrorSeverity.Error,
                    nameof(OnNeedsAttentionRequested),
                    nameof(View_ReconciliationMain)
                );
        }
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        ViewModel.NeedsAttentionRequested -= OnNeedsAttentionRequested;
        ViewModel.NeedsAttentionRequested += OnNeedsAttentionRequested;

        await ViewModel.LoadSelectedDateAsync();
    }

    private async void OnWorkingDayChanged(
        object sender,
        DatePickerValueChangedEventArgs e
    )
    {
        _ = sender;

        if (e.NewDate == default)
        {
            return;
        }

        // Setting Date from the view model's own SelectedDate raises this event too.
        // Without this guard that push re-enters the load and walks the day backwards.
        DateOnly selected = DateOnly.FromDateTime(e.NewDate.Date);

        if (selected == ViewModel.SelectedDate)
        {
            return;
        }

        await ViewModel.SelectDateAsync(selected);
    }

    private void OnSweepStartChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;

        if (e.NewDate == default)
        {
            return;
        }

        DateOnly start = DateOnly.FromDateTime(e.NewDate.Date);

        if (start != ViewModel.SweepStartDate)
        {
            ViewModel.SweepStartDate = start;
        }
    }

    private void OnSweepEndChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;

        if (e.NewDate == default)
        {
            return;
        }

        DateOnly end = DateOnly.FromDateTime(e.NewDate.Date);

        if (end != ViewModel.SweepEndDate)
        {
            ViewModel.SweepEndDate = end;
        }
    }

    private void OnPageKeyDown(object sender, Microsoft.UI.Xaml.Input.KeyRoutedEventArgs e)
    {
        _ = sender;

        switch (e.Key)
        {
            case Windows.System.VirtualKey.Enter when ViewModel.AcceptCommand.CanExecute(null):
                ViewModel.AcceptCommand.Execute(null);
                e.Handled = true;
                break;
            case Windows.System.VirtualKey.Escape when ViewModel.SkipCommand.CanExecute(null):
                ViewModel.SkipCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
