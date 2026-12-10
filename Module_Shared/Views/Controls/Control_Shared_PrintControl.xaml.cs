using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// Hosts <see cref="ViewModel_Shared_PrintControl"/> on a page: one button that opens the print window,
/// the printing help, and Ctrl+P. The code-behind only forwards the operator's gestures; every decision
/// is the view model's and the window's.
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

    private void OnOpenPrintWindowClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.OpenWindowAsync();

    private void OnCtrlPInvoked(
        KeyboardAccelerator sender,
        KeyboardAcceleratorInvokedEventArgs args
    )
    {
        // The shortcut opens the same window the button does, so there is one behaviour to reason about.
        args.Handled = true;
        _ = ViewModel?.OpenWindowAsync();
    }
}
