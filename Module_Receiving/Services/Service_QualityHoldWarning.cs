using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// The single quality-hold policy for the receiving module: part classification, the initial hold
/// notice and the save-time acknowledgement. Manual Entry, Edit Mode and the workflow all delegate
/// here so classification, wording and styling cannot drift between entry modes.
/// </summary>
public class Service_QualityHoldWarning : IService_QualityHoldWarning
{
    private const string DefaultMockRestrictionType = "Quality Hold Required";
    private const string SheetRestrictionType = "Sheet Material - Quality Hold Required";
    private const string CoilRestrictionType = "Coil Material - Quality Hold Required";

    private readonly IService_AppSettings _appSettings;
    private readonly IService_InforVisualMockDataCatalog _mockDataCatalog;
    private readonly IService_Window _windowService;
    private readonly IService_LoggingUtility _logger;

    public Service_QualityHoldWarning(
        IService_AppSettings appSettings,
        IService_InforVisualMockDataCatalog mockDataCatalog,
        IService_Window windowService,
        IService_LoggingUtility logger,
        IService_ReceivingSettings receivingSettings
    )
    {
        _appSettings = appSettings;
        _mockDataCatalog = mockDataCatalog;
        _windowService = windowService;
        _logger = logger;
        ArgumentNullException.ThrowIfNull(receivingSettings);
    }

    /// <inheritdoc/>
    public string GetRestrictionType(string? partID)
    {
        if (string.IsNullOrWhiteSpace(partID))
        {
            return string.Empty;
        }

        var normalizedPartId = partID.Trim();

        if (TryGetMockRestrictionType(normalizedPartId, out var mockRestrictionType))
        {
            return mockRestrictionType;
        }

        if (normalizedPartId.Contains("MMFSR", StringComparison.OrdinalIgnoreCase))
        {
            return SheetRestrictionType;
        }

        if (normalizedPartId.Contains("MMCSR", StringComparison.OrdinalIgnoreCase))
        {
            return CoilRestrictionType;
        }

        return string.Empty;
    }

    /// <inheritdoc/>
    public bool IsRestrictedPart(string? partID)
    {
        return string.IsNullOrWhiteSpace(GetRestrictionType(partID)) is false;
    }

    /// <inheritdoc/>
    public async Task<bool> CheckAndWarnAsync(string? partID, Model_ReceivingLoad? load = null)
    {
        var restrictionType = GetRestrictionType(partID);
        if (string.IsNullOrWhiteSpace(restrictionType))
        {
            ClearHoldState(load);
            return true;
        }

        if (load is not null)
        {
            load.IsQualityHoldRequired = true;
            load.IsQualityHoldAcknowledged = false;
            load.QualityHoldRestrictionType = restrictionType;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            // The notice is information only; the save-time acknowledgement still guards the save
            // and refuses it whenever no dialog can be shown.
            _logger.LogError("Cannot show quality hold notice: XamlRoot is null");
            return true;
        }

        var acknowledged = await Helper_Receiving_QualityHoldDialog.ShowHoldNoticeAsync(
            xamlRoot,
            partID,
            restrictionType
        );

        // The notice never acknowledges the hold - the save-time acknowledgement is a separate step.
        _logger.LogInfo(
            $"Quality hold notice for part {partID}: {(acknowledged ? "Acknowledged" : "Cancelled")}"
        );

        return acknowledged;
    }

    /// <inheritdoc/>
    public async Task<bool> ConfirmBeforeSaveAsync(
        IReadOnlyList<Model_ReceivingLoad> loadsWithHolds
    )
    {
        ArgumentNullException.ThrowIfNull(loadsWithHolds);

        if (loadsWithHolds.Count == 0)
        {
            return true;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot is null)
        {
            _logger.LogError("Cannot show quality hold acknowledgement: XamlRoot is null");
            return false;
        }

        var confirmed = await Helper_Receiving_QualityHoldDialog.ShowAcknowledgementAsync(
            xamlRoot,
            loadsWithHolds
        );

        _logger.LogInfo(
            $"Quality hold acknowledgement for {loadsWithHolds.Count} load(s): {(confirmed ? "Confirmed" : "Cancelled")}"
        );

        return confirmed;
    }

    private static void ClearHoldState(Model_ReceivingLoad? load)
    {
        if (load is null)
        {
            return;
        }

        load.IsQualityHoldRequired = false;
        load.IsQualityHoldAcknowledged = false;
        load.QualityHoldRestrictionType = string.Empty;
    }

    private bool TryGetMockRestrictionType(string normalizedPartId, out string restrictionType)
    {
        restrictionType = string.Empty;

        try
        {
            if (_appSettings.GetUseInforVisualMockData() is false)
            {
                return false;
            }

            var catalog = _mockDataCatalog.GetCatalog();
            var mockPart =
                catalog.Parts.FirstOrDefault(part =>
                    string.Equals(part.PartID, normalizedPartId, StringComparison.OrdinalIgnoreCase)
                )
                ?? catalog
                    .PurchaseOrders.SelectMany(purchaseOrder => purchaseOrder.Parts)
                    .FirstOrDefault(part =>
                        string.Equals(
                            part.PartID,
                            normalizedPartId,
                            StringComparison.OrdinalIgnoreCase
                        )
                    );

            if (mockPart is null)
            {
                return false;
            }

            restrictionType = mockPart.RequiresQualityHold
                ? string.IsNullOrWhiteSpace(mockPart.QualityHoldRestrictionType)
                    ? DefaultMockRestrictionType
                    : mockPart.QualityHoldRestrictionType.Trim()
                : string.Empty;

            return true;
        }
        catch (Exception ex)
        {
            // An unavailable classification source must resolve the same way for both entry modes,
            // so fall back to the part-ID pattern below.
            _logger.LogWarning(
                $"Quality hold classification could not read mock data for {normalizedPartId}: {ex.Message}"
            );
            return false;
        }
    }
}
