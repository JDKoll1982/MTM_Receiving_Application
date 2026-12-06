using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

/// <summary>
/// Confirms the one action that may add rows the operator cannot see, and states how many it will
/// add before it adds them.
/// </summary>
/// <remarks>
/// Every string is passed in by the caller from a settings key, so this dialog holds no operator
/// text of its own.
/// </remarks>
public sealed partial class Dialog_Receiving_SelectAllMatching : ContentDialog
{
    /// <summary>True when the operator confirmed the action.</summary>
    public bool WasAccepted { get; private set; }

    public Dialog_Receiving_SelectAllMatching(
        string title,
        string message,
        string filterSummary,
        string confirmText,
        string cancelText
    )
    {
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);

        Title = title;
        SelectAllMessage.Text = message;
        SelectAllFilterText.Text = filterSummary;
        PrimaryButtonText = confirmText;
        CloseButtonText = cancelText;

        PrimaryButtonClick += (_, _) => WasAccepted = true;
    }
}
