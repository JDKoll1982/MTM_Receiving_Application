using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Automation;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;

namespace MTM_Receiving_Application;

/// <summary>
/// Builds the navigation-pane buttons from the artwork under Assets/Icons/Navigation and swaps
/// each one between its compact 1:1 tile (pane closed) and its expanded 1:1 tile (pane open).
/// The label and description are real text so the shell can shrink them when the window narrows
/// the open pane, and the artwork carries no words of its own in either state.
/// </summary>
public sealed partial class MainWindow
{
    private const string NavigationArtworkRoot = "ms-appx:///Assets/Icons/Navigation/";
    private const string NavigationArtworkFolder = "Assets/Icons/Navigation";
    private const string SettingsArtworkPrefix = "settings/";
    private const string SettingsNavigationImageKey = "11-settings";
    private const double NavigationCompactTileSize = 72;
    private const double NavigationExpandedArtSize = 54;
    private const double NavigationExpandedColumnSpacing = 8;
    private const double NavigationExpandedPadding = 4;

    private sealed record NavigationButtonDefinition(
        string Tag,
        string Label,
        string Description,
        string ImageKey,
        string ArtworkPrefix = ""
    );

    private sealed class NavigationButtonVisual
    {
        public required NavigationViewItem Item { get; init; }
        public required Image CompactImage { get; init; }
        public required Image ExpandedImage { get; init; }
        public required Grid ExpandedPanel { get; init; }
        public required TextBlock LabelTextBlock { get; init; }
        public required TextBlock DescriptionTextBlock { get; init; }
        public required string ImageKey { get; init; }
        public required string ArtworkPrefix { get; init; }
        public required BitmapImage CompactNormal { get; set; }
        public required BitmapImage CompactSelected { get; set; }
        public required BitmapImage ExpandedNormal { get; set; }
        public required BitmapImage ExpandedSelected { get; set; }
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

    private static readonly NavigationButtonDefinition[] s_settingsNavigationDefinitions =
    [
        new("CoreSettingsHub", "Core Settings", "Users, theme, search, and shared paths", "01-core-settings", SettingsArtworkPrefix),
        new("ReceivingSettingsHub", "Receiving Navigation", "Receiving module preferences", "02-receiving-navigation", SettingsArtworkPrefix),
        new("DunnageSettingsHub", "Non-Inventoried Labels Navigation", "Non-inventoried labels preferences", "03-non-inventoried-labels-navigation", SettingsArtworkPrefix),
        new("ReportingSettingsHub", "Reporting Navigation", "Reporting module preferences", "04-reporting-navigation", SettingsArtworkPrefix),
        new("VolvoSettingsHub", "Volvo Navigation", "Volvo module preferences", "05-volvo-navigation", SettingsArtworkPrefix),
    ];

    private readonly List<NavigationButtonVisual> _navigationButtonVisuals = [];
    private NavigationButtonVisual? _settingsNavigationVisual;
    private Grid? _settingsNavigationContentRoot;
    private bool _navigationArtworkPreloadStarted;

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

    private NavigationViewItem CreateSettingsNavigationItem(string tag)
    {
        var definition = s_settingsNavigationDefinitions.First(item => item.Tag == tag);
        var item = new NavigationViewItem
        {
            Margin = new Thickness(0, 0, 0, 4),
            Tag = definition.Tag,
        };
        var visual = CreateNavigationButtonVisual(definition, item);
        item.Icon = null;
        item.Content = BuildNavigationButtonContent(visual);
        AutomationProperties.SetName(item, definition.Label);
        _navigationButtonVisuals.Add(visual);
        return item;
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
            Width = NavigationExpandedArtSize,
            Height = NavigationExpandedArtSize,
            VerticalAlignment = VerticalAlignment.Center,
            Stretch = Stretch.Uniform,
        };

        var expandedPanel = new Grid
        {
            MinHeight = NavigationExpandedArtSize + (NavigationExpandedPadding * 2),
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

        var labelTextBlock = new TextBlock
        {
            Text = definition.Label,
            FontSize = (double)Application.Current.Resources["FontSizeBody"],
            FontWeight = FontWeights.SemiBold,
            TextWrapping = TextWrapping.NoWrap,
        };
        var descriptionTextBlock = new TextBlock
        {
            Text = definition.Description,
            FontSize = (double)Application.Current.Resources["FontSizeCaptionLarge"],
            Opacity = 0.75,
            TextWrapping = TextWrapping.NoWrap,
        };
        var textBlock = new StackPanel
        {
            Orientation = Orientation.Vertical,
            Children = { labelTextBlock, descriptionTextBlock },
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
            LabelTextBlock = labelTextBlock,
            DescriptionTextBlock = descriptionTextBlock,
            ImageKey = definition.ImageKey,
            ArtworkPrefix = definition.ArtworkPrefix,
            CompactNormal = LoadNavigationArtwork($"{definition.ArtworkPrefix}compact/{definition.ImageKey}.png"),
            CompactSelected = LoadNavigationArtwork($"{definition.ArtworkPrefix}compact/selected/{definition.ImageKey}.png"),
            ExpandedNormal = LoadNavigationArtwork($"{definition.ArtworkPrefix}expanded/{definition.ImageKey}.png"),
            ExpandedSelected = LoadNavigationArtwork($"{definition.ArtworkPrefix}expanded/selected/{definition.ImageKey}.png"),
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

    private void EnsureSettingsNavigationVisual(NavigationViewItem settingsItem)
    {
        if (
            _settingsNavigationVisual is not null
            && ReferenceEquals(_settingsNavigationVisual.Item, settingsItem)
        )
        {
            ReattachSettingsNavigationContent(settingsItem);
            return;
        }

        if (_settingsNavigationVisual is not null)
        {
            _navigationButtonVisuals.Remove(_settingsNavigationVisual);
        }

        var definition = new NavigationButtonDefinition(
            "Settings",
            "Settings",
            "Adjust application preferences",
            SettingsNavigationImageKey
        );
        var visual = CreateNavigationButtonVisual(definition, settingsItem);
        var contentRoot = BuildNavigationButtonContent(visual);
        settingsItem.Icon = null;
        settingsItem.Content = contentRoot;
        _settingsNavigationVisual = visual;
        _settingsNavigationContentRoot = contentRoot;
        _navigationButtonVisuals.Add(visual);

        if (_navigationArtworkPreloadStarted)
        {
            _ = PreloadNavigationArtworkForVisualAsync(visual);
        }

        UpdateNavigationButtonVisuals();
    }

    private void ReattachSettingsNavigationContent(NavigationViewItem settingsItem)
    {
        if (
            _settingsNavigationContentRoot is null
            || ReferenceEquals(settingsItem.Content, _settingsNavigationContentRoot)
        )
        {
            return;
        }

        settingsItem.Icon = null;
        settingsItem.Content = _settingsNavigationContentRoot;
        UpdateNavigationButtonVisuals();
    }

    private void UpdateSettingsNavigationText(bool isSettingsMode)
    {
        if (_settingsNavigationVisual is not null)
        {
            var label = isSettingsMode ? "Return" : "Settings";
            var description = isSettingsMode
                ? "Go back to the application"
                : "Adjust application preferences";
            _settingsNavigationVisual.LabelTextBlock.Text = label;
            _settingsNavigationVisual.DescriptionTextBlock.Text = description;
            AutomationProperties.SetName(_settingsNavigationVisual.Item, label);
        }
    }

    // Preloads every variant so the first pane toggle or selection swaps to an already-decoded image.
    private async Task PreloadNavigationArtworkAsync()
    {
        if (_navigationArtworkPreloadStarted)
        {
            return;
        }

        _navigationArtworkPreloadStarted = true;
        foreach (var visual in _navigationButtonVisuals.ToArray())
        {
            await PreloadNavigationArtworkForVisualAsync(visual);
        }

        UpdateNavigationButtonVisuals();
    }

    private async Task PreloadNavigationArtworkForVisualAsync(NavigationButtonVisual visual)
    {
        var prefix = visual.ArtworkPrefix;
        var imageKey = visual.ImageKey;
        visual.CompactNormal = await LoadNavigationArtworkFromFileAsync(
            $"{prefix}compact/{imageKey}.png"
        );
        visual.CompactSelected = await LoadNavigationArtworkFromFileAsync(
            $"{prefix}compact/selected/{imageKey}.png"
        );
        visual.ExpandedNormal = await LoadNavigationArtworkFromFileAsync(
            $"{prefix}expanded/{imageKey}.png"
        );
        visual.ExpandedSelected = await LoadNavigationArtworkFromFileAsync(
            $"{prefix}expanded/selected/{imageKey}.png"
        );
        UpdateNavigationButtonVisuals();
    }

    private static async Task<BitmapImage> LoadNavigationArtworkFromFileAsync(string relativePath)
    {
        var filePath = Path.Combine(
            AppContext.BaseDirectory,
            NavigationArtworkFolder,
            relativePath.Replace('/', Path.DirectorySeparatorChar)
        );
        var bytes = await File.ReadAllBytesAsync(filePath);
        using var stream = new MemoryStream(bytes);
        using var randomAccessStream = stream.AsRandomAccessStream();
        var bitmap = new BitmapImage();
        await bitmap.SetSourceAsync(randomAccessStream);
        return bitmap;
    }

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

        if (_settingsNavigationVisual is not null)
        {
            _settingsNavigationVisual.Item.MinHeight = isCompact
                ? NavigationCompactTileSize
                : NavigationExpandedArtSize + (NavigationExpandedPadding * 2);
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
