using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Builds the printable documents behind the Print Labels document modals and opens the shared print preview.
/// </summary>
public interface IService_LabelPrinting_PrintDocuments
{
    /// <summary>Loads the enabled lot-marking part numbers for the Heat / Lot Management modal picker.</summary>
    /// <returns>The ordered part numbers, or the read failure.</returns>
    Task<Model_Dao_Result<List<string>>> LoadHeatLotPartOptionsAsync();

    /// <summary>Loads the non-inventoried part groups for the Non-Inventoried Book modal checklist.</summary>
    /// <returns>The type groups and their entries, or the read failure.</returns>
    Task<Model_Dao_Result<List<Model_Tool_DunnageBook_TypeGroup>>> LoadDunnageBookGroupsAsync();

    /// <summary>Builds the End of Day Report and opens the shared print preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewEndOfDayReportAsync(
        Model_PrintLabels_EndOfDayReportInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Runs the delivery schedule search and opens the schedule preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewDeliveryScheduleAsync(
        Model_PrintLabels_DeliveryScheduleInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Loads analytics and opens the analytics report preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewReceivingAnalyticsAsync(
        Model_PrintLabels_ReceivingAnalyticsInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Loads board cards and opens the Stock &amp; Supply Report part dossier preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewPartDossierAsync(
        Model_PrintLabels_PartDossierInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Loads board cards and opens the Stock &amp; Supply Transaction Sheet preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewTransactionSheetAsync(
        Model_PrintLabels_TransactionSheetInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Loads the lot ledger and opens the Heat / Lot Management Report preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewHeatLotReportAsync(
        Model_PrintLabels_HeatLotInput input,
        IntPtr ownerWindowHandle
    );

    /// <summary>Builds the Non-Inventoried Book and opens the shared print preview.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="ownerWindowHandle">The main window the preview is centred on.</param>
    /// <returns>The print job result.</returns>
    Task<Model_PrintJobResult> PreviewNonInventoriedBookAsync(
        Model_PrintLabels_BookInput input,
        IntPtr ownerWindowHandle
    );
}
