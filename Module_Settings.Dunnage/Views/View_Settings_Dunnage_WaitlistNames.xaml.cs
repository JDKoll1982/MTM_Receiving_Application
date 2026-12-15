using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Settings.Dunnage.Models;
using MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.Views;

public sealed partial class View_Settings_Dunnage_WaitlistNames : Page
{
    public ViewModel_Settings_Dunnage_WaitlistNames ViewModel { get; }

    public View_Settings_Dunnage_WaitlistNames(
        ViewModel_Settings_Dunnage_WaitlistNames viewModel
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ViewModel = viewModel;
        InitializeComponent();
        DataContext = ViewModel;
    }

    private void WaitlistGrid_RightTapped(object sender, RightTappedRoutedEventArgs e)
    {
        ViewModel.ContextRow = FindRow(e.OriginalSource);
    }

    private void WaitlistGrid_ContextRequested(UIElement sender, ContextRequestedEventArgs args)
    {
        var row = FindRow(args.OriginalSource);
        if (row is null)
        {
            ViewModel.ContextRow = null;
            args.Handled = true;
            return;
        }

        ViewModel.ContextRow = row;
    }

    private static Model_Settings_Dunnage_WaitlistNameRow? FindRow(object originalSource)
    {
        var current = originalSource as DependencyObject;
        while (current is not null)
        {
            if (
                current
                is FrameworkElement
                {
                    DataContext: Model_Settings_Dunnage_WaitlistNameRow row
                }
            )
            {
                return row;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
