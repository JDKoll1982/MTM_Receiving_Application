using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Reconciliation.Models;
using MTM_Receiving_Application.Module_Reconciliation.ViewModels;
using WinRT.Interop;

namespace MTM_Receiving_Application.Module_Reconciliation.Views;

/// <summary>
/// The Needs Attention surface. It is a modal window rather than a dialog, so the
/// operator keeps the working page behind it and is never bounced out of the module
/// (FR-047, R-MVVM-07).
/// </summary>
/// <remarks>
/// Modality comes from a Win32 owner plus <c>EnableWindow</c> on that owner, the same
/// way the shared help window does it. Assigning <c>OverlappedPresenter.IsModal</c>
/// looks equivalent, but the platform requires an owner for that property and throws
/// when there is none - which is what terminated the process when this window was
/// first opened from the Needs Attention button.
/// </remarks>
public sealed partial class View_ReconciliationNeedsAttentionWindow : Window
{
    /// <summary>Win32 index that gives this window the application window as its owner.</summary>
    private const int OwnerWindowIndex = -8;

    private readonly Window? _owner;
    private readonly IntPtr _ownerHandle;

    /// <summary>The window's view model.</summary>
    public ViewModel_ReconciliationNeedsAttention ViewModel { get; }

    /// <summary>Creates the modal window over its resolved view model.</summary>
    /// <param name="owner">The window that should wait for this one to close.</param>
    public View_ReconciliationNeedsAttentionWindow(Window? owner = null)
    {
        ViewModel = App.GetService<ViewModel_ReconciliationNeedsAttention>();

        InitializeComponent();

        _owner = owner;

        this.SetWindowSize(720, 760);
        this.CenterOnScreen();

        if (owner is not null)
        {
            _ownerHandle = WindowNative.GetWindowHandle(owner);

            if (_ownerHandle != IntPtr.Zero)
            {
                SetWindowLongPtr(WindowNative.GetWindowHandle(this), OwnerWindowIndex, _ownerHandle);
                EnableWindow(_ownerHandle, false);
            }
        }

        Closed += OnClosed;
    }

    /// <summary>Fills the window with the working day's unresolved lines.</summary>
    /// <param name="findings">Every finding the day produced.</param>
    public void Initialize(IReadOnlyList<Model_ReconciliationFinding> findings) =>
        ViewModel.Load(findings);

    private void OnClosed(object sender, WindowEventArgs args)
    {
        _ = sender;
        _ = args;

        Closed -= OnClosed;

        if (_ownerHandle != IntPtr.Zero)
        {
            EnableWindow(_ownerHandle, true);
            _owner?.Activate();
        }
    }

    private void OnCloseClicked(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        Close();
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool EnableWindow(IntPtr windowHandle, bool enable);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)]
    private static extern IntPtr SetWindowLongPtr(
        IntPtr windowHandle,
        int index,
        IntPtr newValue
    );
}
