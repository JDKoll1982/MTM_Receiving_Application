using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;
using Windows.System;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The MTM Rack Label page. The code-behind only forwards focus and Enter gestures; validation,
/// the generated-label table and printing are the view model's.
/// </summary>
public sealed partial class View_LabelPrinting_RackLabel : UserControl
{
    /// <summary>The page's view model.</summary>
    public ViewModel_LabelPrinting_RackLabel ViewModel { get; }

    /// <summary>Creates the rack label page.</summary>
    /// <param name="viewModel">The page's view model.</param>
    public View_LabelPrinting_RackLabel(ViewModel_LabelPrinting_RackLabel viewModel)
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

    private async void RangeLocationBox_LostFocus(object sender, RoutedEventArgs e) =>
        await ViewModel.ValidateRangeAsync();

    private async void SingleLocationBox_LostFocus(object sender, RoutedEventArgs e) =>
        await ViewModel.ValidateSingleLocationAsync();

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
        await ViewModel.ValidateRangeAsync();

        if (ViewModel.CanPreview)
        {
            await ViewModel.PreviewAsync();
        }
    }

    private async void SingleLocationBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        await ViewModel.ValidateSingleLocationAsync();

        if (ViewModel.CanPreview)
        {
            await ViewModel.PreviewAsync();
        }
    }
}
