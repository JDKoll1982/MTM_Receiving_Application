using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The Stock &amp; Supply Transaction Sheet modal.</summary>
public sealed partial class Dialog_LabelPrinting_TransactionSheet : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_TransactionSheetDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_TransactionSheet(
        ViewModel_LabelPrinting_TransactionSheetDialog viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    private void ReceiptStartPicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetReceiptStart(e.NewDate);
        }
    }

    private void ReceiptEndPicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetReceiptEnd(e.NewDate);
        }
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
