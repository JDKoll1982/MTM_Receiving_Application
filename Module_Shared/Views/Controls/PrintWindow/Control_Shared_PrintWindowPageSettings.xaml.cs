using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

/// <summary>
/// The page that shows the setup this print type keeps, and the one answer to a setup that no longer
/// applies to its printer.
/// </summary>
public sealed partial class Control_Shared_PrintWindowPageSettings : UserControl
{
    /// <summary>The page's own view model.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintWindowPageSettings),
        typeof(Control_Shared_PrintWindowPageSettings),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the page.</summary>
    public Control_Shared_PrintWindowPageSettings() => InitializeComponent();

    /// <summary>The page's own view model.</summary>
    public ViewModel_Shared_PrintWindowPageSettings? ViewModel
    {
        get => (ViewModel_Shared_PrintWindowPageSettings?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }

    private void OnUseDefaultsClick(object sender, RoutedEventArgs args) =>
        ViewModel?.ResetToPrinterDefaultsCommand.Execute(null);

    private void OnHelpClick(object sender, RoutedEventArgs args) =>
        ViewModel?.OpenHelpCommand.Execute(null);
}
