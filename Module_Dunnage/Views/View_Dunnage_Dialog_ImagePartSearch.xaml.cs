using System;
using System.ComponentModel;
using CommunityToolkit.WinUI.UI.Controls;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

public sealed partial class View_Dunnage_Dialog_ImagePartSearch : UserControl
{
    private const int CardColumns = 3;
    private const int CardRows = 5;
    private const double MinimumCardSide = 96;

    // The vertical scrollbar sits inside the host, so the cards have to leave room for it once a
    // page is taller than the viewport.
    private const double ScrollBarAllowance = 16;

    public ViewModel_Dunnage_ImagePartSearchDialog ViewModel { get; }

    public View_Dunnage_Dialog_ImagePartSearch(ViewModel_Dunnage_ImagePartSearchDialog viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        InitializeComponent();
        DataContext = ViewModel;
        PartGridHost.SizeChanged += OnPartGridHostSizeChanged;
        PartGridView.Loaded += OnPartGridViewLoaded;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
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
    /// A new page of cards starts at the top: with five rows a page is usually taller than the
    /// viewport, so keeping the old offset would hide the first row of the next page.
    /// </summary>
    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel_Dunnage_ImagePartSearchDialog.DisplayedParts))
        {
            PartGridScroller.ChangeView(null, 0, null, disableAnimation: true);
        }
    }

    /// <summary>
    /// Lays out square cards three across and five down: each card takes a third of the host width,
    /// the grid keeps its 3:5 shape, and a page taller than the viewport scrolls vertically.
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

        var cardSide = Math.Max(availableWidth / CardColumns, MinimumCardSide);
        if (CardRows * cardSide > availableHeight)
        {
            cardSide = Math.Max(
                (availableWidth - ScrollBarAllowance) / CardColumns,
                MinimumCardSide
            );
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
            || IsShiftKeyDown()
        )
        {
            // Shift+click opens the full image instead of picking the part.
            return;
        }

        await ViewModel.SelectPartCommand.ExecuteAsync(part);
    }

    private static bool IsShiftKeyDown()
    {
        return Microsoft
            .UI.Input.InputKeyboardSource.GetKeyStateForCurrentThread(
                Windows.System.VirtualKey.Shift
            )
            .HasFlag(Windows.UI.Core.CoreVirtualKeyStates.Down);
    }

    private async void OnShowPartsWithoutImagesToggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggleSwitch)
        {
            await ViewModel.HandleShowPartsWithoutImagesChangedAsync(toggleSwitch.IsOn);
        }
    }

    /// <summary>
    /// Shift+click on a card image opens the full-size picture. A plain click still selects the
    /// part, so the card keeps its normal pick behavior.
    /// </summary>
    private void OnPartCardImagePointerPressed(
        object sender,
        Microsoft.UI.Xaml.Input.PointerRoutedEventArgs e
    )
    {
        if (
            e.KeyModifiers.HasFlag(Windows.System.VirtualKeyModifiers.Shift) is false
            || sender is not FrameworkElement { DataContext: Model_DunnagePart part }
        )
        {
            return;
        }

        e.Handled = true;

        Helper_UI_ImageLightbox.Show(
            Helper_DunnageImagePaths.GetDisplayAbsolutePath(
                string.IsNullOrWhiteSpace(part.ImagePath)
                    ? part.DunnageTypeImagePath
                    : part.ImagePath
            )
        );
    }
}
