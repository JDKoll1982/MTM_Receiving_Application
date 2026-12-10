using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

/// <summary>
/// The actions and result strip every print page shares. The code-behind only forwards the operator's
/// gestures to the page's view model; every decision, and every word, is the view model's.
/// </summary>
public sealed partial class Control_Shared_PrintWindowStrip : UserControl
{
    /// <summary>The page whose job this strip reports.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintWindowPage),
        typeof(Control_Shared_PrintWindowStrip),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the strip.</summary>
    public Control_Shared_PrintWindowStrip() => InitializeComponent();

    /// <summary>The page whose job this strip reports.</summary>
    public ViewModel_Shared_PrintWindowPage? ViewModel
    {
        get => (ViewModel_Shared_PrintWindowPage?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnSecondaryActionClick(object sender, RoutedEventArgs args)
    {
        if (sender is FrameworkElement { DataContext: Model_PrintControlItem item })
        {
            _ = ViewModel?.RunAsync(item.ActionKey);
        }
    }

    private void OnPrintAgainClick(object sender, RoutedEventArgs args) =>
        ViewModel?.PrintAgainCommand.Execute(null);

    private void OnDetailsClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ToggleDetailsCommand.Execute(null);

    private void OnReconfigureClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ReconfigureCommand.Execute(null);

    private void OnUsePrinterDefaultsClick(object sender, RoutedEventArgs args) =>
        ViewModel?.UsePrinterDefaultsCommand.Execute(null);

    private void OnReplaceSingleLabelClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ReplaceSingleLabelCommand.Execute(null);
}
