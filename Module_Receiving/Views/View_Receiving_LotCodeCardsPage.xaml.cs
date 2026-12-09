using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Views;

/// <summary>
/// The lot code card window's content: the lots behind the ticked labels, their sheet counts, the report's
/// dates and the two actions. It raises <see cref="CloseRequested"/> when the operator is done.
/// </summary>
public sealed partial class View_Receiving_LotCodeCardsPage : Page
{
    private Flyout? _dateRangeFlyout;

    /// <summary>Creates the page for one run.</summary>
    /// <param name="viewModel">The window's view model.</param>
    public View_Receiving_LotCodeCardsPage(ViewModel_Receiving_LotCodeCards viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        // The Close button runs the view model's close command, which completes its own task; watching that
        // task is what lets the window close, whichever way the view model was dismissed.
        _ = viewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(() => CloseRequested?.Invoke(this, EventArgs.Empty)),
            TaskScheduler.Default
        );
    }

    /// <summary>The window's view model.</summary>
    public ViewModel_Receiving_LotCodeCards ViewModel { get; }

    /// <summary>Raised when the window that hosts this page should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Remembers the date flyout the button owns. The page is a template-free surface, but keeping the same
    /// capture is what closes the flyout once its apply action has run.
    /// </summary>
    private void OnDateRangeClick(object sender, RoutedEventArgs args) =>
        _dateRangeFlyout = (sender as Button)?.Flyout as Flyout;

    /// <summary>Closes the shared flyout once its apply action has run, which it does not do itself.</summary>
    private void OnDateRangeApplied(object? sender, EventArgs args)
    {
        _dateRangeFlyout?.Hide();
        _dateRangeFlyout = null;
    }
}
