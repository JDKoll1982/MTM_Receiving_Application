using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Threading.Tasks;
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
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null
    )
    {
        await ViewModel.InitializeAsync(
            module,
            operatorEmployeeNumber,
            operatorName,
            rows,
            masterLabelPath,
            historyLoader,
            partSuggestionLoader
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
        Func<DateOnly, DateOnly, Task<IReadOnlyList<string>>>? partSuggestionLoader = null
    )
    {
        await InitializeAsync(
            module,
            operatorEmployeeNumber,
            operatorName,
            rows,
            masterLabelPath,
            historyLoader,
            partSuggestionLoader
        );
        await base.ShowAsync();
    }

    /// <summary>
    /// Keeps the search suggestions in step with the date range. Changing either picker is a user
    /// action, so this awaits the reload without touching a command.
    /// </summary>
    private async void DateRange_DateChanged(
        CalendarDatePicker sender,
        CalendarDatePickerDateChangedEventArgs args
    )
    {
        await ViewModel.RefreshSuggestionsAsync();
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel_Shared_MasterLabelDialog.CloseButtonText))
        {
            CloseButtonContent = ViewModel.CloseButtonText;
        }
    }
}
