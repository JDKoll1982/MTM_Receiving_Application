using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The End of Day Report modal: date range and area selection.</summary>
public sealed partial class Dialog_LabelPrinting_EndOfDayReport : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_EndOfDayReportDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_EndOfDayReport(
        ViewModel_LabelPrinting_EndOfDayReportDialog viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    private void StartDatePicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetStartDate(e.NewDate);
        }
    }

    private void EndDatePicker_DateChanged(object sender, DatePickerValueChangedEventArgs e)
    {
        _ = sender;
        if (e.NewDate != default)
        {
            ViewModel.SetEndDate(e.NewDate);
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
