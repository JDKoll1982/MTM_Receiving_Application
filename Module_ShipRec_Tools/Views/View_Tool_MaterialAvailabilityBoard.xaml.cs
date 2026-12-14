using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Core.Dialogs;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_ShipRec_Tools.Dialogs;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Views;

/// <summary>
/// Read-only card-based material availability board view.
/// </summary>
public sealed partial class View_Tool_MaterialAvailabilityBoard : Page
{
    public ViewModel_Tool_MaterialAvailabilityBoard ViewModel { get; }

    public View_Tool_MaterialAvailabilityBoard(ViewModel_Tool_MaterialAvailabilityBoard viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        DataContext = ViewModel;
        InitializeComponent();

        ViewModel.ShowFuzzyPickerAsync = ShowFuzzyPickerDialogAsync;
        ViewModel.GetWindowHandle = GetMainWindowHandle;
        ViewModel.SelectPrintModeAsync = SelectPrintModeAsync;
        ViewModel.ShowIncomingMaterialDetailsAsync = ShowIncomingDetailsDialogAsync;
        ViewModel.ShowWorkOrderDetailsDialogAsync = ShowWorkOrderDetailsDialogAsync;

        Loaded += View_Tool_MaterialAvailabilityBoard_Loaded;
    }

    private void View_Tool_MaterialAvailabilityBoard_Loaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;

        ViewModel.EnsureReceiptDateRangeDefault();
    }

    /// <summary>The application window a print is parented to.</summary>
    private static IntPtr GetMainWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    private async void OnHelpClick(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        var helpService = App.GetService<MTM_Receiving_Application.Module_Core.Contracts.Services.IService_Help>();
        await helpService.ShowHelpAsync("ShipRecTools.MaterialAvailabilityBoard", XamlRoot);
    }

    private async Task<bool?> SelectPrintModeAsync()
    {
        var dialog = new ContentDialog
        {
            XamlRoot = XamlRoot,
            Title = "Print Stock & Supply",
            Content =
                "Choose Full Summary to print the board, or Transaction Sheet to print a handwritten move sheet for the current location.",
            PrimaryButtonText = "Full Summary",
            SecondaryButtonText = "Transaction Sheet",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
        };

        MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
            dialog,
            XamlRoot
        );

        var result = await dialog.ShowAsync();
        return result switch
        {
            ContentDialogResult.Primary => false,
            ContentDialogResult.Secondary => true,
            _ => null,
        };
    }

    private async Task<Model_FuzzySearchResult?> ShowFuzzyPickerDialogAsync(
        IReadOnlyList<Model_FuzzySearchResult> candidates,
        string title
    )
    {
        var dialog = new Dialog_FuzzySearchPicker(
            candidates,
            title,
            subtitle: $"{candidates.Count} possible matches — select the correct one."
        )
        {
            XamlRoot = XamlRoot,
        };

        var result = await dialog.ShowAsync();
        return result == ContentDialogResult.Primary ? dialog.SelectedResult : null;
    }

    private async void SearchBox_LostFocus(object sender, RoutedEventArgs e)
    {
        await ApplySearchFormattingAsync();
    }

    private async void SearchBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;

        // Format first so the search carries the same canonical value the Scanner box would.
        await ApplySearchFormattingAsync();

        if (ViewModel.SearchCommand.CanExecute(null))
        {
            ViewModel.SearchCommand.Execute(null);
        }
    }

    /// <summary>
    /// Replaces the search box text with the formatted value the ViewModel resolves, so a typed
    /// "va001" shows as "V-A0-01" and a short part number shows its padded form.
    /// </summary>
    private async Task ApplySearchFormattingAsync()
    {
        if (SearchBox is null)
        {
            return;
        }

        var formatted = await ViewModel.FormatSearchTermAsync(SearchBox.Text ?? string.Empty);
        if (string.IsNullOrWhiteSpace(formatted))
        {
            return;
        }

        SearchBox.Text = formatted;
        ViewModel.SearchTerm = formatted;
    }

    private void ClearButton_Click(object sender, RoutedEventArgs e)
    {
        if (ViewModel.ClearCommand.CanExecute(null))
        {
            ViewModel.ClearCommand.Execute(null);
        }

        SearchBox.DispatcherQueue?.TryEnqueue(() => SearchBox.Focus(FocusState.Programmatic));
    }

    private void ReceiptDateRange_Applied(object? sender, EventArgs e)
    {
        ReceiptDateRangeFlyout?.Hide();
    }

    /// <summary>Formats a Start/Stop range box with the shared warehouse-location rule.</summary>
    private void RangeBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (sender is TextBox box)
        {
            ApplyRangeFormatting(box);
        }
    }

    /// <summary>Enter in either range box formats both bounds, then loads the range.</summary>
    private void RangeBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != Windows.System.VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        ApplyRangeFormatting(RangeStartBox);
        ApplyRangeFormatting(RangeStopBox);

        if (ViewModel.LoadLocationRangeCommand.CanExecute(null))
        {
            ViewModel.LoadLocationRangeCommand.Execute(null);
        }
    }

    private void ApplyRangeFormatting(TextBox box)
    {
        if (box is null)
        {
            return;
        }

        var formatted = ViewModel.FormatLocation(box.Text ?? string.Empty);
        if (string.IsNullOrWhiteSpace(formatted))
        {
            return;
        }

        box.Text = formatted;

        if (ReferenceEquals(box, RangeStartBox))
        {
            ViewModel.RangeStartLocation = formatted;
        }
        else if (ReferenceEquals(box, RangeStopBox))
        {
            ViewModel.RangeStopLocation = formatted;
        }
    }

    private async void IncomingDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: Model_Tool_MaterialAvailabilityCard card })
        {
            return;
        }

        if (ViewModel.ShowIncomingDetailsCommand.CanExecute(card))
        {
            await ViewModel.ShowIncomingDetailsCommand.ExecuteAsync(card);
        }
    }

    private async void WorkOrderDetailsButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement { Tag: Model_Tool_MaterialAvailabilityCard card })
        {
            return;
        }

        if (ViewModel.ShowWorkOrderDetailsCommand.CanExecute(card))
        {
            await ViewModel.ShowWorkOrderDetailsCommand.ExecuteAsync(card);
        }
    }

    private async Task ShowIncomingDetailsDialogAsync(
        ViewModel_Dialog_MaterialAvailabilityIncomingDetails dialogViewModel
    )
    {
        var dialog = new Dialog_MaterialAvailabilityIncomingDetails(dialogViewModel)
        {
            XamlRoot = XamlRoot,
        };

        await dialog.ShowAsync();
    }

    private async Task ShowWorkOrderDetailsDialogAsync(
        ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails dialogViewModel
    )
    {
        var dialog = new Dialog_MaterialAvailabilityWorkOrderDetails(dialogViewModel)
        {
            XamlRoot = XamlRoot,
        };

        await dialog.ShowAsync();
    }
}

