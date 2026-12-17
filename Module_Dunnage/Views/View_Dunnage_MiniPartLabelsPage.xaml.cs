using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

/// <summary>
/// The Mini Part Labels window's content: the lines, their cut label and sheet counts, the history switch
/// and search, and the print action. It raises <see cref="CloseRequested"/> when the operator is done.
/// </summary>
public sealed partial class View_Dunnage_MiniPartLabelsPage : Page
{
    private Flyout? _dateRangeFlyout;

    /// <summary>Creates the page for one showing.</summary>
    /// <param name="viewModel">The window's view model.</param>
    public View_Dunnage_MiniPartLabelsPage(ViewModel_Dunnage_MiniPartLabels viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        _ = viewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(() => CloseRequested?.Invoke(this, EventArgs.Empty)),
            TaskScheduler.Default
        );
    }

    /// <summary>The window's view model.</summary>
    public ViewModel_Dunnage_MiniPartLabels ViewModel { get; }

    /// <summary>Raised when the window that hosts this page should close.</summary>
    public event EventHandler? CloseRequested;

    private void OnDateRangeClick(object sender, RoutedEventArgs args) =>
        _dateRangeFlyout = (sender as Button)?.Flyout as Flyout;

    private void OnDateRangeApplied(object? sender, EventArgs args)
    {
        _dateRangeFlyout?.Hide();
        _dateRangeFlyout = null;
    }
}
