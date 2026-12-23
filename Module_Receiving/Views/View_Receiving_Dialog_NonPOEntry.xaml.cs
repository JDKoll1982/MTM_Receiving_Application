using System;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Views;

/// <summary>
/// Dialog shown before entering Review when guided Receiving is in Non-PO mode and no reference has
/// been chosen yet. What the dialog decides lives in
/// <see cref="ViewModel_Receiving_NonPOEntryDialog"/>; this view binds to it, keeps the dialog open
/// until its writes finish, and moves focus after a saved reference is removed.
/// </summary>
public sealed partial class View_Receiving_Dialog_NonPOEntry : ContentDialog
{
    private readonly IService_Help _helpService;

    public View_Receiving_Dialog_NonPOEntry(string? partId = null)
        : this(CreateViewModel(partId))
    {
    }

    public View_Receiving_Dialog_NonPOEntry(ViewModel_Receiving_NonPOEntryDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        _helpService = App.GetService<IService_Help>();

        ViewModel.Accepted += OnAccepted;
        ViewModel.RowRemoved += OnRowRemoved;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;

        IsPrimaryButtonEnabled = false;

        _ = ViewModel.InitializeAsync();
    }

    /// <summary>The dialog's behaviour and state.</summary>
    public ViewModel_Receiving_NonPOEntryDialog ViewModel { get; }

    /// <summary>The accepted reference, or null while the dialog is open or was cancelled.</summary>
    public string? Result => ViewModel.Result;

    private static ViewModel_Receiving_NonPOEntryDialog CreateViewModel(string? partId)
    {
        var currentUser = App
            .GetService<IService_UserSessionManager>()
            .CurrentSession?.User?.WindowsUsername;

        return new ViewModel_Receiving_NonPOEntryDialog(
            App.GetService<IService_MySQL_Receiving>(),
            App.GetService<IService_ErrorHandler>(),
            partId,
            currentUser
        );
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
            is nameof(ViewModel_Receiving_NonPOEntryDialog.IsConfirmEnabled)
                or nameof(ViewModel_Receiving_NonPOEntryDialog.IsOverwritePromptVisible)
        )
        {
            UpdatePrimaryButtonState();
        }
    }

    private void UpdatePrimaryButtonState()
    {
        IsPrimaryButtonEnabled =
            ViewModel.IsConfirmEnabled && !ViewModel.IsOverwritePromptVisible;
    }

    private void OnAccepted(object? sender, EventArgs e)
    {
        // The reference is accepted and the writes are done, so the dialog closes itself rather than
        // letting the primary click close it before the writes finish (FR-026).
        Hide();
    }

    private void OnSavedEntrySelected(object sender, SelectionChangedEventArgs e)
    {
        if (SavedEntriesList.SelectedItem is Model_ReceivingNonPOEntryRow row)
        {
            ViewModel.SelectedSavedEntry = row;
        }
    }

    private void OnDeleteEntryButtonLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is Button button)
        {
            ToolTipService.SetToolTip(
                button,
                _helpService.GetTooltip("Button.RemoveSavedNonPOEntry")
            );
        }
    }

    private void OnDeleteEntryClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Model_ReceivingNonPOEntryRow row })
        {
            ViewModel.RequestDeleteCommand.Execute(row);
        }
    }

    private void OnCancelDeleteEntryClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button { Tag: Model_ReceivingNonPOEntryRow row })
        {
            ViewModel.CancelDeleteCommand.Execute(row);
        }
    }

    private async void OnConfirmDeleteEntryClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: Model_ReceivingNonPOEntryRow row })
        {
            return;
        }

        try
        {
            await ViewModel.ConfirmDeleteCommand.ExecuteAsync(row);
        }
        catch (Exception ex)
        {
            await App
                .GetService<IService_ErrorHandler>()
                .LogErrorAsync(
                    "A saved non-PO reference could not be removed.",
                    Enum_ErrorSeverity.Error,
                    ex
                );
        }
    }

    private void OnOverwriteClick(object sender, RoutedEventArgs e)
    {
        _ = RunSafelyAsync(ViewModel.ConfirmOverwriteCommand.ExecuteAsync(null));
    }

    private void OnKeepExistingClick(object sender, RoutedEventArgs e)
    {
        ViewModel.KeepExistingDefaultCommand.Execute(null);
    }

    private async void OnConfirmClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        // The dialog stays open until every write succeeds: a failed write keeps the typed values
        // and the retry, and an inline overwrite prompt is answered inside the same dialog.
        args.Cancel = true;

        await RunSafelyAsync(ViewModel.ConfirmCommand.ExecuteAsync(null));
    }

    private async Task RunSafelyAsync(Task action)
    {
        try
        {
            await action;
        }
        catch (Exception ex)
        {
            await App
                .GetService<IService_ErrorHandler>()
                .LogErrorAsync(
                    "The non-PO reference dialog could not complete its write.",
                    Enum_ErrorSeverity.Error,
                    ex
                );
        }
    }

    private void OnRowRemoved(object? sender, EventArgs e)
    {
        if (SavedEntriesList.Items.Count == 0)
        {
            ReferenceTextBox.Focus(FocusState.Programmatic);
            return;
        }

        var nextIndex = Math.Clamp(
            ViewModel.LastRemovedRowIndex,
            0,
            SavedEntriesList.Items.Count - 1
        );

        SavedEntriesList.SelectedIndex = nextIndex;
        SavedEntriesList.UpdateLayout();

        var container = SavedEntriesList.ContainerFromIndex(nextIndex) as DependencyObject;
        var nextRowButton = FindRowButton(container);

        if (nextRowButton is not null)
        {
            nextRowButton.Focus(FocusState.Programmatic);
            return;
        }

        SavedEntriesList.Focus(FocusState.Programmatic);
    }

    private static Button? FindRowButton(DependencyObject? root)
    {
        if (root is null)
        {
            return null;
        }

        if (root is Button { Tag: Model_ReceivingNonPOEntryRow } button && button.Visibility == Visibility.Visible)
        {
            return button;
        }

        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var found = FindRowButton(VisualTreeHelper.GetChild(root, index));
            if (found is not null)
            {
                return found;
            }
        }

        return null;
    }
}
