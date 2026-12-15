using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Core.Views;

public sealed partial class View_Settings_SearchPreferences : Page
{
    public ViewModel_Settings_SearchPreferences ViewModel { get; }

    public View_Settings_SearchPreferences(ViewModel_Settings_SearchPreferences viewModel)
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        InitializeComponent();
    }
}
