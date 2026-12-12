using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one window for labels already saved on a module's label data table. It hosts
/// <see cref="View_Shared_PrintSavedLabelsPage"/> and closes when that surface says the operator is done, so
/// the footer's own Close button is the only one the window needs.
/// </summary>
/// <remarks>
/// A plain window rather than a content dialog: the list is long enough to want resizing, and the dialog
/// host that came before it put a second, larger Close button under the page beside the footer's.
/// </remarks>
public sealed class View_Shared_PrintSavedLabelsDialog : Window
{
    private readonly ViewModel_Shared_PrintSavedLabels _viewModel;
    private readonly View_Shared_PrintSavedLabelsPage _page;

    private TaskCompletionSource<bool>? _showCompletion;

    /// <summary>Creates the window for one module's saved rows.</summary>
    /// <param name="viewModel">The control's view model.</param>
    public View_Shared_PrintSavedLabelsDialog(ViewModel_Shared_PrintSavedLabels viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        _page = new View_Shared_PrintSavedLabelsPage(viewModel);
        _page.CloseRequested += OnCloseRequested;
        Content = _page;

        Title = "Print Saved Labels";
        this.ApplySharedIcon();
        WindowHelper_WindowSizeAndStartupLocation.SetWindowSize(this, 1180, 720);

        Closed += OnWindowClosed;
    }

    /// <summary>
    /// Reads the module's saved rows and shows them until the operator closes the window.
    /// </summary>
    /// <param name="moduleName">The module whose label data table is shown.</param>
    /// <param name="offersMiniLabel">True when the module has a miniature label to offer.</param>
    /// <param name="loadRows">Reads the rows the module has saved.</param>
    /// <param name="printRows">
    /// Prints the chosen rows on the normal label, or the miniature one. The handle it is given is this
    /// window's, so the preview it opens is modal over the rows rather than over the page behind them.
    /// </param>
    /// <param name="showLotCodeCards">
    /// Opens the module's lot code card window for the chosen rows, when the module offers one.
    /// </param>
    /// <param name="ownerWindowHandle">
    /// The window that opened the control. It takes no input until this one has been closed, which is what
    /// keeps the module's own buttons out of reach while a row is being ticked. A zero leaves the window
    /// modeless, which is what a caller with no window of its own gets.
    /// </param>
    /// <returns>A task that completes when the window has gone.</returns>
    public async Task ShowAsync(
        string moduleName,
        bool offersMiniLabel,
        Func<CancellationToken, Task<IReadOnlyList<Model_PrintSavedLabelRow>>> loadRows,
        Func<
            IReadOnlyList<Model_PrintSavedLabelRow>,
            bool,
            IntPtr,
            Task<Model_PrintJobResult>
        > printRows,
        Func<IReadOnlyList<Model_PrintSavedLabelRow>, Task>? showLotCodeCards = null,
        IntPtr ownerWindowHandle = default
    )
    {
        // A preview opened from here belongs to this window, not to the page underneath it, so the operator
        // cannot re-tick the rows or page away while the pages are being reviewed.
        _viewModel.OwnerWindowHandle = WindowNative.GetWindowHandle(this);

        await _viewModel.InitializeAsync(
            moduleName,
            offersMiniLabel,
            loadRows,
            printRows,
            showLotCodeCards
        );

        _showCompletion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

        this.MakeModal(ownerWindowHandle);

        Activate();

        await _showCompletion.Task;
    }

    private void OnCloseRequested(object? sender, EventArgs args) => Close();

    private void OnWindowClosed(object sender, WindowEventArgs args)
    {
        Closed -= OnWindowClosed;
        _page.CloseRequested -= OnCloseRequested;

        _showCompletion?.TrySetResult(true);
        _showCompletion = null;
    }
}
