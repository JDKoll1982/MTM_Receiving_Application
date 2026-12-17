using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one print control for labels already saved on a module's label data table, as the content of its own
/// window. It raises <see cref="CloseRequested"/> once the operator is done, and the window that hosts it
/// closes; the view model decides everything else.
/// </summary>
public sealed partial class View_Shared_PrintSavedLabelsPage : Page
{
    /// <summary>Creates the control's surface.</summary>
    /// <param name="viewModel">The control's view model.</param>
    public View_Shared_PrintSavedLabelsPage(ViewModel_Shared_PrintSavedLabels viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        DataContext = viewModel;
        InitializeComponent();

        // The Close button runs the view model's dismiss command, which completes its own task; watching
        // that task is what lets the window close, whichever way the view model was dismissed.
        _ = viewModel.Completion.ContinueWith(
            _ => DispatcherQueue.TryEnqueue(() => CloseRequested?.Invoke(this, EventArgs.Empty)),
            TaskScheduler.Default
        );
    }

    /// <summary>The control's view model.</summary>
    public ViewModel_Shared_PrintSavedLabels ViewModel { get; }

    /// <summary>Raised when the window that hosts this page should close.</summary>
    public event EventHandler? CloseRequested;

    /// <summary>
    /// Stops a press on the panel's header content from reaching the Expander's header toggle button, so
    /// clicking the title, the tick summary or the empty header does not expand or collapse the panel.
    /// </summary>
    /// <param name="sender">The header content grid.</param>
    /// <param name="args">The pointer press, marked handled.</param>
    private void OnGroupHeaderContentPointerPressed(object sender, PointerRoutedEventArgs args)
    {
        _ = sender;
        args.Handled = true;
    }
}
