using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The Print Labels directory page: five category groups that open each label's page, window,
/// dialog, or print flow, and hosts the location label pages.
/// </summary>
public sealed partial class View_LabelPrinting_OtherLabels : Page
{
    private const double TwoColumnBreakpoint = 1120;
    private const double HubSectionGap = 24;

    private readonly View_LabelPrinting_HomeLocation _homeLocationView;
    private bool _isHubLayoutNarrow;
    private bool _hasAppliedHubLayout;

    /// <summary>The page's view model.</summary>
    public ViewModel_LabelPrinting_OtherLabels ViewModel { get; }

    /// <summary>Creates the page and hosts each location label page.</summary>
    /// <param name="viewModel">The page's view model.</param>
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
        _homeLocationView = homeLocationView;
        InitializeComponent();

        RackLabelHost.Content = rackLabelView;
        HomeLocationHost.Content = homeLocationView;
        ViewModel.LocationTabRequested += OnLocationTabRequested;
        ViewModel.GetWindowHandle = GetOwnerWindowHandle;
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        HubColumns.SizeChanged -= OnHubColumnsSizeChanged;
        HubColumns.SizeChanged += OnHubColumnsSizeChanged;
        ApplyHubLayout(HubColumns.ActualWidth);
        await ViewModel.LoadGatesAsync();
    }

    private void OnUnloaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        HubColumns.SizeChanged -= OnHubColumnsSizeChanged;
    }

    private void OnHubColumnsSizeChanged(object sender, SizeChangedEventArgs e)
    {
        _ = sender;
        ApplyHubLayout(e.NewSize.Width);
    }

    private void ApplyHubLayout(double width)
    {
        if (double.IsNaN(width) || double.IsInfinity(width) || width <= 0)
        {
            return;
        }

        var useNarrowLayout = width < TwoColumnBreakpoint;
        if (_hasAppliedHubLayout && useNarrowLayout == _isHubLayoutNarrow)
        {
            return;
        }

        _hasAppliedHubLayout = true;
        _isHubLayoutNarrow = useNarrowLayout;

        if (useNarrowLayout)
        {
            Grid.SetRow(PrimaryGroups, 0);
            Grid.SetColumn(PrimaryGroups, 0);
            Grid.SetColumnSpan(PrimaryGroups, 2);
            Grid.SetRow(SecondaryGroups, 1);
            Grid.SetColumn(SecondaryGroups, 0);
            Grid.SetColumnSpan(SecondaryGroups, 2);
            HubColumns.ColumnSpacing = 0;
            HubColumns.RowSpacing = HubSectionGap;
            return;
        }

        Grid.SetRow(PrimaryGroups, 0);
        Grid.SetColumn(PrimaryGroups, 0);
        Grid.SetColumnSpan(PrimaryGroups, 1);
        Grid.SetRow(SecondaryGroups, 0);
        Grid.SetColumn(SecondaryGroups, 1);
        Grid.SetColumnSpan(SecondaryGroups, 1);
        HubColumns.ColumnSpacing = HubSectionGap;
        HubColumns.RowSpacing = 0;
    }

    private async void LabelButton_Click(object sender, RoutedEventArgs e)
    {
        if (sender is FrameworkElement { Tag: string key })
        {
            await ViewModel.HandleItemAsync(key);
        }
    }

    private void OnLocationTabRequested(object? sender, Enum_PrintLabels_LocationTab tab)
    {
        _ = sender;
        _homeLocationView.SelectTab(tab);
    }

    private static IntPtr GetOwnerWindowHandle() =>
        App.MainWindow is { } owner
            ? WinRT.Interop.WindowNative.GetWindowHandle(owner)
            : IntPtr.Zero;
}
