using System;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The Other Labels hub page: square cards that open each label's own page.
/// </summary>
public sealed partial class View_LabelPrinting_OtherLabels : Page
{
    /// <summary>The hub shell's view model.</summary>
    public ViewModel_LabelPrinting_OtherLabels ViewModel { get; }

    /// <summary>Creates the hub page and hosts each label page.</summary>
    /// <param name="viewModel">The hub shell's view model.</param>
    /// <param name="rackLabelView">The rack label page.</param>
    /// <param name="homeLocationView">The home location label page.</param>
    public View_LabelPrinting_OtherLabels(
        ViewModel_LabelPrinting_OtherLabels viewModel,
        View_LabelPrinting_RackLabel rackLabelView,
        View_LabelPrinting_HomeLocation homeLocationView
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(rackLabelView);
        ArgumentNullException.ThrowIfNull(homeLocationView);

        ViewModel = viewModel;
        InitializeComponent();

        RackLabelHost.Content = rackLabelView;
        HomeLocationHost.Content = homeLocationView;
    }

    private void LabelCard_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (e.ClickedItem is not Model_OtherLabelCard card)
        {
            return;
        }

        ViewModel.NavigateToLabel(card.Key);
    }
}
