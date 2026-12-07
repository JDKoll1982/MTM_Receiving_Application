using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Receiving.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.Views;

/// <summary>
/// The reconciliation strip: the expected total, the selected total, the signed difference and the
/// balance state, in one line above the list.
/// </summary>
/// <remarks>
/// The control holds no logic. Its view model owns what the comparison means, so the same rules
/// gate the batch window without being written twice.
/// </remarks>
public sealed partial class Control_Receiving_ReconciliationStrip : UserControl
{
    /// <summary>The Edit Mode view model the strip reads and writes.</summary>
    public ViewModel_Receiving_EditMode? ViewModel { get; set; }

    public Control_Receiving_ReconciliationStrip()
    {
        InitializeComponent();
    }
}
