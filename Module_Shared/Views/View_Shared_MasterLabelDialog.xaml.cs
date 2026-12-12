using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views;

/// <summary>
/// The one shared master label dialog. It hosts the window and hands every decision to
/// <see cref="ViewModel_Shared_MasterLabelDialog"/>; this code-behind holds nothing but the
/// host methods. The dialog surface lives in a ContentTemplate whose x:Bind runs against the
/// view model assigned to <see cref="Content"/>.
/// </summary>
public sealed partial class View_Shared_MasterLabelDialog : DevWinUI.WindowedContentDialog
{
    public ViewModel_Shared_MasterLabelDialog ViewModel { get; }

    public View_Shared_MasterLabelDialog(ViewModel_Shared_MasterLabelDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        Content = viewModel;

        // The dialog owns its close button, so its label follows the view model: Cancel while
        // there is something to discard, Close once the labels are written.
        CloseButtonContent = ViewModel.CloseButtonText;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.GetWindowHandle = GetWindowHandle;
    }

    /// <summary>The window a print is parented to, or zero when there is no main window yet.</summary>
    private static IntPtr GetWindowHandle() =>
        App.MainWindow is { } owner ? WinRT.Interop.WindowNative.GetWindowHandle(owner) : IntPtr.Zero;

    public async Task InitializeAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath,
        Func<
            DateOnly,
            DateOnly,
            string?,
            Task<IReadOnlyList<Model_MasterLabelSourceRow>>
        >? historyLoader = null,
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null,
        Func<Task<IReadOnlySet<string>?>>? weldedPartsLoader = null
    )
    {
        await ViewModel.InitializeAsync(
            module,
            operatorEmployeeNumber,
            operatorName,
            rows,
            masterLabelPath,
            historyLoader,
            partSuggestionLoader,
            weldedPartsLoader
        );
    }

    public async Task ShowAsync(
        string module,
        int operatorEmployeeNumber,
        string operatorName,
        IReadOnlyList<Model_MasterLabelSourceRow> rows,
        string masterLabelPath,
        Func<
            DateOnly,
            DateOnly,
            string?,
            Task<IReadOnlyList<Model_MasterLabelSourceRow>>
        >? historyLoader = null,
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null,
        Func<Task<IReadOnlySet<string>?>>? weldedPartsLoader = null
    )
    {
        await InitializeAsync(
            module,
            operatorEmployeeNumber,
            operatorName,
            rows,
            masterLabelPath,
            historyLoader,
            partSuggestionLoader,
            weldedPartsLoader
        );
        await base.ShowAsync();
    }

    /// <summary>
    /// Keeps the search suggestions in step with the date range. The dialog's surface is a template, so
    /// the flyout is not a field here; the button that owns it hands it over when it is pressed, and the
    /// flyout's own close is what reloads the suggestions, however it was dismissed.
    /// </summary>
    private Flyout? _dateRangeFlyout;

    private void DateRangeButton_Click(object sender, RoutedEventArgs e) =>
        _dateRangeFlyout = (sender as Button)?.Flyout as Flyout;

    /// <summary>Closes the shared flyout once its apply action has run.</summary>
    private void DateRange_Applied(object? sender, EventArgs e)
    {
        _dateRangeFlyout?.Hide();
        _dateRangeFlyout = null;
    }

    /// <summary>
    /// Reloads the part suggestions for the range on screen, whether the operator applied it or dismissed
    /// the flyout after changing a date — the reload the old per-picker handler did.
    /// </summary>
    private async void DateRangeFlyout_Closed(object? sender, object e) =>
        await ViewModel.RefreshSuggestionsAsync();

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel_Shared_MasterLabelDialog.CloseButtonText))
        {
            CloseButtonContent = ViewModel.CloseButtonText;
        }
    }
}
