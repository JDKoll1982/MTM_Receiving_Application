using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

/// <summary>
/// The page a receipt, a queued batch or a master-label run prints from.
/// </summary>
public sealed partial class Control_Shared_PrintWindowPageLabels : UserControl
{
    /// <summary>The page's own view model.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintWindowPageLabels),
        typeof(Control_Shared_PrintWindowPageLabels),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the page.</summary>
    public Control_Shared_PrintWindowPageLabels() => InitializeComponent();

    /// <summary>The page's own view model.</summary>
    public ViewModel_Shared_PrintWindowPageLabels? ViewModel
    {
        get => (ViewModel_Shared_PrintWindowPageLabels?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
