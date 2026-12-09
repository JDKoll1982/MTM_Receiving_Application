using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Dialogs;

/// <summary>
/// Confirms the generated dunnage book and prints it through the one preview. The dialog shows no page of
/// its own any more: the book is reviewed where it is printed (FR-002, FR-003, FR-014).
/// </summary>
public sealed partial class Dialog_DunnageBookPreview : ContentDialog
{
    /// <summary>The dialog's view model.</summary>
    public ViewModel_Dialog_DunnageBookPreview ViewModel { get; }

    /// <summary>Creates the dialog.</summary>
    /// <param name="viewModel">The view model holding the generated book.</param>
    public Dialog_DunnageBookPreview(ViewModel_Dialog_DunnageBookPreview viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        ViewModel.GetWindowHandle = GetHostWindowHandle;
    }

    /// <summary>The window this dialog is shown over, which parents the preview.</summary>
    private IntPtr GetHostWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;
}
