using System;
using System.Collections.Generic;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace MTM_Receiving_Application;

/// <summary>
/// Builds the navigation-pane buttons from the artwork under Assets/Icons/Navigation and swaps
/// each one between its compact 1:1 tile (pane closed) and its expanded 16:9 button (pane open).
/// The label and description are real text so the shell can shrink them when the window narrows
/// the open pane, and the artwork carries no words of its own in the expanded state.
/// </summary>
public sealed partial class MainWindow
{
    private const string NavigationArtworkRoot = "ms-appx:///Assets/Icons/Navigation/";
    private const double NavigationCompactTileSize = 72;
    private const double NavigationExpandedArtWidth = 96;
    private const double NavigationExpandedArtHeight = 54;
    private const double NavigationExpandedColumnSpacing = 8;
    private const double NavigationExpandedPadding = 4;

    private sealed record NavigationButtonDefinition(
        string Tag,
        string Label,
        string Description,
        string ImageKey
    );

    private sealed class NavigationButtonVisual
    {
        public required NavigationViewItem Item { get; init; }
        public required Image CompactImage { get; init; }
        public required Image ExpandedImage { get; init; }
        public required Grid ExpandedPanel { get; init; }
        public required BitmapImage CompactNormal { get; init; }
        public required BitmapImage CompactSelected { get; init; }
        public required BitmapImage ExpandedNormal { get; init; }
        public required BitmapImage ExpandedSelected { get; init; }
    }

    private static readonly NavigationButtonDefinition[] s_navigationButtonDefinitions =
    [
        new("ReceivingWorkflowView", "Receiving Labels", "Labels for inventoried items", "01-receiving-labels"),
        new("DunnageLabelPage", "Non-Inventoried Labels", "Labels for non-inventoried items", "02-non-inventoried-labels"),
        new("VolvoShipmentEntry", "Volvo Dunnage Requisition", "Enter Volvo shipments", "03-volvo-dunnage-requisition"),
        new("OtherLabelsPage", "Print Labels", "Print other various labels", "04-print-labels"),
        new("ReconciliationLauncherPage", "Receiving Validator", "Validate against Infor Visual", "05-receiving-validator"),
        new("ReportingMainPage", "End of Day Reports", "Print and Email reports", "06-end-of-day-reports"),
        new("ShipRecToolsPage", "Extra Tools", "Other useful tools", "07-extra-tools"),
        new("ReprintLabelsPage", "Reprint Labels", "Reprint saved labels", "08-reprint-labels"),
        new("ScannerMainPage", "Transaction Assistant", "Infor Visual Transaction Automation", "09-transaction-assistant"),
        new("AppDocumentation", "Documentation", "Help and guides", "10-documentation"),
    ];

    private readonly List<NavigationButtonVisual> _navigationButtonVisuals = [];

    private void InitializeNavigationButtons()
    {
        foreach (var definition in s_navigationButtonDefinitions)
        {
            var item = FindNavigationItemByTag(definition.Tag);
            if (item is null)
            {
                continue;
            }

            var visual = CreateNavigationButtonVisual(definition, item);

            item.Icon = null;
            item.Content = BuildNavigationButtonContent(visual);
            AutomationProperties.SetName(item, definition.Label);

            _navigationButtonVisuals.Add(visual);
        }

        NavView.SelectionChanged += NavView_SelectionVisualsChanged;
        UpdateNavigationButtonVisuals();
    }

    private static NavigationButtonVisual CreateNavigationButtonVisual(
        NavigationButtonDefinition definition,
        NavigationViewItem item
    )
    {
        var compactImage = new Image
        {
            Width = NavigationCompactTileSize,
            Height = NavigationCompactTileSize,
            HorizontalAlignment = HorizontalAlignment.Center,
            VerticalAlignment = VerticalAlignment.Center,
            Stretch = Stretch.Uniform,
        };

        var expandedImage = new Image
        {
            Width = NavigationExpandedArtWidth,
            Height = NavigationExpandedArtHeight,
            VerticalAlignment = VerticalAlignment.Center,
            Stretch = Stretch.Uniform,
        };

        var expandedPanel = new Grid
        {
            ColumnSpacing = NavigationExpandedColumnSpacing,
            Padding = new Thickness(0, NavigationExpandedPadding, 0, NavigationExpandedPadding),
            HorizontalAlignment = HorizontalAlignment.Stretch,
        };
        expandedPanel.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        expandedPanel.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        );
        expandedPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        expandedPanel.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

        Grid.SetColumn(expandedImage, 0);
        Grid.SetRowSpan(expandedImage, 2);
        expandedPanel.Children.Add(expandedImage);

        var textBlock = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Children =
            {
                new TextBlock
                {
                    Text = definition.Label,
                    FontSize = (double)Application.Current.Resources["FontSizeBody"],
                    FontWeight = FontWeights.SemiBold,
                    TextWrapping = TextWrapping.NoWrap,
                },
                new TextBlock
                {
                    Text = definition.Description,
                    FontSize = (double)Application.Current.Resources["FontSizeCaptionLarge"],
                    Opacity = 0.75,
                    TextWrapping = TextWrapping.NoWrap,
                },
            },
        };

        // DownOnly keeps the text at its design size while the pane is wide enough and shrinks it
        // when the window narrows the open pane before the pane drops to its compact tile.
        var textViewbox = new Viewbox
        {
            Stretch = Stretch.Uniform,
            StretchDirection = StretchDirection.DownOnly,
            HorizontalAlignment = HorizontalAlignment.Left,
            VerticalAlignment = VerticalAlignment.Center,
            Child = textBlock,
        };
        Grid.SetColumn(textViewbox, 1);
        Grid.SetRowSpan(textViewbox, 2);
        expandedPanel.Children.Add(textViewbox);

        return new NavigationButtonVisual
        {
            Item = item,
            CompactImage = compactImage,
            ExpandedImage = expandedImage,
            ExpandedPanel = expandedPanel,
            CompactNormal = LoadNavigationArtwork($"compact/{definition.ImageKey}.png"),
            CompactSelected = LoadNavigationArtwork($"compact/selected/{definition.ImageKey}.png"),
            ExpandedNormal = LoadNavigationArtwork($"expanded/{definition.ImageKey}.png"),
            ExpandedSelected = LoadNavigationArtwork($"expanded/selected/{definition.ImageKey}.png"),
        };
    }

    private static Grid BuildNavigationButtonContent(NavigationButtonVisual visual)
    {
        var root = new Grid
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Center,
        };
        root.Children.Add(visual.CompactImage);
        root.Children.Add(visual.ExpandedPanel);
        return root;
    }

    private static BitmapImage LoadNavigationArtwork(string relativePath) =>
        new(new Uri(NavigationArtworkRoot + relativePath));

    private void UpdateNavigationButtonVisuals()
    {
        var isCompact = !NavView.IsPaneOpen;

        foreach (var visual in _navigationButtonVisuals)
        {
            var isSelected = ReferenceEquals(NavView.SelectedItem, visual.Item);

            visual.CompactImage.Visibility = isCompact ? Visibility.Visible : Visibility.Collapsed;
            visual.ExpandedPanel.Visibility = isCompact ? Visibility.Collapsed : Visibility.Visible;

            visual.CompactImage.Source = isSelected ? visual.CompactSelected : visual.CompactNormal;
            visual.ExpandedImage.Source = isSelected
                ? visual.ExpandedSelected
                : visual.ExpandedNormal;
        }

        // The label-file quick buttons and their dividers need the expanded pane's width; in the
        // narrow rail they would bury the buttons beneath them under a scroll.
        var footerQuickButtonsVisibility = isCompact
            ? Visibility.Collapsed
            : Visibility.Visible;
        PrimaryLabelButtonsNavItem.Visibility = footerQuickButtonsVisibility;
        PrimaryLabelButtonsTopSeparator.Visibility = footerQuickButtonsVisibility;
        PrimaryLabelButtonsBottomSeparator.Visibility = footerQuickButtonsVisibility;
    }

    private void NavView_PaneStateChanged(NavigationView sender, object args)
    {
        UpdateNavigationButtonVisuals();
    }

    private void NavView_SelectionVisualsChanged(
        NavigationView sender,
        NavigationViewSelectionChangedEventArgs args
    )
    {
        UpdateNavigationButtonVisuals();
    }
}
