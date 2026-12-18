using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Dialogs;

/// <summary>The Stock &amp; Supply Report (Part Dossier) modal.</summary>
public sealed partial class Dialog_LabelPrinting_PartDossier : ContentDialog
{
    /// <summary>The modal's view model.</summary>
    public ViewModel_LabelPrinting_PartDossierDialog ViewModel { get; }

    /// <summary>Creates the modal.</summary>
    /// <param name="viewModel">The modal's view model.</param>
    public Dialog_LabelPrinting_PartDossier(
        ViewModel_LabelPrinting_PartDossierDialog viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);

        ViewModel = viewModel;
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    private void OnPrimaryButtonClick(ContentDialog sender, ContentDialogButtonClickEventArgs args)
    {
        _ = sender;
        if (ViewModel.Validate() is false)
        {
            args.Cancel = true;
        }
    }
}
