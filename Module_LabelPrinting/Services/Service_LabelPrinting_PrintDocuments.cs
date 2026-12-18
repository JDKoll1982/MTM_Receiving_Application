using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Builds the Reporting and ShipRec Tools documents from the modal inputs and opens the shared print preview.
/// </summary>
public sealed class Service_LabelPrinting_PrintDocuments : IService_LabelPrinting_PrintDocuments
{
    private const string DefaultWarehouseCode = "002";

    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;
    private readonly IService_Reporting _reportingService;
    private readonly IService_ReportingSettings _reportingSettings;
    private readonly IService_Tool_DeliverySchedule _deliveryScheduleService;
    private readonly IService_Tool_ReceivingAnalytics _receivingAnalyticsService;
    private readonly IService_Tool_MaterialAvailabilityBoard _materialAvailabilityService;
    private readonly IService_SharedLocationRange _locationRangeService;
    private readonly IService_Tool_LotMarking _lotMarkingService;
    private readonly IService_ShipRecToolsSettings _shipRecToolsSettings;
    private readonly IService_Tool_DunnageBook _dunnageBookService;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_SearchTokenService? _searchTokenService;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the document service.</summary>
    /// <param name="printPreviewLauncher">Opens the shared print preview.</param>
    /// <param name="reportingService">Loads the Reporting areas.</param>
    /// <param name="reportingSettings">Reads the saved Reporting preview settings.</param>
    /// <param name="deliveryScheduleService">Runs the Delivery Schedule search.</param>
    /// <param name="receivingAnalyticsService">Loads Receiving Analytics and stats.</param>
    /// <param name="materialAvailabilityService">Loads Stock &amp; Supply board cards.</param>
    /// <param name="locationRangeService">Expands a location range.</param>
    /// <param name="lotMarkingService">Loads the lot ledger.</param>
    /// <param name="shipRecToolsSettings">Reads the saved lot-list preferences.</param>
    /// <param name="dunnageBookService">Builds the Non-Inventoried Book.</param>
    /// <param name="receivingSettings">Reads the saved part-number padding rules.</param>
    /// <param name="searchTokenService">Splits multi-term search text with the user's delimiter.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelPrinting_PrintDocuments(
        IService_SharedPrintPreviewLauncher printPreviewLauncher,
        IService_Reporting reportingService,
        IService_ReportingSettings reportingSettings,
        IService_Tool_DeliverySchedule deliveryScheduleService,
        IService_Tool_ReceivingAnalytics receivingAnalyticsService,
        IService_Tool_MaterialAvailabilityBoard materialAvailabilityService,
        IService_SharedLocationRange locationRangeService,
        IService_Tool_LotMarking lotMarkingService,
        IService_ShipRecToolsSettings shipRecToolsSettings,
        IService_Tool_DunnageBook dunnageBookService,
        IService_ReceivingSettings receivingSettings,
        IService_SearchTokenService? searchTokenService,
        IService_LoggingUtility logger
    )
    {
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));
        _reportingService =
            reportingService ?? throw new ArgumentNullException(nameof(reportingService));
        _reportingSettings =
            reportingSettings ?? throw new ArgumentNullException(nameof(reportingSettings));
        _deliveryScheduleService =
            deliveryScheduleService
            ?? throw new ArgumentNullException(nameof(deliveryScheduleService));
        _receivingAnalyticsService =
            receivingAnalyticsService
            ?? throw new ArgumentNullException(nameof(receivingAnalyticsService));
        _materialAvailabilityService =
            materialAvailabilityService
            ?? throw new ArgumentNullException(nameof(materialAvailabilityService));
        _locationRangeService =
            locationRangeService ?? throw new ArgumentNullException(nameof(locationRangeService));
        _lotMarkingService =
            lotMarkingService ?? throw new ArgumentNullException(nameof(lotMarkingService));
        _shipRecToolsSettings =
            shipRecToolsSettings ?? throw new ArgumentNullException(nameof(shipRecToolsSettings));
        _dunnageBookService =
            dunnageBookService ?? throw new ArgumentNullException(nameof(dunnageBookService));
        _receivingSettings =
            receivingSettings ?? throw new ArgumentNullException(nameof(receivingSettings));
        _searchTokenService = searchTokenService;
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<List<string>>> LoadHeatLotPartOptionsAsync()
    {
        var result = await _lotMarkingService.GetEnabledPartsAsync();
        if (!result.IsSuccess || result.Data is null)
        {
            return MTM_Receiving_Application.Module_Core.Models.Core.Model_Dao_Result_Factory.Failure<List<string>>(
                result.ErrorMessage ?? "The enabled part list could not be loaded."
            );
        }

        var parts = result
            .Data.Where(part => part.IsEnabled)
            .Select(part => part.PartId)
            .Where(partId => string.IsNullOrWhiteSpace(partId) is false)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .OrderBy(partId => partId, StringComparer.OrdinalIgnoreCase)
            .ToList();

        return MTM_Receiving_Application.Module_Core.Models.Core.Model_Dao_Result_Factory.Success(
            parts
        );
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<List<Model_Tool_DunnageBook_TypeGroup>>> LoadDunnageBookGroupsAsync()
    {
        var result = await _dunnageBookService.LoadDunnageGroupsAsync();
        if (!result.IsSuccess || result.Data is null)
        {
            return MTM_Receiving_Application.Module_Core.Models.Core.Model_Dao_Result_Factory.Failure<List<Model_Tool_DunnageBook_TypeGroup>>(
                result.ErrorMessage ?? "The non-inventoried parts could not be loaded."
            );
        }

        return MTM_Receiving_Application.Module_Core.Models.Core.Model_Dao_Result_Factory.Success(
            result.Data
        );
    }

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewEndOfDayReportAsync(
        Model_PrintLabels_EndOfDayReportInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "End of Day Report",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateEndOfDay(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var start = input.StartDate!.Value.Date;
                var end = input.EndDate!.Value.Date;
                var sections = new List<Model_ReportSection>();

                if (input.IncludeReceiving)
                {
                    var result = await _reportingService.GetReceivingHistoryAsync(start, end);
                    if (!result.IsSuccess)
                    {
                        return Refused(result.ErrorMessage ?? "Could not load receiving history.");
                    }

                    sections.Add(
                        new Model_ReportSection
                        {
                            ModuleName = "Receiving",
                            Title = $"Receiving Activity for {start:MM/dd/yyyy} - {end:MM/dd/yyyy}",
                            Rows = new System.Collections.ObjectModel.ObservableCollection<Model_ReportRow>(
                                result.Data ?? []
                            ),
                        }
                    );
                }

                if (input.IncludeDunnage)
                {
                    var result = await _reportingService.GetDunnageHistoryAsync(start, end);
                    if (!result.IsSuccess)
                    {
                        return Refused(
                            result.ErrorMessage ?? "Could not load non-inventoried history."
                        );
                    }

                    sections.Add(
                        new Model_ReportSection
                        {
                            ModuleName = "Dunnage",
                            Title = $"Non-Inventoried Activity for {start:MM/dd/yyyy} - {end:MM/dd/yyyy}",
                            Rows = new System.Collections.ObjectModel.ObservableCollection<Model_ReportRow>(
                                result.Data ?? []
                            ),
                        }
                    );
                }

                if (input.IncludeVolvo)
                {
                    var result = await _reportingService.GetVolvoHistoryAsync(start, end);
                    if (!result.IsSuccess)
                    {
                        return Refused(result.ErrorMessage ?? "Could not load Volvo history.");
                    }

                    sections.Add(
                        new Model_ReportSection
                        {
                            ModuleName = "Volvo",
                            Title = $"Volvo Activity for {start:MM/dd/yyyy} - {end:MM/dd/yyyy}",
                            Rows = new System.Collections.ObjectModel.ObservableCollection<Model_ReportRow>(
                                result.Data ?? []
                            ),
                        }
                    );
                }

                if (sections.All(section => section.Rows.Count == 0))
                {
                    return Refused("Nothing was recorded for the areas and dates you picked.");
                }

                Model_ReportingPreviewSettings? settings = null;
                try
                {
                    settings = await _reportingSettings.GetPreviewSettingsAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        $"Could not read the saved reporting preview settings: {ex.Message}",
                        nameof(Service_LabelPrinting_PrintDocuments)
                    );
                }

                var document = Helper_PrintLabels_Documents.CreateEndOfDayReportDocument(
                    $"End of Day Report for {start:MM/dd/yyyy} - {end:MM/dd/yyyy}",
                    sections,
                    settings
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewDeliveryScheduleAsync(
        Model_PrintLabels_DeliveryScheduleInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Delivery Schedule",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateDeliverySchedule(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var quickTokens =
                    _searchTokenService?.Split(input.QuickSearch)
                    ?? Helper_SearchTokens.Split(
                        input.QuickSearch,
                        Helper_SearchTokens.DefaultDelimiter
                    );
                List<Model_Tool_DeliveryScheduleLine> rows;

                if (quickTokens.Length <= 1)
                {
                    var result = await _deliveryScheduleService.SearchAsync(
                        BuildDeliveryScheduleFilter(input, quickOverride: null)
                    );
                    if (!result.IsSuccess || result.Data is null)
                    {
                        return Refused(
                            result.ErrorMessage
                                ?? "The delivery schedule search could not be completed."
                        );
                    }

                    rows = result.Data;
                }
                else
                {
                    var intersection = await SearchScheduleIntersectionAsync(input, quickTokens);
                    if (intersection is null)
                    {
                        return Refused("The delivery schedule search could not be completed.");
                    }

                    rows = intersection;
                }

                if (rows.Count == 0)
                {
                    return Refused("No receiving lines match your filters.");
                }

                var document = Helper_PrintLabels_Documents.CreateDeliveryScheduleDocument(
                    input.FromDate,
                    input.ToDate,
                    rows
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewReceivingAnalyticsAsync(
        Model_PrintLabels_ReceivingAnalyticsInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Receiving Analytics",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateReceivingAnalytics(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var filter = new Model_InforVisualReceivingAnalyticsFilter
                {
                    FromDate = input.FromDate!.Value.Date,
                    ToDate = input.ToDate!.Value.Date,
                    ScopeParts = input.ScopeParts,
                    ScopeCoils = input.ScopeCoils,
                    ScopeFlat = input.ScopeFlat,
                    ScopeOutside = input.ScopeOutside,
                    ScopeUninventoried = input.ScopeUninventoried,
                    MaxResults = 50000,
                };

                var result = await _receivingAnalyticsService.GetAnalyticsAsync(filter);
                if (!result.IsSuccess || result.Data is null)
                {
                    return Refused(
                        result.ErrorMessage ?? "The analytics data could not be loaded."
                    );
                }

                var points = input.IsIncoming ? result.Data.Forecast : result.Data.History;
                if (points.Count == 0)
                {
                    return Refused("No receiving data matches the selected filters.");
                }

                var stats = await _receivingAnalyticsService.ComputeStatsAsync(points);
                var document = Helper_PrintLabels_Documents.CreateReceivingAnalyticsDocument(
                    input,
                    points,
                    stats
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewPartDossierAsync(
        Model_PrintLabels_PartDossierInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Stock & Supply Report",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidatePartDossier(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var lookAheadDays = ResolveLookAheadDays(input.HighlightOption);
                var cards = new List<Model_Tool_MaterialAvailabilityCard>();
                string searchLabel;
                string searchTerm;

                if (input.SearchMode == Enum_PrintLabels_PartDossierSearchMode.LocationRange)
                {
                    var rangeResult = await _locationRangeService.ResolveRangeAsync(
                        input.RangeStart,
                        input.RangeStop,
                        DefaultWarehouseCode
                    );
                    if (!rangeResult.IsSuccess || rangeResult.Data is null)
                    {
                        return Refused(
                            rangeResult.ErrorMessage
                                ?? "The location range could not be resolved."
                        );
                    }

                    var range = rangeResult.Data;
                    if (range.Locations.Count == 0)
                    {
                        return Refused(
                            $"No locations exist between {range.StartLocation} and {range.StopLocation}."
                        );
                    }

                    foreach (var location in range.Locations)
                    {
                        var boardResult = await _materialAvailabilityService.GetBoardByLocationAsync(
                            location,
                            DefaultWarehouseCode,
                            lookAheadDays
                        );
                        if (!boardResult.IsSuccess || boardResult.Data is null)
                        {
                            return Refused(
                                boardResult.ErrorMessage
                                    ?? $"The board for location {location} could not be loaded."
                            );
                        }

                        cards.AddRange(boardResult.Data);
                    }

                    searchLabel = "Location Range";
                    searchTerm = $"{range.StartLocation} to {range.StopLocation}";
                }
                else if (input.SearchMode == Enum_PrintLabels_PartDossierSearchMode.Part)
                {
                    var paddingRules = await LoadPartNumberPaddingRulesAsync();
                    searchTerm = Helper_SharedPartNumberFormat.FormatOrPassThrough(
                        input.SearchTerm.Trim(),
                        paddingRules
                    );
                    searchLabel = "Part Number";
                    var boardResult = await _materialAvailabilityService.GetBoardByPartAsync(
                        searchTerm,
                        DefaultWarehouseCode,
                        lookAheadDays
                    );
                    if (!boardResult.IsSuccess || boardResult.Data is null)
                    {
                        return Refused(
                            boardResult.ErrorMessage
                                ?? "The material board for this part could not be loaded."
                        );
                    }

                    cards.AddRange(boardResult.Data);
                }
                else
                {
                    searchTerm = Helper_SharedLocationFormat.FormatOrPassThrough(
                        input.SearchTerm.Trim()
                    );
                    searchLabel = "Location";
                    var boardResult = await _materialAvailabilityService.GetBoardByLocationAsync(
                        searchTerm,
                        DefaultWarehouseCode,
                        lookAheadDays
                    );
                    if (!boardResult.IsSuccess || boardResult.Data is null)
                    {
                        return Refused(
                            boardResult.ErrorMessage
                                ?? "The material board for this location could not be loaded."
                        );
                    }

                    cards.AddRange(boardResult.Data);
                }

                if (cards.Count == 0)
                {
                    return Refused("No material cards were found for this search.");
                }

                var document = Helper_PrintLabels_Documents.CreatePartDossierDocument(
                    cards,
                    searchLabel,
                    searchTerm,
                    DefaultWarehouseCode,
                    input.HighlightOption
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewTransactionSheetAsync(
        Model_PrintLabels_TransactionSheetInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Stock & Supply Transaction Sheet",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateTransactionSheet(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var rangeResult = await _locationRangeService.ResolveRangeAsync(
                    input.RangeStart,
                    input.RangeStop,
                    DefaultWarehouseCode
                );
                if (!rangeResult.IsSuccess || rangeResult.Data is null)
                {
                    return Refused(
                        rangeResult.ErrorMessage ?? "The location range could not be resolved."
                    );
                }

                var range = rangeResult.Data;
                if (range.Locations.Count == 0)
                {
                    return Refused(
                        $"No locations exist between {range.StartLocation} and {range.StopLocation}."
                    );
                }

                var cards = new List<Model_Tool_MaterialAvailabilityCard>();
                foreach (var location in range.Locations)
                {
                    var boardResult = await _materialAvailabilityService.GetBoardByLocationAsync(
                        location,
                        DefaultWarehouseCode,
                        incomingWindowDays: null
                    );
                    if (!boardResult.IsSuccess || boardResult.Data is null)
                    {
                        return Refused(
                            boardResult.ErrorMessage
                                ?? $"The board for location {location} could not be loaded."
                        );
                    }

                    cards.AddRange(boardResult.Data);
                }

                if (cards.Count == 0)
                {
                    return Refused("No material cards were found in the location range.");
                }

                var today = DateTime.Today;
                var receiptStart =
                    input.ReceiptStart?.Date ?? input.ReceiptEnd?.Date ?? today;
                var receiptEnd =
                    input.ReceiptEnd?.Date ?? input.ReceiptStart?.Date ?? today;
                if (receiptStart > receiptEnd)
                {
                    (receiptStart, receiptEnd) = (receiptEnd, receiptStart);
                }

                IReadOnlyDictionary<string, int>? skidsOrPackages = null;
                try
                {
                    var countsResult =
                        await _materialAvailabilityService.GetReceivedLabelCountsAsync(
                            receiptStart,
                            receiptEnd
                        );
                    if (countsResult is { IsSuccess: true })
                    {
                        skidsOrPackages = countsResult.Data;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        $"Could not read received skid / package counts: {ex.Message}",
                        nameof(Service_LabelPrinting_PrintDocuments)
                    );
                }

                var document = Helper_PrintLabels_Documents.CreateTransactionSheetDocument(
                    cards,
                    $"{range.StartLocation} to {range.StopLocation}",
                    receiptStart,
                    receiptEnd,
                    skidsOrPackages
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewHeatLotReportAsync(
        Model_PrintLabels_HeatLotInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Heat / Lot Management Report",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateHeatLotReport(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                Model_Tool_LotMarkingFilter savedFilter;
                HashSet<string> visibleColumnKeys;
                try
                {
                    savedFilter = await _shipRecToolsSettings.GetLotMarkingListFilterAsync();
                    visibleColumnKeys =
                        await _shipRecToolsSettings.GetLotMarkingListVisibleColumnKeysAsync();
                }
                catch (Exception ex)
                {
                    _logger.LogWarning(
                        $"Could not read the saved lot-marking preferences: {ex.Message}",
                        nameof(Service_LabelPrinting_PrintDocuments)
                    );
                    savedFilter = Model_Tool_LotMarkingFilter.Default;
                    visibleColumnKeys = new HashSet<string>(
                        Model_Tool_LotMarkingColumnCatalog.DefaultVisibleKeys,
                        StringComparer.OrdinalIgnoreCase
                    );
                }

                if (visibleColumnKeys.Count == 0)
                {
                    visibleColumnKeys = new HashSet<string>(
                        Model_Tool_LotMarkingColumnCatalog.DefaultVisibleKeys,
                        StringComparer.OrdinalIgnoreCase
                    );
                }

                var filter = new Model_Tool_LotMarkingFilter(
                    input.FromDate?.Date,
                    input.ToDate?.Date,
                    savedFilter.SortField,
                    savedFilter.IsDescending
                );
                var searchText = string.IsNullOrWhiteSpace(input.SearchText)
                    ? null
                    : input.SearchText.Trim();
                var partId = string.IsNullOrWhiteSpace(input.PartId)
                    ? null
                    : input.PartId.Trim();

                var result = await _lotMarkingService.GetLedgerAsync(searchText, partId, filter);
                if (!result.IsSuccess || result.Data is null)
                {
                    return Refused(result.ErrorMessage ?? "The lot ledger could not be loaded.");
                }

                var rows = result.Data;
                if (rows.Count == 0)
                {
                    return Refused("No lots match the selected filters.");
                }

                var headerLines = new List<string>
                {
                    $"Printed: {DateTime.Now:yyyy-MM-dd HH:mm} · By: {Environment.UserName}",
                    $"Dates: {DescribeDateRange(input.FromDate, input.ToDate)} · Sorted by: "
                        + $"{Model_Tool_LotMarkingSortOption.FromField(savedFilter.SortField).DisplayName}"
                        + $" ({(savedFilter.IsDescending ? "highest first" : "lowest first")})",
                };

                if (searchText is not null)
                {
                    headerLines.Add($"Search: {searchText}");
                }

                if (partId is not null)
                {
                    headerLines.Add($"Part: {partId}");
                }

                headerLines.Add($"Lots on this sheet: {rows.Count}");

                var document = Helper_Tool_LotMarkingPrintDocument.Create(
                    rows,
                    visibleColumnKeys,
                    headerLines
                );

                return await ShowPreviewAsync(document, ownerWindowHandle);
            }
        );

    /// <inheritdoc />
    public Task<Model_PrintJobResult> PreviewNonInventoriedBookAsync(
        Model_PrintLabels_BookInput input,
        IntPtr ownerWindowHandle
    ) =>
        RunSafelyAsync(
            "Non-Inventoried Book",
            async () =>
            {
                ArgumentNullException.ThrowIfNull(input);

                var validation = Helper_PrintLabelsDocumentInputs.ValidateNonInventoriedBook(input);
                if (validation is not null)
                {
                    return Refused(validation);
                }

                var groupsResult = await _dunnageBookService.LoadDunnageGroupsAsync();
                if (!groupsResult.IsSuccess || groupsResult.Data is null)
                {
                    return Refused(
                        groupsResult.ErrorMessage ?? "The non-inventoried parts could not be loaded."
                    );
                }

                var selectedParts = new HashSet<string>(
                    input.SelectedPartIds,
                    StringComparer.OrdinalIgnoreCase
                );
                var groups = groupsResult.Data;
                foreach (var group in groups)
                {
                    foreach (var entry in group.Entries)
                    {
                        entry.IsSelected = selectedParts.Contains(entry.PartId);
                    }
                }

                var config = new Model_Tool_DunnageBook_Config
                {
                    CoverTitle = string.IsNullOrWhiteSpace(input.CoverTitle)
                        ? Model_Tool_DunnageBook_Config.DefaultCoverTitle
                        : input.CoverTitle.Trim(),
                    IncludeCoverPage = input.IncludeCoverPage,
                    IncludeTableOfContents = input.IncludeTableOfContents,
                };

                var bookResult = await _dunnageBookService.BuildBookAsync(groups, config);
                if (!bookResult.IsSuccess || bookResult.Data is null)
                {
                    return Refused(
                        bookResult.ErrorMessage ?? "The book could not be generated."
                    );
                }

                return await ShowPreviewAsync(bookResult.Data, ownerWindowHandle);
            }
        );

    /// <summary>Builds the same Delivery Schedule filter the tool builds.</summary>
    /// <param name="input">The modal inputs.</param>
    /// <param name="quickOverride">A single quick-search token, when intersecting several.</param>
    /// <returns>The filter for the service call.</returns>
    internal static Model_InforVisualDeliveryScheduleFilter BuildDeliveryScheduleFilter(
        Model_PrintLabels_DeliveryScheduleInput input,
        string? quickOverride
    )
    {
        var quick = (quickOverride ?? input.QuickSearch)?.Trim() ?? string.Empty;
        var hasQuick = quick.Length > 0;

        return new Model_InforVisualDeliveryScheduleFilter
        {
            FromDate = input.FromDate?.Date,
            ToDate = input.ToDate?.Date,
            PartSearch = hasQuick ? quick : (input.PartSearch ?? string.Empty).Trim(),
            PoSearch = hasQuick ? quick : (input.PoSearch ?? string.Empty).Trim(),
            SupplierSearch = hasQuick ? quick : (input.SupplierSearch ?? string.Empty).Trim(),
            CarrierSearch = hasQuick ? quick : (input.CarrierSearch ?? string.Empty).Trim(),
            SearchAll = hasQuick || input.SearchAll,
            ScopeParts = input.ScopeParts,
            ScopeCoils = input.ScopeCoils,
            ScopeFlat = input.ScopeFlat,
            ScopeOutside = input.ScopeOutside,
            ScopeUninventoried = input.ScopeUninventoried,
            ShowNearFilled = input.ShowNearFilled,
            NearFillPct = Helper_PrintLabelsDocumentInputs.ParseNearFillPercentage(
                input.NearFillPctText
            ),
            ShowOpen = input.ShowOpen,
            ShowClosed = input.ShowClosed,
            ShowOnTime = input.ShowOnTime,
            ShowLate = input.ShowLate,
            Today = DateTime.Today,
            MaxResults = 5000,
        };
    }

    private async Task<List<Model_Tool_DeliveryScheduleLine>?> SearchScheduleIntersectionAsync(
        Model_PrintLabels_DeliveryScheduleInput input,
        IReadOnlyList<string> quickTokens
    )
    {
        List<Model_Tool_DeliveryScheduleLine>? combined = null;
        HashSet<string>? sharedKeys = null;

        foreach (var token in quickTokens)
        {
            var result = await _deliveryScheduleService.SearchAsync(
                BuildDeliveryScheduleFilter(input, token)
            );
            if (!result.IsSuccess || result.Data is null)
            {
                return null;
            }

            var tokenKeys = result.Data.Select(GetScheduleRowKey).ToHashSet(StringComparer.Ordinal);
            if (sharedKeys is null)
            {
                sharedKeys = tokenKeys;
                combined = result.Data;
                continue;
            }

            sharedKeys.IntersectWith(tokenKeys);
            combined = combined!.Where(row => sharedKeys.Contains(GetScheduleRowKey(row))).ToList();
        }

        return combined ?? [];
    }

    private static string GetScheduleRowKey(Model_Tool_DeliveryScheduleLine row) =>
        $"{row.PoNumber}\u001f{row.PartNumber}\u001f{row.OrderDate?.Ticks}\u001f"
        + $"{row.PoDesiredDate?.Ticks}\u001f{row.PoPromiseDate?.Ticks}"
        + $"\u001f{row.LineDesiredDate?.Ticks}\u001f{row.LinePromiseDate?.Ticks}"
        + $"\u001f{row.DueDate?.Ticks}\u001f{row.Carrier}\u001f{row.OrderQty}\u001f"
        + $"{row.ReceivedQty}\u001f{row.RemainingQty}\u001f{row.PoStatus}\u001f"
        + $"{row.LineStatus}\u001f{row.ReceivedBy}\u001f{row.Category}\u001f"
        + $"{row.DeliveryState}\u001f{row.PoState}";

    private static int? ResolveLookAheadDays(string? highlightOption) =>
        string.Equals(highlightOption, "All", StringComparison.OrdinalIgnoreCase)
            ? null
            : int.TryParse(highlightOption, out var days) ? days
            : 30;

    private static string DescribeDateRange(DateTimeOffset? from, DateTimeOffset? to)
    {
        if (from is null && to is null)
        {
            return "All recorded dates";
        }

        var startText = from?.Date.ToString("MM/dd/yyyy") ?? "Start";
        var endText = to?.Date.ToString("MM/dd/yyyy") ?? "End";
        return $"{startText} to {endText}";
    }

    private async Task<IReadOnlyList<Model_SharedLookupPrefixPaddingRule>> LoadPartNumberPaddingRulesAsync()
    {
        try
        {
            if (
                await _receivingSettings.GetBoolAsync(
                    ReceivingSettingsKeys.PartNumberPadding.Enabled
                ) is false
            )
            {
                return (Model_SharedLookupPrefixPaddingRule[])[];
            }

            var rulesJson = await _receivingSettings.GetStringAsync(
                ReceivingSettingsKeys.PartNumberPadding.RulesJson
            );
            return Helper_SharedPartNumberFormat.ParseRules(rulesJson);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"Could not load the part-number padding rules: {ex.Message}",
                nameof(Service_LabelPrinting_PrintDocuments)
            );
            return (Model_SharedLookupPrefixPaddingRule[])[];
        }
    }

    private async Task<Model_PrintJobResult> ShowPreviewAsync(
        Model_PrintDocument document,
        IntPtr ownerWindowHandle
    )
    {
        var request = new Model_PrintPreviewRequest(
            document,
            PrintTypeCatalog.NormalPrintPaperKey,
            ownerWindowHandle
        );

        return await _printPreviewLauncher.ShowAsync(request);
    }

    private async Task<Model_PrintJobResult> RunSafelyAsync(
        string operation,
        Func<Task<Model_PrintJobResult>> action
    )
    {
        try
        {
            return await action();
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"{operation} failed: {ex.Message}",
                ex,
                nameof(Service_LabelPrinting_PrintDocuments)
            );
            return Refused($"{operation} could not be printed: {ex.Message}");
        }
    }

    private static Model_PrintJobResult Refused(string message) =>
        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            PrintTypeKey = PrintTypeCatalog.NormalPrintPaperKey,
            Outcome = Enum_PrintJobOutcome.Refused,
            Message = message,
        };
}
