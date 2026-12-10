using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

/// <summary>
/// The page the Zebra mini labels print from.
/// </summary>
public sealed partial class Control_Shared_PrintWindowPageMiniLabels : UserControl
{
    /// <summary>The page's own view model.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintWindowPageMiniLabels),
        typeof(Control_Shared_PrintWindowPageMiniLabels),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the page.</summary>
    public Control_Shared_PrintWindowPageMiniLabels() => InitializeComponent();

    /// <summary>The page's own view model.</summary>
    public ViewModel_Shared_PrintWindowPageMiniLabels? ViewModel
    {
        get => (ViewModel_Shared_PrintWindowPageMiniLabels?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
