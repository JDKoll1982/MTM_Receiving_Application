using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The Delivery Schedule modal: the full tool filter set.</summary>
public sealed partial class Dialog_LabelPrinting_DeliverySchedule : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_DeliveryScheduleDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_DeliverySchedule(
        ViewModel_LabelPrinting_DeliveryScheduleDialog viewModel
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
