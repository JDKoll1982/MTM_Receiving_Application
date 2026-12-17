using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

/// <summary>
/// The Mini Part Labels window: it hosts <see cref="View_Dunnage_MiniPartLabelsPage"/> and closes when that
/// surface says the operator is done.
/// </summary>
public sealed class View_Dunnage_MiniPartLabelsWindow : Window
{
    private readonly ViewModel_Dunnage_MiniPartLabels _viewModel;
    private readonly View_Dunnage_MiniPartLabelsPage _page;

    private TaskCompletionSource<bool>? _showCompletion;

    /// <summary>Creates the window for one showing.</summary>
    /// <param name="viewModel">The window's view model.</param>
    public View_Dunnage_MiniPartLabelsWindow(ViewModel_Dunnage_MiniPartLabels viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        _viewModel = viewModel;
        _page = new View_Dunnage_MiniPartLabelsPage(viewModel);
        _page.CloseRequested += OnCloseRequested;
        Content = _page;

        Title = "Mini Part Labels";
        this.ApplySharedIcon();
        WindowHelper_WindowSizeAndStartupLocation.SetWindowSize(this, 1180, 860);

        Closed += OnWindowClosed;
    }

    /// <summary>Reads the lines and shows the window until the operator closes it.</summary>
    /// <param name="ownerWindowHandle">
    /// The window that opened this one. It takes no input while this window is open; a zero leaves the
    /// window modeless.
    /// </param>
    /// <returns>A task that completes when the window has gone.</returns>
    public async Task ShowAsync(IntPtr ownerWindowHandle)
    {
        // A preview opened from here belongs to this window, not to the page underneath it.
        _viewModel.OwnerWindowHandle = WindowNative.GetWindowHandle(this);

        await _viewModel.InitializeAsync();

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
