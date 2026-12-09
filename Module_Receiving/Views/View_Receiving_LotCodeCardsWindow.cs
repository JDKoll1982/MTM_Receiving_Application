using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Views;

/// <summary>
/// The lot code card window: it hosts <see cref="View_Receiving_LotCodeCardsPage"/> and closes when that
/// surface says the operator is done, so the footer's own Close button is the only one it needs.
/// </summary>
public sealed class View_Receiving_LotCodeCardsWindow : Window
{
    private readonly ViewModel_Receiving_LotCodeCards _viewModel;
    private readonly View_Receiving_LotCodeCardsPage _page;

    private TaskCompletionSource<bool>? _showCompletion;

    /// <summary>Creates the window for one run.</summary>
    /// <param name="viewModel">The window's view model.</param>
    public View_Receiving_LotCodeCardsWindow(ViewModel_Receiving_LotCodeCards viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        _page = new View_Receiving_LotCodeCardsPage(viewModel);
        _page.CloseRequested += OnCloseRequested;
        Content = _page;

        Title = ViewModel_Receiving_LotCodeCards.WindowTitle;
        this.ApplySharedIcon();
        WindowHelper_WindowSizeAndStartupLocation.SetWindowSize(this, 1000, 700);

        Closed += OnWindowClosed;
    }

    /// <summary>
    /// Fills the window from the labels the operator ticked and shows it until they close it.
    /// </summary>
    /// <param name="loads">The rows whose labels were ticked.</param>
    /// <param name="ownerHandle">The window the jobs this window sends are centred on.</param>
    /// <param name="enabledLotMarkingParts">
    /// The part numbers that still receive a lot code, or <c>null</c> when that list is unknown.
    /// </param>
    /// <returns>A task that completes when the window has gone.</returns>
    public async Task ShowAsync(
        IReadOnlyList<Model_ReceivingLoad> loads,
        IntPtr ownerHandle,
        IReadOnlySet<string>? enabledLotMarkingParts = null
    )
    {
        _viewModel.OwnerWindowHandle = ownerHandle;
        _viewModel.Initialize(loads, enabledLotMarkingParts);

        _showCompletion = new TaskCompletionSource<bool>(
            TaskCreationOptions.RunContinuationsAsynchronously
        );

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
