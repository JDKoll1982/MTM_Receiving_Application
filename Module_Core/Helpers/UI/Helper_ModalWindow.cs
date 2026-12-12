using System;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_Core.Helpers.UI;

/// <summary>
/// Shows a WinUI 3 window the way a dialog behaves: it belongs to the window that opened it, and that
/// window takes no input until it has been answered.
/// </summary>
/// <remarks>
/// WinUI 3 windows have no <c>ShowDialog</c>, so modality is two Win32 facts: the owner is recorded as the
/// window's parent, which keeps the window in front of the owner and minimizes with it, and the owner is
/// disabled with <c>EnableWindow</c>, which is what stops the operator typing into the page behind. The
/// disable is counted per owner (see <see cref="Helper_ModalOwnerLock"/>), so a preview opened over the
/// saved-label window cannot switch the main window back on when it closes.
/// </remarks>
public static class Helper_ModalWindow
{
    /// <summary>
    /// The index of a top-level window's owner handle.
    /// </summary>
    private const int OwnerIndex = -8; // GWLP_HWNDPARENT

    /// <summary>
    /// Makes a window modal over the window that opened it.
    /// </summary>
    /// <param name="window">The window being shown, which closes the hold on its own close.</param>
    /// <param name="ownerHandle">
    /// The window that must stay out of use until this one has gone. A zero, or a handle that is no
    /// longer a window, leaves the window modeless rather than locking up a window nobody can reach.
    /// </param>
    /// <returns>The hold, already attached to the window's close, or <c>null</c> when the window stays modeless.</returns>
    /// <exception cref="ArgumentNullException">The window is missing.</exception>
    public static IDisposable? MakeModal(this Window window, IntPtr ownerHandle)
    {
        ArgumentNullException.ThrowIfNull(window);

        if (ownerHandle == IntPtr.Zero || !IsWindow(ownerHandle))
        {
            return null;
        }

        var handle = WindowNative.GetWindowHandle(window);

        if (handle != IntPtr.Zero)
        {
            SetOwner(handle, ownerHandle);
        }

        var hold = new Helper_ModalOwnerLock(ownerHandle, SetEnabled);

        window.Closed += (_, _) => hold.Dispose();

        return hold;
    }

    /// <summary>
    /// Records the owning window. A top-level window's "parent" index is its owner, which is what makes
    /// Windows keep the window above its owner and minimize both together.
    /// </summary>
    /// <param name="windowHandle">The window being shown.</param>
    /// <param name="ownerHandle">The window it belongs to.</param>
    private static void SetOwner(IntPtr windowHandle, IntPtr ownerHandle)
    {
        if (IntPtr.Size == 8)
        {
            SetWindowLongPtr64(windowHandle, OwnerIndex, ownerHandle);
            return;
        }

        SetWindowLong32(windowHandle, OwnerIndex, ownerHandle);
    }

    /// <summary>Switches a window's input on or off.</summary>
    /// <param name="handle">The window to switch.</param>
    /// <param name="enabled">True to allow input, false to refuse it.</param>
    private static void SetEnabled(IntPtr handle, bool enabled) =>
        EnableWindow(handle, enabled);

    /// <summary>
    /// The owner of a window that is still open. A handle to a window the operator has already closed is
    /// not a window, and disabling it would be a call that does nothing but suggest an owner was found.
    /// </summary>
    /// <param name="handle">The handle to test.</param>
    /// <returns>True when the handle still names a window.</returns>
    public static bool IsWindowOpen(IntPtr handle) => handle != IntPtr.Zero && IsWindow(handle);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnableWindow(IntPtr window, [MarshalAs(UnmanagedType.Bool)] bool enable);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(IntPtr window);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    private static extern IntPtr SetWindowLongPtr64(IntPtr window, int index, IntPtr value);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    private static extern int SetWindowLong32(IntPtr window, int index, IntPtr value);
}
