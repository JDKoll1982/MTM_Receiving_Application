using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// ViewModel for the Material Availability incoming-material details dialog.
/// </summary>
public sealed partial class ViewModel_Dialog_MaterialAvailabilityIncomingDetails
    : ViewModel_Shared_Base
{
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }
    private readonly Model_Tool_MaterialAvailabilityCard _card;

    /// <summary>
    /// Supplies the window a print is parented to, set by the dialog so the preview belongs to it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    public ObservableCollection<Model_Tool_MaterialAvailabilityIncomingLine> Lines { get; }

    public string Heading => $"Incoming Material - {_card.PartId}";

    public string Subheading =>
        string.IsNullOrWhiteSpace(_card.PartDescription)
            ? _card.PartId
            : $"{_card.PartId} - {_card.PartDescription}";

    public string SummaryText =>
        $"Received {_card.IncomingRollup.ReceivedQtyDisplay} | Ordered {_card.IncomingRollup.OrderedQtyDisplay} | Remaining {_card.IncomingRollup.RemainingQtyDisplay}";

    public bool HasLines => Lines.Count > 0;

    public bool HasNoLines => !HasLines;

    public ViewModel_Dialog_MaterialAvailabilityIncomingDetails(
        Model_Tool_MaterialAvailabilityCard card,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher
    )
        : base(errorHandler, logger, notificationService)
    {
        _card = card ?? throw new ArgumentNullException(nameof(card));
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This report",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
        Lines = new ObservableCollection<Model_Tool_MaterialAvailabilityIncomingLine>(
            _card.IncomingLines
        );
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        var document =
            Helper_Tool_MaterialAvailabilityPrintDocument.CreateIncomingMaterialDetails(_card);

        // The dialog prints the board's document through the one preview; nothing is written to disk and
        // no browser is opened (FR-002, FR-017).
        var request = new Model_PrintPreviewRequest(
            document,
            document.PrintTypeKey,
            GetWindowHandle?.Invoke() ?? IntPtr.Zero
        );

        // The strip reports this job and keeps the request, so Print again re-sends it (FR-057, FR-059).
        var printResult = await PrintControl.SendAndReportAsync(request);

        if (printResult.Outcome == Module_Shared.Enums.Enum_PrintJobOutcome.Failed)
        {
            await _errorHandler.ShowUserErrorAsync(
                Helper_SharedPrintResultText.Describe(printResult),
                "Incoming Material Print",
                nameof(PrintAsync)
            );
        }
    }

    /// <summary>
    /// Prints from the strip: the surface's own print action, so the one control is where an operator prints
    /// from and the strip is where the outcome is read.
    /// </summary>
    /// <returns>The job's result.</returns>
    private async Task<Model_PrintJobResult> PrintFromControlAsync()
    {
        await PrintAsync();

        return PrintControl.Result
            ?? new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                Message = "Nothing was printed.",
            };
    }
}