using System;
using System.ComponentModel;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

/// <summary>
/// The batch window: every editable field with its own toggle, the findings, the preview, and one
/// reviewed apply.
/// </summary>
/// <remarks>
/// The code-behind hosts the window and forwards one validation request on open and on every field
/// change. What a field means, and whether the batch may be applied, stays in the view model.
/// </remarks>
public sealed partial class Dialog_Receiving_BatchEdit : ContentDialog
{
    private bool _wasApplied;

    public ViewModel_Receiving_BatchEdit ViewModel { get; }

    public Dialog_Receiving_BatchEdit(ViewModel_Receiving_BatchEdit viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));

        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);

        Title = viewModel.TitleText;
        PrimaryButtonText = viewModel.ApplyToSkidsText;
        CloseButtonText = viewModel.CancelText;

        Opened += OnOpened;
        PrimaryButtonClick += OnPrimaryButtonClick;
        ViewModel.Fields.CollectionChanged += OnFieldsChanged;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        SyncApplyEnabled();

        foreach (var field in ViewModel.Fields)
        {
            field.PropertyChanged += OnFieldPropertyChanged;
        }
    }

    /// <summary>True when the operator applied the batch.</summary>
    public bool WasApplied => _wasApplied;

    /// <summary>
    /// A Block finding, or a batch with nothing to apply, disables Apply (FR-037). A Confirm finding
    /// leaves it enabled and gates the apply behind the acknowledgement the window shows.
    /// </summary>
    private void SyncApplyEnabled() => IsPrimaryButtonEnabled = ViewModel.CanApply;

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(ViewModel_Receiving_BatchEdit.CanApply))
        {
            SyncApplyEnabled();
        }
    }

    private async void OnOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        await ViewModel.ValidateAsync();
    }

    private async void OnPrimaryButtonClick(
        ContentDialog sender,
        ContentDialogButtonClickEventArgs args
    )
    {
        var deferral = args.GetDeferral();
        args.Cancel = true;

        try
        {
            var result = await ViewModel.ApplyAsync();

            if (!result.HasChanges)
            {
                return;
            }

            _wasApplied = true;
            args.Cancel = false;
        }
        finally
        {
            deferral.Complete();
        }
    }

    private void OnFieldsChanged(
        object? sender,
        System.Collections.Specialized.NotifyCollectionChangedEventArgs e
    )
    {
        if (e.NewItems is null)
        {
            return;
        }

        foreach (Model_ReceivingBatchEditField field in e.NewItems)
        {
            field.PropertyChanged += OnFieldPropertyChanged;
        }
    }

    private async void OnFieldPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
                is nameof(Model_ReceivingBatchEditField.IsOverridden)
                    or nameof(Model_ReceivingBatchEditField.NewValueText)
                    or nameof(Model_ReceivingBatchEditField.Operation)
        )
        {
            await ViewModel.ValidateAsync();
        }
    }

    private void AcknowledgementBox_Checked(object sender, Microsoft.UI.Xaml.RoutedEventArgs e) =>
        ViewModel.Acknowledge();
}
