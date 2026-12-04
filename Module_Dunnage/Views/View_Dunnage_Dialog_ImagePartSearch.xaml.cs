using System;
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
    private const int MinimumCardColumns = 3;
    private const int MaximumCardColumns = 8;
    private const int CardRows = 2;
    private const double PreferredCardSide = 140;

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
    /// Lays out square cards in two rows across the host area: columns grow with the window between
    /// three and eight, and the page size follows the cell count so paging stays exact.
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

        var columns = Math.Clamp(
            (int)(availableWidth / PreferredCardSide),
            MinimumCardColumns,
            MaximumCardColumns
        );
        var cardSide = Math.Min(
            availableWidth / columns,
            availableHeight / CardRows
        );

        panel.Columns = columns;
        panel.Rows = CardRows;
        PartGridView.Width = columns * cardSide;
        PartGridView.Height = CardRows * cardSide;

        ViewModel.SetGridPageSize(columns * CardRows);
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
