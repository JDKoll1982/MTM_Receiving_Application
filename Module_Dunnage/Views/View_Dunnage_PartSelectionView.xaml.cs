using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

public sealed partial class View_Dunnage_PartSelectionView : UserControl
{
    public ViewModel_Dunnage_PartSelection ViewModel { get; }

    /// <summary>
    /// Raised when the operator double-taps a part card that can be picked. The workflow page owns
    /// the "go to the next step" logic, so this view only reports the intent.
    /// </summary>
    public event EventHandler? PartCardActivated;

    private const int VisibleCardColumns = 4;
    private const double MinimumCardSide = 120;
    private const double HorizontalScrollBarAllowance = 16;
    private const double CardAreaSafetyAllowance = 8;

    private readonly IService_Focus _focusService;
    private double _cardSide;

    public View_Dunnage_PartSelectionView()
    {
        ViewModel = App.GetService<ViewModel_Dunnage_PartSelection>();
        _focusService = App.GetService<IService_Focus>();
        InitializeComponent();

        _focusService.AttachFocusOnVisibility(this, PartNumberComboBox);
        RootGrid.SizeChanged += (_, _) => UpdateCardLayout();
        PageScrollViewer.SizeChanged += (_, _) => UpdateCardLayout();
        PartCardGridView.SizeChanged += (_, _) => UpdateCardLayout();
        PartDetailsBorder.SizeChanged += (_, _) => UpdateCardLayout();
    }

    /// <summary>
    /// Keeps each card square and sized to the largest cell that fits roughly four across and the
    /// space left after the part details card and the horizontal scroll bar, so the page never
    /// needs a vertical scroll bar; more cards stay reachable through the horizontal scroll bar.
    /// </summary>
    private void UpdateCardLayout()
    {
        var availableWidth = PartCardGridView.ActualWidth;
        if (availableWidth <= 0 || PageScrollViewer.ActualHeight <= 0)
        {
            return;
        }

        var gridTop = PartCardGridView
            .TransformToVisual(SelectPartSectionBorder)
            .TransformPoint(new Windows.Foundation.Point(0, 0))
            .Y;
        var detailsHeight =
            PartDetailsBorder.Visibility == Visibility.Visible ? PartDetailsBorder.ActualHeight : 0;
        var availableHeight =
            PageScrollViewer.ActualHeight
            - gridTop
            - SelectPartSectionBorder.Padding.Bottom
            - ContentGrid.RowSpacing
            - detailsHeight
            - HorizontalScrollBarAllowance
            - CardAreaSafetyAllowance;
        if (availableHeight <= 0)
        {
            return;
        }

        var side = Math.Max(
            MinimumCardSide,
            Math.Floor(Math.Min(availableWidth / VisibleCardColumns, availableHeight))
        );
        if (Math.Abs(side - _cardSide) < 0.5)
        {
            return;
        }

        _cardSide = side;
        ApplyCardSideToRealizedContainers();
    }

    private void ApplyCardSideToRealizedContainers()
    {
        if (_cardSide <= 0 || PartCardGridView.ItemsPanelRoot is not Panel panel)
        {
            return;
        }

        foreach (var child in panel.Children)
        {
            if (child is GridViewItem container)
            {
                container.Width = _cardSide;
                container.Height = _cardSide;
            }
        }
    }

    private void OnPartCardContainerContentChanging(
        ListViewBase sender,
        ContainerContentChangingEventArgs args
    )
    {
        if (args.InRecycleQueue || _cardSide <= 0)
        {
            return;
        }

        args.ItemContainer.Width = _cardSide;
        args.ItemContainer.Height = _cardSide;
    }

    private void OnSelectedPartImageTapped(
        object sender,
        Microsoft.UI.Xaml.Input.TappedRoutedEventArgs e
    )
    {
        Helper_UI_ImageLightbox.Show(ViewModel.SelectedPartVisualAbsolutePath);
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("Dunnage_PartSelectionView: OnLoaded called");
        await ViewModel.InitializeAsync();
        UpdateCardLayout();
    }

    private async void OnDisplayFormatPreferenceToggled(object sender, RoutedEventArgs e)
    {
        if (sender is ToggleSwitch toggleSwitch)
        {
            await ViewModel.HandleDisplayFormatChangedAsync(toggleSwitch.IsOn);
        }
    }

    /// <summary>
    /// A double-tap on a card means "this is the one, carry on". It only advances when the card
    /// actually holds a part, because the Next button is gated on the same selection.
    /// </summary>
    private void OnPartCardDoubleTapped(object sender, Microsoft.UI.Xaml.Input.DoubleTappedRoutedEventArgs e)
    {
        if (
            e.OriginalSource is not DependencyObject source
            || FindPartFromElement(source) is not { } part
        )
        {
            return;
        }

        ViewModel.SelectedPart = part;
        if (!ViewModel.IsPartSelected)
        {
            return;
        }

        e.Handled = true;
        PartCardActivated?.Invoke(this, EventArgs.Empty);
    }

    private static Model_DunnagePart? FindPartFromElement(DependencyObject element)
    {
        var current = element;
        while (current is not null)
        {
            if (current is GridViewItem { Content: Model_DunnagePart part })
            {
                return part;
            }

            current = VisualTreeHelper.GetParent(current);
        }

        return null;
    }
}
