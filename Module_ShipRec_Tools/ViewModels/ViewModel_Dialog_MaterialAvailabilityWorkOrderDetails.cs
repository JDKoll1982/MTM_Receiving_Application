using System;
using System.Collections.ObjectModel;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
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
using MTM_Receiving_Application.Module_ShipRec_Tools.Settings;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;

/// <summary>
/// ViewModel for the Material Availability work-order details dialog.
/// </summary>
public sealed partial class ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails
    : ViewModel_Shared_Base
{
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }
    private readonly Model_Tool_MaterialAvailabilityAssociatedPartRun _associatedRun;
    private readonly Model_Tool_MaterialAvailabilityFieldSettings _fieldSettings;

    [ObservableProperty]
    public partial bool IsShowingAllFields { get; set; }

    /// <summary>
    /// Supplies the window a print is parented to, set by the dialog so the preview belongs to it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    public ObservableCollection<Model_Tool_MaterialAvailabilityDetailSection> Sections { get; } =
    [];

    public string Heading => $"Work Order Details - {_associatedRun.WorkOrderDisplay}";

    public string Subheading =>
        $"{_associatedRun.AssociatedPartNumber} - {_associatedRun.AssociatedPartDescription}";

    public string RequiredPartsSummary => _associatedRun.RequiredPartsQuantityDisplay;

    public string EstimatedCoilUseSummary =>
        string.IsNullOrWhiteSpace(_associatedRun.NormalizedUsageUnitOfMeasure)
            ? _associatedRun.EstimatedCoilUseDisplay
            : $"{_associatedRun.EstimatedCoilUseDisplay} {_associatedRun.NormalizedUsageUnitOfMeasure}";

    public bool IsShowAllChipVisible => _fieldSettings.IsShowAllChipEnabled;

    public string ShowAllButtonText => IsShowingAllFields ? "Hide logic-only fields" : "Show all";

    public ViewModel_Dialog_MaterialAvailabilityWorkOrderDetails(
        Model_Tool_MaterialAvailabilityAssociatedPartRun associatedRun,
        Model_Tool_MaterialAvailabilityFieldSettings fieldSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher
    )
        : base(errorHandler, logger, notificationService)
    {
        _associatedRun = associatedRun ?? throw new ArgumentNullException(nameof(associatedRun));
        _fieldSettings = fieldSettings ?? throw new ArgumentNullException(nameof(fieldSettings));
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This report",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync
        );
        RebuildSections();
    }

    partial void OnIsShowingAllFieldsChanged(bool value)
    {
        OnPropertyChanged(nameof(ShowAllButtonText));
        RebuildSections();
    }

    [RelayCommand]
    private void ToggleShowAllFields()
    {
        if (!_fieldSettings.IsShowAllChipEnabled)
        {
            return;
        }

        IsShowingAllFields = !IsShowingAllFields;
    }

    [RelayCommand]
    private async Task PrintAsync()
    {
        var printSections = MaterialAvailabilityWorkOrderDetailBuilder.BuildPrintSections(
            _associatedRun,
            _fieldSettings
        );

        var document = Helper_Tool_MaterialAvailabilityPrintDocument.CreateWorkOrderDetails(
            _associatedRun,
            printSections
        );

        // The dialog prints through the one preview; nothing is written to disk and no browser is opened
        // (FR-002, FR-017).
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
                "Work Order Print",
                nameof(PrintAsync)
            );
        }
    }

    private void RebuildSections()
    {
        Sections.Clear();
        foreach (
            var section in MaterialAvailabilityWorkOrderDetailBuilder.BuildUiSections(
                _associatedRun,
                _fieldSettings,
                IsShowingAllFields
            )
        )
        {
            Sections.Add(section);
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