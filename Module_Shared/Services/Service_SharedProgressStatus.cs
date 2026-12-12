using System;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Opens the shared status window for work that takes long enough to need explaining: preparing a print
/// preview, or sending a job to the spooler.
/// </summary>
public sealed class Service_SharedProgressStatus : IService_SharedProgressStatus
{
    /// <summary>Opens the status window centred on the window that asked for it.</summary>
    /// <param name="title">What the work is, in the operator's words.</param>
    /// <param name="ownerWindowHandle">The window to centre on, or zero to leave it to Windows.</param>
    /// <returns>The session; dispose it to close the window.</returns>
    public Task<ISharedProgressSession> ShowAsync(string title, IntPtr ownerWindowHandle)
    {
        var viewModel = new ViewModel_Shared_ProgressStatus { Title = title ?? string.Empty };
        var window = new View_Shared_ProgressStatusWindow(viewModel);

        window.Activate();
        CenterOnOwner(window, ownerWindowHandle);

        // Created here, on the caller's (interface) thread, so every worker's report is marshalled back
        // to the window's thread before the view model is touched.
        IProgress<Model_SharedProgressStatus> progress = new Progress<Model_SharedProgressStatus>(
            viewModel.Apply
        );

        return Task.FromResult<ISharedProgressSession>(
            new Model_SharedProgressSession(progress, window)
        );
    }

    /// <summary>
    /// Puts the status window in the middle of the window that asked for it, so it reads as part of that
    /// surface rather than opening wherever Windows last put a window of this size.
    /// </summary>
    private static void CenterOnOwner(Window window, IntPtr ownerHandle)
    {
        if (ownerHandle == IntPtr.Zero || !IsWindow(ownerHandle))
        {
            return;
        }

        if (!GetWindowRect(ownerHandle, out var ownerBounds))
        {
            return;
        }

        var windowHandle = WinRT.Interop.WindowNative.GetWindowHandle(window);

        if (!GetWindowRect(windowHandle, out var ownBounds))
        {
            return;
        }

        var width = ownBounds.Right - ownBounds.Left;
        var height = ownBounds.Bottom - ownBounds.Top;
        var left = ownerBounds.Left + ((ownerBounds.Right - ownerBounds.Left) - width) / 2;
        var top = ownerBounds.Top + ((ownerBounds.Bottom - ownerBounds.Top) - height) / 2;

        SetWindowPos(windowHandle, IntPtr.Zero, left, top, width, height, SetWindowPosNoSize);
    }

    private const uint SetWindowPosNoSize = 0x0001 | 0x0004; // SWP_NOSIZE | SWP_NOZORDER

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rectangle);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool SetWindowPos(
        IntPtr window,
        IntPtr insertAfter,
        int x,
        int y,
        int width,
        int height,
        uint flags
    );

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr window);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;

        public int Top;

        public int Right;

        public int Bottom;
    }
}
