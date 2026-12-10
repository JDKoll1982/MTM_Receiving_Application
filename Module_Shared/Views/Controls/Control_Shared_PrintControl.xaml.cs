using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// Hosts <see cref="ViewModel_Shared_PrintControl"/> on a page: one plain button per kind of print the
/// page offers, plus the printing help and Ctrl+P. The code-behind only forwards the operator's gestures
/// and says which action was pressed; every decision is the view model's.
/// </summary>
public sealed partial class Control_Shared_PrintControl : UserControl
{
    /// <summary>The control's one view model, supplied by the hosting page.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintControl),
        typeof(Control_Shared_PrintControl),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the control.</summary>
    public Control_Shared_PrintControl() => InitializeComponent();

    /// <summary>The control's one view model, supplied by the hosting page.</summary>
    public ViewModel_Shared_PrintControl? ViewModel
    {
        get => (ViewModel_Shared_PrintControl?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnPrimaryPrintClick(object sender, RoutedEventArgs args) =>
        _ = RunAsync(ViewModel?.PrimaryAction?.ActionKey);

    private void OnSecondaryPrintClick(object sender, RoutedEventArgs args) =>
        _ = RunAsync(ViewModel?.SecondaryAction?.ActionKey);

    private void OnTertiaryPrintClick(object sender, RoutedEventArgs args) =>
        _ = RunAsync(ViewModel?.TertiaryAction?.ActionKey);

    private void OnHelpClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.OpenHelpAsync();

    private void OnCtrlPInvoked(
        KeyboardAccelerator sender,
        KeyboardAcceleratorInvokedEventArgs args
    )
    {
        // The shortcut prints the page's ordinary job, which is the first button on the row.
        args.Handled = true;
        _ = RunAsync(ViewModel?.PrimaryAction?.ActionKey);
    }

    private async Task RunAsync(string? actionKey)
    {
        if (ViewModel is not null && !string.IsNullOrWhiteSpace(actionKey))
        {
            await ViewModel.RunAsync(actionKey);
        }
    }
}
