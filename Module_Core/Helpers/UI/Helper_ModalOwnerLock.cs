using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Core.Helpers.UI;

/// <summary>
/// Keeps a window switched off while another window is being answered, and switches it back on when the
/// last of those windows has gone.
/// </summary>
/// <remarks>
/// <para>
/// A WinUI 3 <see cref="Microsoft.UI.Xaml.Window"/> has no modal flag, so modality is a Win32 decision:
/// the owner is disabled with <c>EnableWindow</c>, which is what stops the operator typing into it while a
/// preview or a list of saved labels is open in front of it.
/// </para>
/// <para>
/// The holds are counted per owner. A preview opened from the saved-label window sits over the same main
/// window that the saved-label window has already switched off, so a plain disable/enable pair would let
/// the main window come back to life when the preview closes while the saved-label window is still open.
/// Only the last release switches the owner back on.
/// </para>
/// </remarks>
public sealed partial class Helper_ModalOwnerLock : IDisposable
{
    private static readonly Dictionary<IntPtr, int> s_holds = [];

    private static readonly object s_gate = new();

    private readonly IntPtr _ownerHandle;
    private readonly Action<IntPtr, bool> _setEnabled;
    private bool _released;

    /// <summary>
    /// Switches the owner off and returns the hold that switches it back on.
    /// </summary>
    /// <param name="ownerHandle">The window to switch off; <see cref="IntPtr.Zero"/> does nothing.</param>
    /// <param name="setEnabled">
    /// How the switch is performed, given the handle and whether input is allowed. The Win32 call in
    /// production; a recorded fake in a test.
    /// </param>
    /// <exception cref="ArgumentNullException">The switch is missing.</exception>
    public Helper_ModalOwnerLock(IntPtr ownerHandle, Action<IntPtr, bool> setEnabled)
    {
        ArgumentNullException.ThrowIfNull(setEnabled);

        _ownerHandle = ownerHandle;
        _setEnabled = setEnabled;

        Acquire();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        Release();
    }

    private void Acquire()
    {
        if (_ownerHandle == IntPtr.Zero)
        {
            return;
        }

        bool switchOff;

        lock (s_gate)
        {
            s_holds.TryGetValue(_ownerHandle, out var holds);
            holds++;
            s_holds[_ownerHandle] = holds;
            switchOff = holds == 1;
        }

        if (switchOff)
        {
            _setEnabled(_ownerHandle, false);
        }
    }

    private void Release()
    {
        if (_ownerHandle == IntPtr.Zero)
        {
            return;
        }

        bool switchOn;

        lock (s_gate)
        {
            if (!s_holds.TryGetValue(_ownerHandle, out var holds))
            {
                return;
            }

            holds--;

            if (holds <= 0)
            {
                s_holds.Remove(_ownerHandle);
            }
            else
            {
                s_holds[_ownerHandle] = holds;
            }

            switchOn = holds <= 0;
        }

        if (switchOn)
        {
            _setEnabled(_ownerHandle, true);
        }
    }
}

