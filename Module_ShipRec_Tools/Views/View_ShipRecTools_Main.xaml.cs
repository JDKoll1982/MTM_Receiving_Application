using System;
using System.ComponentModel;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Views;

/// <summary>
/// Main container page for the ShipRec Tools module.
/// Hosts the tool selection screen and individual tool views using DI-injected sub-views.
/// </summary>
public sealed partial class View_ShipRecTools_Main : Page
{
    private readonly ViewModel_ShipRecTools_ToolSelection _toolSelectionViewModel;
    private readonly ViewModel_Tool_OutsideServiceHistory _outsideServiceHistoryViewModel;
    private readonly ViewModel_Tool_MaterialAvailabilityBoard _materialAvailabilityBoardViewModel;
    private readonly ViewModel_Tool_POLineSpecSearch _poLineSpecSearchViewModel;
    private readonly ViewModel_Tool_DunnageBook _dunnageBookViewModel;
    private readonly ViewModel_Tool_WeldedCoils _weldedCoilsViewModel;
    private readonly ViewModel_Tool_ReceivingAnalytics _receivingAnalyticsViewModel;
    private readonly ViewModel_Tool_DeliverySchedule _deliveryScheduleViewModel;
    private readonly ViewModel_Tool_LotMarking _lotMarkingViewModel;

    public ViewModel_ShipRecTools_Main ViewModel { get; }

    public View_ShipRecTools_Main(
        ViewModel_ShipRecTools_Main viewModel,
        View_ShipRecTools_ToolSelection toolSelectionView,
        View_Tool_OutsideServiceHistory outsideServiceHistoryView,
        View_Tool_MaterialAvailabilityBoard materialAvailabilityBoardView,
        View_Tool_POLineSpecSearch poLineSpecSearchView,
        View_Tool_DunnageBook dunnageBookView,
        View_Tool_WeldedCoils weldedCoilsView,
        View_Tool_ReceivingAnalytics receivingAnalyticsView,
        View_Tool_DeliverySchedule deliveryScheduleView,
        View_Tool_LotMarking lotMarkingView
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(toolSelectionView);
        ArgumentNullException.ThrowIfNull(outsideServiceHistoryView);
        ArgumentNullException.ThrowIfNull(materialAvailabilityBoardView);
        ArgumentNullException.ThrowIfNull(poLineSpecSearchView);
        ArgumentNullException.ThrowIfNull(dunnageBookView);
        ArgumentNullException.ThrowIfNull(weldedCoilsView);
        ArgumentNullException.ThrowIfNull(receivingAnalyticsView);
        ArgumentNullException.ThrowIfNull(deliveryScheduleView);
        ArgumentNullException.ThrowIfNull(lotMarkingView);

        ViewModel = viewModel;
        _toolSelectionViewModel = toolSelectionView.ViewModel;
        _outsideServiceHistoryViewModel = outsideServiceHistoryView.ViewModel;
        _materialAvailabilityBoardViewModel = materialAvailabilityBoardView.ViewModel;
        _poLineSpecSearchViewModel = poLineSpecSearchView.ViewModel;
        _dunnageBookViewModel = dunnageBookView.ViewModel;
        _weldedCoilsViewModel = weldedCoilsView.ViewModel;
        _receivingAnalyticsViewModel = receivingAnalyticsView.ViewModel;
        _deliveryScheduleViewModel = deliveryScheduleView.ViewModel;
        _lotMarkingViewModel = lotMarkingView.ViewModel;
        InitializeComponent();

        ToolSelectionHost.Content = toolSelectionView;
        OutsideServiceHistoryHost.Content = outsideServiceHistoryView;
        MaterialAvailabilityBoardHost.Content = materialAvailabilityBoardView;
        POLineSpecSearchHost.Content = poLineSpecSearchView;
        DunnageBookHost.Content = dunnageBookView;
        WeldedCoilsHost.Content = weldedCoilsView;
        ReceivingAnalyticsHost.Content = receivingAnalyticsView;
        DeliveryScheduleHost.Content = deliveryScheduleView;
        HeatLotManagementHost.Content = lotMarkingView;

        // Wire tool selection events to main ViewModel navigation
        toolSelectionView.ViewModel.ToolSelected += ViewModel.NavigateToTool;
        ViewModel.PropertyChanged += OnMainViewModelPropertyChanged;
        UpdateActiveViewStatus();
        Loaded += View_ShipRecTools_Main_Loaded;
    }

    private void View_ShipRecTools_Main_Loaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        ViewModel.ActivatePendingTool();
    }

    private void OnMainViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            e.PropertyName
            is nameof(ViewModel_ShipRecTools_Main.IsToolSelectionVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsOutsideServiceHistoryVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsMaterialAvailabilityBoardVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsPOLineSpecSearchVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsDunnageBookVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsWeldedCoilsVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsReceivingAnalyticsVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsDeliveryScheduleVisible)
                or nameof(ViewModel_ShipRecTools_Main.IsHeatLotManagementVisible)
        )
        {
            UpdateActiveViewStatus();
        }
    }

    private void UpdateActiveViewStatus()
    {
        if (ViewModel.IsToolSelectionVisible)
        {
            _toolSelectionViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsOutsideServiceHistoryVisible)
        {
            _outsideServiceHistoryViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsMaterialAvailabilityBoardVisible)
        {
            _materialAvailabilityBoardViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsPOLineSpecSearchVisible)
        {
            _poLineSpecSearchViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsDunnageBookVisible)
        {
            _dunnageBookViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsWeldedCoilsVisible)
        {
            _ = _weldedCoilsViewModel.ActivateViewAsync();
            return;
        }

        if (ViewModel.IsReceivingAnalyticsVisible)
        {
            _receivingAnalyticsViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsDeliveryScheduleVisible)
        {
            _deliveryScheduleViewModel.ActivateView();
            return;
        }

        if (ViewModel.IsHeatLotManagementVisible)
        {
            _ = _lotMarkingViewModel.ActivateViewAsync();
        }
    }
}
