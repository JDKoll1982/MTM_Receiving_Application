using System;
using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views.Controls;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

public sealed partial class View_Dunnage_Dialog_ImagePartSearch : UserControl
{
    private const int CardColumns = 4;
    private const int CardRows = 2;

    public ViewModel_Dunnage_ImagePartSearchDialog ViewModel { get; }

    public View_Dunnage_Dialog_ImagePartSearch(ViewModel_Dunnage_ImagePartSearchDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = ViewModel;
        PartGridHost.SizeChanged += OnPartGridHostSizeChanged;
        PartGridView.Loaded += OnPartGridViewLoaded;
    }

    public View_Dunnage_Dialog_ImagePartSearch()
        : this(App.GetService<ViewModel_Dunnage_ImagePartSearchDialog>()) { }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCardGridLayout();
    }

    private void OnPartGridViewLoaded(object sender, RoutedEventArgs e)
    {
        UpdateCardGridLayout();
    }

    private void OnPartGridHostSizeChanged(object sender, SizeChangedEventArgs e)
    {
        UpdateCardGridLayout();
    }

    /// <summary>
    /// Lays out square cards four across and two down, taking the largest 1:1 cell that fits the
    /// host on both axes so the grid never needs a scroll bar; paging shows the rest.
    /// </summary>
    private void UpdateCardGridLayout()
    {
        if (PartGridView.ItemsPanelRoot is not UniformGrid panel)
        {
            return;
        }

        var availableWidth = PartGridHost.ActualWidth;
        var availableHeight = PartGridHost.ActualHeight;
        if (availableWidth <= 0 || availableHeight <= 0)
        {
            return;
        }

        var cardSide = Math.Floor(
            Math.Min(availableWidth / CardColumns, availableHeight / CardRows)
        );
        if (cardSide <= 0)
        {
            return;
        }

        var gridWidth = CardColumns * cardSide;
        var gridHeight = CardRows * cardSide;

        if (panel.Columns != CardColumns)
        {
            panel.Columns = CardColumns;
        }

        if (panel.Rows != CardRows)
        {
            panel.Rows = CardRows;
        }

        if (PartGridView.Width != gridWidth)
        {
            PartGridView.Width = gridWidth;
        }

        if (PartGridView.Height != gridHeight)
        {
            PartGridView.Height = gridHeight;
        }

        ViewModel.SetGridPageSize(CardColumns * CardRows);
    }

    private void PartPagerControl_SelectedIndexChanged(
        DevWinUI.PagerControl sender,
        DevWinUI.PagerControlSelectedIndexChangedEventArgs args
    )
    {
        ViewModel.GoToPageIndex(args.NewPageIndex);
    }

    private async void PartGridView_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (
            e.ClickedItem is not Model_DunnagePart part
            || Control_Shared_ClickToEnlargeImage.IsShiftKeyDown()
        )
        {
            // Shift+click opens the full image instead of picking the part.
            return;
        }

        await ViewModel.SelectPartCommand.ExecuteAsync(part);
    }

    private async void OnShowPartsWithoutImagesToggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggleSwitch)
        {
            await ViewModel.HandleShowPartsWithoutImagesChangedAsync(toggleSwitch.IsOn);
        }
    }

}
