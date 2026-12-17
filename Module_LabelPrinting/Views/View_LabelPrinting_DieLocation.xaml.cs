using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using Windows.System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The MTM Die Location Label tab. The code-behind only forwards autosuggest, focus and Enter
/// gestures; validation, grouping, the generated-label table and printing are the view model's.
/// </summary>
public sealed partial class View_LabelPrinting_DieLocation : UserControl
{
    /// <summary>The tab's view model.</summary>
    public ViewModel_LabelPrinting_DieLocation ViewModel { get; }

    /// <summary>Creates the die location label tab.</summary>
    /// <param name="viewModel">The tab's view model.</param>
    public View_LabelPrinting_DieLocation(ViewModel_LabelPrinting_DieLocation viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        ViewModel.GetWindowHandle = GetOwnerWindowHandle;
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
        if (args.SelectedItem is Model_FuzzySearchResult suggestion)
        {
            ViewModel.ApplySuggestion(suggestion);
        }
    }

    private async void PartNumberBox_QuerySubmitted(
        AutoSuggestBox sender,
        AutoSuggestBoxQuerySubmittedEventArgs args
    )
    {
        if (args.ChosenSuggestion is Model_FuzzySearchResult suggestion)
        {
            ViewModel.ApplySuggestion(suggestion);
        }
        else
        {
            ViewModel.PartNumberText = sender.Text;
        }

        await ViewModel.AddPartsAsync();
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
