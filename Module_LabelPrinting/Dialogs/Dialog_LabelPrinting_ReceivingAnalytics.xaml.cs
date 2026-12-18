using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The Receiving Analytics modal: dates, view mode, period, and categories.</summary>
public sealed partial class Dialog_LabelPrinting_ReceivingAnalytics : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_ReceivingAnalyticsDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_ReceivingAnalytics(
        ViewModel_LabelPrinting_ReceivingAnalyticsDialog viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    private void FromDatePicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetFromDate(e.NewDate);
        }
    }

    private void ToDatePicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetToDate(e.NewDate);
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
