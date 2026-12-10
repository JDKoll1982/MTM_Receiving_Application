using System;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Views;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Opens the one print window. The window is its own surface, so nothing a print control needs — the
/// setup, the actions, the result — has to borrow space from the page that asked for the print.
/// </summary>
public class Service_SharedPrintWindowLauncher : IService_SharedPrintWindowLauncher
{
    /// <summary>
    /// The print window that is open right now, if any. It is static because every print control makes
    /// its own launcher, and the operator still only ever has one print window in front of them.
    /// </summary>
    private static View_Shared_PrintWindow? s_openWindow;

    /// <summary>The control the open window belongs to, so a second press for the same job only raises it.</summary>
    private static ViewModel_Shared_PrintControl? s_openControl;

    /// <summary>What the caller of the open window is waiting for.</summary>
    private static Task? s_openCompletion;

    /// <inheritdoc />
    public Task ShowAsync(ViewModel_Shared_PrintControl control)
    {
        ArgumentNullException.ThrowIfNull(control);

        // The same job pressed twice raises the window it already has rather than rebuilding it.
        if (
            s_openWindow is not null
            && s_openCompletion is not null
            && ReferenceEquals(s_openControl, control)
        )
        {
            s_openWindow.Activate();

            return s_openCompletion;
        }

        return ShowWindowAsync(ViewModel_Shared_PrintWindow.For(control));
    }

    /// <summary>
    /// Shows the window until the operator closes it. A test overrides this so the whole path can be
    /// driven without a window.
    /// </summary>
    /// <param name="viewModel">The print window's view model.</param>
    /// <returns>A task that completes when the window has gone.</returns>
    protected virtual Task ShowWindowAsync(ViewModel_Shared_PrintWindow viewModel)
    {
        // One print window at a time: a second job replaces the first rather than stacking on it, so the
        // operator never has to work out which of the two is the live one.
        s_openWindow?.Close();
        s_openWindow = null;
        s_openControl = null;
        s_openCompletion = null;

        var window = new View_Shared_PrintWindow(viewModel);
        s_openWindow = window;
        s_openControl = viewModel.PrintControl;
        s_openCompletion = viewModel.Completion;

        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(s_openWindow, window))
            {
                s_openWindow = null;
                s_openControl = null;
                s_openCompletion = null;
            }
        };

        window.Activate();
        CenterOnOwner(window);

        return viewModel.Completion;
    }

    private static void CenterOnOwner(Window window)
    {
        var owner = App.MainWindow?.AppWindow;

        if (owner is null)
        {
            window.CenterOnScreen();
            return;
        }

        var own = window.AppWindow;
        var ownerPosition = owner.Position;
        var ownerSize = owner.Size;

        own.Move(
            new Windows.Graphics.PointInt32(
                ownerPosition.X + Math.Max(0, (ownerSize.Width - own.Size.Width) / 2),
                ownerPosition.Y + Math.Max(0, (ownerSize.Height - own.Size.Height) / 2)
            )
        );
    }
}
