using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

using Windows.System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The MTM Home Location Label page. The code-behind only forwards autosuggest, focus and Enter
/// gestures; validation, the generated-label table and printing are the view model's.
/// </summary>
public sealed partial class View_LabelPrinting_HomeLocation : UserControl
{
    /// <summary>The page's view model.</summary>
    public ViewModel_LabelPrinting_HomeLocation ViewModel { get; }

    /// <summary>Creates the home location label page and hosts the Die Location tab.</summary>
    /// <param name="viewModel">The page's view model.</param>
    /// <param name="dieLocationView">The Die Location tab content.</param>
    public View_LabelPrinting_HomeLocation(
        ViewModel_LabelPrinting_HomeLocation viewModel,
        View_LabelPrinting_DieLocation dieLocationView
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(dieLocationView);

        ViewModel = viewModel;
        InitializeComponent();
        DieLocationHost.Content = dieLocationView;
        ViewModel.GetWindowHandle = GetOwnerWindowHandle;
    }

    /// <summary>Selects the Home Location or Die Location tab.</summary>
    /// <param name="tab">The tab to show.</param>
    public void SelectTab(Enum_PrintLabels_LocationTab tab)
    {
        if (LocationTabView is null)
        {
            return;
        }

        LocationTabView.SelectedIndex =
            tab == Enum_PrintLabels_LocationTab.DieLocation ? 1 : 0;
    }

    private static IntPtr GetOwnerWindowHandle() =>
        App.MainWindow is { } owner
            ? WinRT.Interop.WindowNative.GetWindowHandle(owner)
            : IntPtr.Zero;

    private async void PartNumberBox_TextChanged(
        AutoSuggestBox sender,
        AutoSuggestBoxTextChangedEventArgs args
    )
    {
        if (args.Reason != AutoSuggestionBoxTextChangeReason.UserInput)
        {
            return;
        }

        await ViewModel.UpdateSuggestionsAsync(sender.Text);
    }

    private void PartNumberBox_SuggestionChosen(
        AutoSuggestBox sender,
        AutoSuggestBoxSuggestionChosenEventArgs args
    )
    {
        if (args.SelectedItem is Model_HomeLocationPartSuggestion suggestion)
        {
            ViewModel.ApplySuggestion(suggestion);
        }
    }

    private async void PartNumberBox_QuerySubmitted(
        AutoSuggestBox sender,
        AutoSuggestBoxQuerySubmittedEventArgs args
    )
    {
        if (args.ChosenSuggestion is Model_HomeLocationPartSuggestion suggestion)
        {
            ViewModel.ApplySuggestion(suggestion);
        }
        else
        {
            ViewModel.PartNumberText = sender.Text;
        }

        await ViewModel.AddOrUpdateAsync();
    }

    private void HomeLocationBox_LostFocus(object sender, RoutedEventArgs e) =>
        ViewModel.NormalizeHomeLocation();

    private async void HomeLocationBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        ViewModel.NormalizeHomeLocation();
        await ViewModel.AddOrUpdateAsync();
    }

    private void RangeLocationBox_LostFocus(object sender, RoutedEventArgs e)
    {
        if (ReferenceEquals(sender, StartLocationBox))
        {
            ViewModel.NormalizeStartLocation();
        }
        else
        {
            ViewModel.NormalizeStopLocation();
        }
    }

    private void StartLocationBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        StopLocationBox.Focus(FocusState.Programmatic);
        StopLocationBox.SelectAll();
    }

    private async void StopLocationBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        await ViewModel.ShowByRangeAsync();
    }
}
