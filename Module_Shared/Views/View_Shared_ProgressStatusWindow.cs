using System;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The window that hosts the shared status surface while work runs. It is small and has no buttons: the
/// service that opened it closes it when the work it was explaining has finished or the next surface has
/// opened.
/// </summary>
public sealed class View_Shared_ProgressStatusWindow : Window
{
    /// <summary>Creates the window around one status view model.</summary>
    /// <param name="viewModel">The status to show.</param>
    public View_Shared_ProgressStatusWindow(ViewModel_Shared_ProgressStatus viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        Title = "Working…";
        Content = new View_Shared_ProgressStatusPage(viewModel);
        this.ApplySharedIcon();
        WindowHelper_WindowSizeAndStartupLocation.SetWindowSize(this, 520, 240);
    }
}
