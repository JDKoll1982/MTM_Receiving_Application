using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls;

/// <summary>
/// Hosts <see cref="ViewModel_Shared_PrintControl"/> on a page: one split button, its menu, Ctrl+P and
/// the result strip. The code-behind only forwards the operator's gestures; every decision is the view
/// model's.
/// </summary>
public sealed partial class Control_Shared_PrintControl : UserControl
{
    /// <summary>The control's one view model, supplied by the hosting page.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintControl),
        typeof(Control_Shared_PrintControl),
        new PropertyMetadata(null, OnViewModelChanged)
    );

    /// <summary>Creates the control.</summary>
    public Control_Shared_PrintControl() => InitializeComponent();

    /// <summary>The control's one view model, supplied by the hosting page.</summary>
    public ViewModel_Shared_PrintControl? ViewModel
    {
        get => (ViewModel_Shared_PrintControl?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private static void OnViewModelChanged(
        DependencyObject sender,
        DependencyPropertyChangedEventArgs args
    )
    {
        if (sender is Control_Shared_PrintControl control)
        {
            control.RebuildMenu(args.NewValue as ViewModel_Shared_PrintControl);
        }
    }

    /// <summary>
    /// Draws one menu item per choice the view model offers. The flyout is filled here because a
    /// <see cref="MenuFlyout"/> takes items one at a time rather than a collection.
    /// </summary>
    private void RebuildMenu(ViewModel_Shared_PrintControl? viewModel)
    {
        ActionsFlyout.Items.Clear();

        if (viewModel is null)
        {
            return;
        }

        foreach (var item in viewModel.MenuItems)
        {
            var menuItem = new MenuFlyoutItem { Text = item.Label, Tag = item.ActionKey };
            menuItem.Click += OnMenuItemClick;
            ActionsFlyout.Items.Add(menuItem);
        }
    }

    private void OnPrimaryClick(SplitButton sender, SplitButtonClickEventArgs args) =>
        _ = ViewModel?.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);

    private void OnMenuItemClick(object sender, RoutedEventArgs args)
    {
        if (sender is MenuFlyoutItem { Tag: string actionKey })
        {
            _ = ViewModel?.RunAsync(actionKey);
        }
    }

    private void OnCtrlPInvoked(
        KeyboardAccelerator sender,
        KeyboardAcceleratorInvokedEventArgs args
    )
    {
        // The shortcut runs the same action the button does, so there is one behaviour to reason about.
        args.Handled = true;
        _ = ViewModel?.RunAsync(ViewModel_Shared_PrintControl.PrintActionKey);
    }

    private void OnHelpClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.OpenHelpAsync();

    private void OnPrintAgainClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.PrintAgainAsync();

    private void OnDetailsClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ToggleDetailsCommand.Execute(null);

    private void OnReplaceSingleLabelClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ReplaceSingleLabelCommand.Execute(null);

    private void OnReconfigureClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.ReconfigureAsync();

    private void OnUsePrinterDefaultsClick(object sender, RoutedEventArgs args) =>
        _ = ViewModel?.UsePrinterDefaultsAsync();
}
