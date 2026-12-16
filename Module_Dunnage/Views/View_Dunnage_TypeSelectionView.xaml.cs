using System;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Shared.Views.Controls;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

/// <summary>
/// UserControl for Dunnage Type Selection view with a responsive 3x3 paginated grid.
/// </summary>
public sealed partial class View_dunnage_typeselectionView : UserControl
{
    public ViewModel_dunnage_typeselection ViewModel { get; }

    private readonly IService_Focus _focusService;

    public View_dunnage_typeselectionView()
    {
        ViewModel = App.GetService<ViewModel_dunnage_typeselection>();
        _focusService = App.GetService<IService_Focus>();
        InitializeComponent();

        _focusService.AttachFocusOnVisibility(this);
        CardAreaHost.SizeChanged += OnCardAreaHostSizeChanged;
    }

    private async void OnLoaded(object sender, Microsoft.UI.Xaml.RoutedEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine("dunnage_typeselectionView: OnLoaded called");
        await ViewModel.InitializeAsync();
        UpdateSquareGridSize();
    }

    private void OnCardAreaHostSizeChanged(
        object sender,
        Microsoft.UI.Xaml.SizeChangedEventArgs e
    )
    {
        UpdateSquareGridSize();
    }

    /// <summary>
    /// Keeps the 3x3 UniformGrid square so every card stays 1:1 at any window size.
    /// </summary>
    private void UpdateSquareGridSize()
    {
        var side = Math.Floor(Math.Min(CardAreaHost.ActualWidth, CardAreaHost.ActualHeight));
        if (side <= 0)
        {
            return;
        }

        TypeGridView.Width = side;
        TypeGridView.Height = side;
    }

    private async void TypeCard_ItemClick(object sender, ItemClickEventArgs e)
    {
        if (Control_Shared_ClickToEnlargeImage.IsShiftKeyDown())
        {
            return;
        }

        if (e.ClickedItem is Model_DunnageType type)
        {
            await ViewModel.SelectTypeCommand.ExecuteAsync(type);
        }
    }

    private void TypePagerControl_SelectedIndexChanged(
        DevWinUI.PagerControl sender,
        DevWinUI.PagerControlSelectedIndexChangedEventArgs args
    )
    {
        ViewModel.GoToPageIndex(args.NewPageIndex);
    }
}
