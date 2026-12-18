using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.Views;

/// <summary>
/// The Print Labels directory page: eight collapsible panels that open each label's page, window,
/// dialog, or print flow, and hosts the location label pages.
/// </summary>
public sealed partial class View_LabelPrinting_OtherLabels : Page
{
    private readonly View_LabelPrinting_HomeLocation _homeLocationView;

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
    }

    private async void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        await ViewModel.LoadGatesAsync();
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
