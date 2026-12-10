using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Shared.ViewModels.PrintWindow;

namespace MTM_Receiving_Application.Module_Shared.Views.Controls.PrintWindow;

/// <summary>
/// The page a report, board, schedule or book prints from.
/// </summary>
public sealed partial class Control_Shared_PrintWindowPageDocument : UserControl
{
    /// <summary>The page's own view model.</summary>
    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Shared_PrintWindowPageDocument),
        typeof(Control_Shared_PrintWindowPageDocument),
        new PropertyMetadata(null)
    );

    /// <summary>Creates the page.</summary>
    public Control_Shared_PrintWindowPageDocument() => InitializeComponent();

    /// <summary>The page's own view model.</summary>
    public ViewModel_Shared_PrintWindowPageDocument? ViewModel
    {
        get => (ViewModel_Shared_PrintWindowPageDocument?)GetValue(ViewModelProperty);
        set => SetValue(ViewModelProperty, value);
    }
}
