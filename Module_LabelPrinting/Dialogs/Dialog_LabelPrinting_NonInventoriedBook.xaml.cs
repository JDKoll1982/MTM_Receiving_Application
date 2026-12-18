using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The Non-Inventoried Book modal.</summary>
public sealed partial class Dialog_LabelPrinting_NonInventoriedBook : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_NonInventoriedBookDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_NonInventoriedBook(
        ViewModel_LabelPrinting_NonInventoriedBookDialog viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        _ = sender;
        if (ViewModel.Validate() is false)
        {
            args.Cancel = true;
        }
    }
}
