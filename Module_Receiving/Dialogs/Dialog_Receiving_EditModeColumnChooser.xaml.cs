using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.UI.Text;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using Windows.Foundation;

namespace MTM_Receiving_Application.Module_Receiving.Dialogs;

public sealed partial class Dialog_Receiving_EditModeColumnChooser : ContentDialog
{
    private static readonly (string Title, string[] Keys)[] s_groupDefinitions =
    [
        (
            "Part and receiving details",
            ["ReceivedDate", "PartType", "PartDescription", "UnitOfMeasure", "InitialLocation"]
        ),
        (
            "Purchase order details",
            [
                "PONumber",
                "POLineNumber",
                "QtyOrdered",
                "RemainingQuantity",
                "POVendor",
                "POStatus",
                "PODueDate",
                "IsNonPOItem",
            ]
        ),
        (
            "Packaging and traceability",
            [
                "WeightQuantity",
                "HeatLotNumber",
                "PackagesPerLoad",
                "PackageType",
                "WeightPerPackage",
            ]
        ),
        (
            "Quality hold",
            ["IsQualityHoldRequired", "IsQualityHoldAcknowledged", "QualityHoldRestrictionType"]
        ),
        ("Audit and ownership", ["UserId", "EmployeeNumber"]),
    ];

    private const double OneColumnBreakpoint = 620;
    private const double TwoColumnBreakpoint = 900;
    private const double DialogChromeWidth = 32;
    private const double DialogChromeHeight = 48;

    private readonly IReadOnlyList<Model_EditModeColumn> _columns;
    private readonly Dictionary<string, bool> _initialSelection;
    private readonly Dictionary<string, CheckBox> _checkBoxesByKey = new(
        StringComparer.OrdinalIgnoreCase
    );
    private readonly List<(Grid Grid, List<FrameworkElement> Options)> _groupLayouts = [];
    private int _columnCount = 3;

    public bool WasAccepted { get; private set; }

    public static int ResolveColumnCount(double availableWidthEpx)
    {
        if (double.IsNaN(availableWidthEpx) || availableWidthEpx < OneColumnBreakpoint)
        {
            return 1;
        }

        return availableWidthEpx < TwoColumnBreakpoint ? 2 : 3;
    }

    public static (double Width, double Height) ResolveDialogSize(
        double desiredWidthEpx,
        double desiredHeightEpx,
        double availableWidthEpx,
        double availableHeightEpx
    )
    {
        var width = Math.Min(Math.Max(desiredWidthEpx, 0), Math.Max(availableWidthEpx, 0));
        var height = Math.Min(Math.Max(desiredHeightEpx, 0), Math.Max(availableHeightEpx, 0));
        return (width, height);
    }

    public Dialog_Receiving_EditModeColumnChooser(IEnumerable<Model_EditModeColumn> columns)
    {
        ArgumentNullException.ThrowIfNull(columns);

        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);
        WasAccepted = false;

        _columns = columns.ToList();
        _initialSelection = _columns.ToDictionary(column => column.Key, column => column.IsVisible);

        AlwaysVisibleTextBlock.Text = BuildAlwaysVisibleText();
        BuildGroupedColumnOptions();
    }

    
    public void PrepareDialogSize()
    {
        if (XamlRoot is null)
        {
            return;
        }

        var availableWidth = Math.Max(0, XamlRoot.Size.Width - DialogChromeWidth);
        var availableHeight = Math.Max(0, XamlRoot.Size.Height - DialogChromeHeight);

        ApplyColumnCount(ResolveColumnCount(availableWidth));

        RootGrid.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));

        var (width, height) = ResolveDialogSize(
            RootGrid.DesiredSize.Width + DialogChromeWidth,
            RootGrid.DesiredSize.Height + DialogChromeHeight,
            availableWidth,
            availableHeight
        );

        MinWidth = 0;
        MinHeight = 0;
        MaxWidth = availableWidth;
        MaxHeight = height;
        Width = width;
    }

    private string BuildAlwaysVisibleText()
    {
        var alwaysVisibleLabels = _columns
            .Where(column => column.IsAlwaysVisible)
            .Select(column => GetColumnLabel(column.Key))
            .ToList();

        return alwaysVisibleLabels.Count == 0
            ? string.Empty
            : $"Always shown: {string.Join(", ", alwaysVisibleLabels)}.";
    }

    private void BuildGroupedColumnOptions()
    {
        var selectableColumns = _columns.Where(column => !column.IsAlwaysVisible).ToList();
        var columnsByKey = selectableColumns.ToDictionary(column => column.Key);
        var groupedKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var (title, keys) in s_groupDefinitions)
        {
            var groupColumns = keys.Where(columnsByKey.ContainsKey)
                .Select(key => columnsByKey[key])
                .ToList();

            if (groupColumns.Count == 0)
            {
                continue;
            }

            foreach (var key in keys)
            {
                groupedKeys.Add(key);
            }

            GroupsPanel.Children.Add(BuildGroupSection(title, groupColumns));
        }

        var uncategorizedColumns = selectableColumns
            .Where(column => !groupedKeys.Contains(column.Key))
            .ToList();

        if (uncategorizedColumns.Count > 0)
        {
            GroupsPanel.Children.Add(BuildGroupSection("Additional fields", uncategorizedColumns));
        }

        LayoutGroups(_columnCount);
    }

    private FrameworkElement BuildGroupSection(
        string title,
        IReadOnlyList<Model_EditModeColumn> columns
    )
    {
        var sectionPanel = new StackPanel { Spacing = 12 };

        var headerPanel = new StackPanel { Spacing = 4 };
        headerPanel.Children.Add(
            new TextBlock
            {
                Text = title,
                FontWeight = FontWeights.SemiBold,
                Style = (Style)Application.Current.Resources["SubtitleTextBlockStyle"],
            }
        );
        headerPanel.Children.Add(
            new TextBlock
            {
                Text = $"{columns.Count} selectable columns",
                Foreground = (Brush)Application.Current.Resources["TextFillColorSecondaryBrush"],
                Style = (Style)Application.Current.Resources["CaptionTextBlockStyle"],
            }
        );
        sectionPanel.Children.Add(headerPanel);

        var grid = new Grid { ColumnSpacing = 16, RowSpacing = 12 };
        var options = new List<FrameworkElement>();

        foreach (var column in columns)
        {
            var option = BuildOptionCell(column);
            options.Add(option);
            grid.Children.Add(option);
        }

        _groupLayouts.Add((grid, options));
        sectionPanel.Children.Add(grid);

        return new Border
        {
            Padding = new Thickness(18),
            Background = (Brush)
                Application.Current.Resources["CardBackgroundFillColorDefaultBrush"],
            BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(8),
            Child = sectionPanel,
        };
    }

    private void ApplyColumnCount(int columnCount)
    {
        columnCount = Math.Clamp(columnCount, 1, 3);
        if (columnCount == _columnCount && _groupLayouts.Count > 0)
        {
            return;
        }

        _columnCount = columnCount;
        LayoutGroups(columnCount);
    }

    private void LayoutGroups(int columnCount)
    {
        foreach (var (grid, options) in _groupLayouts)
        {
            LayoutGroupGrid(grid, options, columnCount);
        }
    }

    private static void LayoutGroupGrid(
        Grid grid,
        IReadOnlyList<FrameworkElement> options,
        int columnCount
    )
    {
        grid.ColumnDefinitions.Clear();
        for (var columnIndex = 0; columnIndex < columnCount; columnIndex++)
        {
            grid.ColumnDefinitions.Add(
                new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
            );
        }

        grid.RowDefinitions.Clear();
        for (var itemIndex = 0; itemIndex < options.Count; itemIndex++)
        {
            var rowIndex = itemIndex / columnCount;
            while (grid.RowDefinitions.Count <= rowIndex)
            {
                grid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
            }

            Grid.SetRow(options[itemIndex], rowIndex);
            Grid.SetColumn(options[itemIndex], itemIndex % columnCount);
        }
    }

    private FrameworkElement BuildOptionCell(Model_EditModeColumn column)
    {
        var label = GetColumnLabel(column.Key);

        var labelTextBlock = new TextBlock
        {
            Text = label,
            TextWrapping = TextWrapping.WrapWholeWords,
            FontWeight = FontWeights.Medium,
        };

        var checkBox = new CheckBox
        {
            IsChecked = column.IsVisible,
            Content = labelTextBlock,
            HorizontalAlignment = HorizontalAlignment.Stretch,
            VerticalAlignment = VerticalAlignment.Top,
            MinWidth = 0,
            Tag = column.Key,
        };

        _checkBoxesByKey[column.Key] = checkBox;

        return new Border
        {
            Padding = new Thickness(12),
            MinHeight = 56,
            Background = (Brush)Application.Current.Resources["LayerFillColorDefaultBrush"],
            BorderBrush = (Brush)Application.Current.Resources["CardStrokeColorDefaultBrush"],
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Child = checkBox,
        };
    }

    private static string GetColumnLabel(string key) =>
        key switch
        {
            "LoadNumber" => "Load Number",
            "ReceivedDate" => "Received Date",
            "PartID" => "Part ID",
            "PartType" => "Part Type",
            "PONumber" => "Purchase Order Number",
            "POLineNumber" => "Purchase Order Line",
            "WeightQuantity" => "Received Weight / Quantity",
            "HeatLotNumber" => "Heat / Lot Number",
            "InitialLocation" => "Initial Location",
            "RemainingQuantity" => "Remaining Quantity",
            "PackagesPerLoad" => "Packages per Load",
            "PackageType" => "Package Type",
            "WeightPerPackage" => "UOM per Package",
            "IsNonPOItem" => "Non-PO Item",
            "UserId" => "Created By User",
            "EmployeeNumber" => "Created By Employee Number",
            "IsQualityHoldRequired" => "Quality Hold Required",
            "IsQualityHoldAcknowledged" => "Quality Hold Acknowledged",
            "QualityHoldRestrictionType" => "Quality Hold Restriction",
            "PartDescription" => "Part Description",
            "UnitOfMeasure" => "Unit of Measure",
            "QtyOrdered" => "Quantity Ordered",
            "POVendor" => "Vendor",
            "POStatus" => "Purchase Order Status",
            "PODueDate" => "Purchase Order Due Date",
            _ => key,
        };

    private void ApplySelection()
    {
        foreach (Model_EditModeColumn column in _columns.Where(column => !column.IsAlwaysVisible))
        {
            if (_checkBoxesByKey.TryGetValue(column.Key, out CheckBox? checkBox))
            {
                column.IsVisible = checkBox.IsChecked == true;
            }
        }
    }

    private void SetAllCheckBoxes(bool isChecked)
    {
        foreach (var checkBox in _checkBoxesByKey.Values)
        {
            checkBox.IsChecked = isChecked;
        }
    }

    private void Dialog_Opened(ContentDialog sender, ContentDialogOpenedEventArgs args)
    {
        _ = sender;
        _ = args;
        PrepareDialogSize();

        if (XamlRoot is not null)
        {
            XamlRoot.Changed -= OnXamlRootChanged;
            XamlRoot.Changed += OnXamlRootChanged;
        }
    }

    private void Dialog_Closed(ContentDialog sender, ContentDialogClosedEventArgs args)
    {
        _ = sender;
        _ = args;

        if (XamlRoot is not null)
        {
            XamlRoot.Changed -= OnXamlRootChanged;
        }
    }

    private void OnXamlRootChanged(XamlRoot sender, XamlRootChangedEventArgs args)
    {
        _ = sender;
        _ = args;
        PrepareDialogSize();
    }

    private void OnFooterApplyButtonClick(object sender, RoutedEventArgs e)
    {
        ApplySelection();
        WasAccepted = true;
        Hide();
    }

    private void OnFooterCancelButtonClick(object sender, RoutedEventArgs e)
    {
        WasAccepted = false;
        Hide();
    }

    private void SelectAllButton_Click(object sender, RoutedEventArgs e)
    {
        SetAllCheckBoxes(true);
    }

    private void ClearAllButton_Click(object sender, RoutedEventArgs e)
    {
        SetAllCheckBoxes(false);
    }

    private void ResetButton_Click(object sender, RoutedEventArgs e)
    {
        foreach (var (key, initialValue) in _initialSelection)
        {
            if (_checkBoxesByKey.TryGetValue(key, out var checkBox))
            {
                checkBox.IsChecked = initialValue;
            }
        }
    }
}
