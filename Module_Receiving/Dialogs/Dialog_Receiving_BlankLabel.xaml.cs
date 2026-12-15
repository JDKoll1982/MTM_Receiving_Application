using System;
using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

/// <summary>
/// The window that collects the blank label type and count before the receipt's print path runs.
/// </summary>
public sealed partial class Dialog_Receiving_BlankLabel : ContentDialog
{
    public ViewModel_Receiving_BlankLabelDialog ViewModel { get; }

    public Dialog_Receiving_BlankLabel(ViewModel_Receiving_BlankLabelDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        IsPrimaryButtonEnabled = ViewModel.IsPrintEnabled;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel_Receiving_BlankLabelDialog.IsPrintEnabled))
        {
            IsPrimaryButtonEnabled = ViewModel.IsPrintEnabled;
        }
    }
}
