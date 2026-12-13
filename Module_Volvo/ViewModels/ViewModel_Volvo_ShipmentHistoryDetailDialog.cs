using System;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_Volvo.ViewModels;

/// <summary>
/// ViewModel for the Volvo shipment history detail dialog.
/// </summary>
public partial class ViewModel_Volvo_ShipmentHistoryDetailDialog : ViewModel_Shared_Base
{
    [ObservableProperty]
    public partial string WindowTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial Model_VolvoShipment Shipment { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_VolvoShipmentLine> Lines { get; set; } = new();

    [ObservableProperty]
    public partial string LineSummaryText { get; set; } = string.Empty;

    public bool HasLines => Lines.Count > 0;

    public ViewModel_Volvo_ShipmentHistoryDetailDialog(
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService) { }

    /// <summary>
    /// Loads the prepared dialog model into the ViewModel.
    /// </summary>
    /// <param name="dialogModel"></param>
    public void Initialize(Model_VolvoShipmentHistoryDetailDialog dialogModel)
    {
        ArgumentNullException.ThrowIfNull(dialogModel);

        WindowTitle = dialogModel.WindowTitle;
        Shipment = dialogModel.Shipment;
        Lines = new ObservableCollection<Model_VolvoShipmentLine>(dialogModel.Lines);
        LineSummaryText = $"{Lines.Count} part line{(Lines.Count == 1 ? string.Empty : "s")}";
        OnPropertyChanged(nameof(HasLines));
    }
}
