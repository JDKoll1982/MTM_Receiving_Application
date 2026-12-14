using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Volvo.Models;
using MTM_Receiving_Application.Module_Volvo.ViewModels;

namespace MTM_Receiving_Application.Module_Volvo.Views;

public sealed partial class View_Volvo_AddPartDialog : ContentDialog
{
    public ViewModel_Volvo_AddPartDialog ViewModel { get; } = new();

    public View_Volvo_AddPartDialog()
    {
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
    }

    public void Initialize(IEnumerable<Model_VolvoPart> parts)
    {
        ViewModel.Initialize(parts);
        DataContext = ViewModel;
    }

    protected override void OnApplyTemplate()
    {
        base.OnApplyTemplate();
        Opened += OnDialogOpened;
    }

    private void OnDialogOpened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        SearchTextBox.Focus(FocusState.Programmatic);
    }

    private void ReceivedSkidsTextBox_BeforeTextChanging(
        TextBox sender,
        TextBoxBeforeTextChangingEventArgs args
    )
    {
        args.Cancel = args.NewText.Any(character => !char.IsDigit(character));
    }
}
