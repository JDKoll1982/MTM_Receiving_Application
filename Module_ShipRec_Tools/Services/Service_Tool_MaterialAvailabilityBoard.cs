using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Data;
using MTM_Receiving_Application.Module_ShipRec_Tools.Helpers;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_ShipRec_Tools.Services;

/// <summary>
/// Orchestrates read-only Infor Visual data into card models for the material availability board.
/// </summary>
public class Service_Tool_MaterialAvailabilityBoard : IService_Tool_MaterialAvailabilityBoard
{

    private static readonly Dictionary<string, string> s_usageUnitMap = new(
        StringComparer.OrdinalIgnoreCase
    )
    {
        ["EA"] = "Each",
        ["EACH"] = "Each",
        ["LB"] = "Pounds",
        ["LBS"] = "Pounds",
        ["FT"] = "Feet",
        ["IN"] = "Inches",
        ["KG"] = "Kilograms",
    };

    private readonly IService_InforVisual _inforVisual;
    private readonly IService_LoggingUtility _logger;
    private readonly Dao_Tool_MaterialAvailabilityReceipts _receiptsDao;

    public Service_Tool_MaterialAvailabilityBoard(
        IService_InforVisual inforVisual,
        IService_LoggingUtility logger,
        Dao_Tool_MaterialAvailabilityReceipts receiptsDao
    )
    {
        ArgumentNullException.ThrowIfNull(inforVisual);
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(receiptsDao);
        _inforVisual = inforVisual;
        _logger = logger;
        _receiptsDao = receiptsDao;
    }

    public async Task<
        Model_Dao_Result<List<Model_Tool_MaterialAvailabilityCard>>
    > GetBoardByLocationAsync(string locationId, string warehouseCode, int? incomingWindowDays)
    {
        _logger.LogInfo(
            $"Building material availability board for location '{locationId}' in warehouse '{warehouseCode}'"
        );

        var currentStockResult = await _inforVisual.GetMaterialAvailabilityCurrentStockAsync(
            locationId,
            null,
            warehouseCode
        );
        if (!currentStockResult.IsSuccess || currentStockResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                currentStockResult.ErrorMessage,
                currentStockResult.Exception
            );
        }

        var incomingSupplyResult = await _inforVisual.GetMaterialAvailabilityIncomingSupplyAsync(
            locationId,
            null,
            warehouseCode
        );
        if (!incomingSupplyResult.IsSuccess || incomingSupplyResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                incomingSupplyResult.ErrorMessage,
                incomingSupplyResult.Exception
            );
        }

        var associatedPartRunsResult =
            await _inforVisual.GetMaterialAvailabilityAssociatedPartRunsAsync(
                locationId,
                null,
                warehouseCode
            );
        if (!associatedPartRunsResult.IsSuccess || associatedPartRunsResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                associatedPartRunsResult.ErrorMessage,
                associatedPartRunsResult.Exception
            );
        }

        var cards = BuildCards(
            searchLocationId: locationId,
            requestedPart: null,
            incomingWindowDays: incomingWindowDays,
            currentStockRows: currentStockResult.Data,
            incomingSupplyRows: incomingSupplyResult.Data,
            associatedPartRuns: associatedPartRunsResult.Data
        );

        return Model_Dao_Result_Factory.Success(cards);
    }




    public async Task<
        Model_Dao_Result<List<Model_Tool_MaterialAvailabilityCard>>
    > GetBoardByPartAsync(string partId, string warehouseCode, int? incomingWindowDays)
    {
        _logger.LogInfo(
            $"Building material availability board for part '{partId}' in warehouse '{warehouseCode}'"
        );

        var partLookupResult = await _inforVisual.GetPartByIDAsync(partId);
        if (!partLookupResult.IsSuccess)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                partLookupResult.ErrorMessage,
                partLookupResult.Exception
            );
        }

        var currentStockResult = await _inforVisual.GetMaterialAvailabilityCurrentStockAsync(
            null,
            partId,
            warehouseCode
        );
        if (!currentStockResult.IsSuccess || currentStockResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                currentStockResult.ErrorMessage,
                currentStockResult.Exception
            );
        }

        var incomingSupplyResult = await _inforVisual.GetMaterialAvailabilityIncomingSupplyAsync(
            null,
            partId,
            warehouseCode
        );
        if (!incomingSupplyResult.IsSuccess || incomingSupplyResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                incomingSupplyResult.ErrorMessage,
                incomingSupplyResult.Exception
            );
        }

        var associatedPartRunsResult =
            await _inforVisual.GetMaterialAvailabilityAssociatedPartRunsAsync(
                null,
                partId,
                warehouseCode
            );
        if (!associatedPartRunsResult.IsSuccess || associatedPartRunsResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<List<Model_Tool_MaterialAvailabilityCard>>(
                associatedPartRunsResult.ErrorMessage,
                associatedPartRunsResult.Exception
            );
        }

        var cards = BuildCards(
            searchLocationId: null,
            requestedPart: partLookupResult.Data,
            incomingWindowDays: incomingWindowDays,
            currentStockRows: currentStockResult.Data,
            incomingSupplyRows: incomingSupplyResult.Data,
            associatedPartRuns: associatedPartRunsResult.Data
        );

        return Model_Dao_Result_Factory.Success(cards);
    }

    /// <summary>
    /// Builds the transaction sheet as one HTML document the browser can print, with the skids and packages
    /// received for the given dates.
    /// </summary>
    /// <param name="cards">The parts on the board.</param>
    /// <param name="locationId">The location the sheet is for.</param>
    /// <param name="receiptStartDate">The first receipt date the counts cover.</param>
    /// <param name="receiptEndDate">The last receipt date the counts cover.</param>
    /// <returns>The document, ready for a browser.</returns>
    public async Task<Model_Dao_Result<string>> BuildTransactionSheetHtmlAsync(
        IReadOnlyList<Model_Tool_MaterialAvailabilityCard> cards,
        string locationId,
        DateTime? receiptStartDate = null,
        DateTime? receiptEndDate = null
    )
    {
        try
        {
            ArgumentNullException.ThrowIfNull(cards);

            var (receiptStart, receiptEnd) = NormalizeReceiptDateRange(
                receiptStartDate,
                receiptEndDate
            );
            var receivedLabelCounts = await GetReceivedLabelCountsAsync(receiptStart, receiptEnd);
            var rangeLabel = FormatReceiptDateRange(receiptStart, receiptEnd);

            // The sheet is laid out in CSS and printed by the browser, so the paper is the design itself and
            // the application neither pages nor rasterises it.
            var html = Helper_Tool_MaterialAvailabilityTransactionSheet.BuildDocument(
                cards,
                locationId,
                receivedLabelCounts,
                rangeLabel
            );

            return Model_Dao_Result_Factory.Success(html);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Error building the material availability transaction sheet: {ex.Message}",
                ex
            );
            return Model_Dao_Result_Factory.Failure<string>(
                $"Failed to prepare the transaction sheet: {ex.Message}",
                ex
            );
        }
    }

    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchPartsAsync(
        string term
    )
    {
        return await _inforVisual.FuzzySearchPartsAsync(term);
    }

    public async Task<Model_Dao_Result<List<Model_FuzzySearchResult>>> FuzzySearchLocationsAsync(
        string term,
        string warehouseCode
    )
    {
        return await _inforVisual.FuzzySearchLocationsAsync(term, warehouseCode);
    }

    public async Task<Model_Dao_Result<bool>> PartExistsAsync(string partId)
    {
        return await _inforVisual.PartExistsAsync(partId);
    }

    public async Task<Model_Dao_Result<bool>> LocationExistsAsync(
        string locationId,
        string warehouseCode
    )
    {
        return await _inforVisual.LocationExistsAsync(locationId, warehouseCode);
    }

    private static List<Model_Tool_MaterialAvailabilityCard> BuildCards(
        string? searchLocationId,
        Model_InforVisualPart? requestedPart,
        int? incomingWindowDays,
        IReadOnlyList<Model_InforVisualMaterialLocationRow> currentStockRows,
        IReadOnlyList<Model_InforVisualIncomingSupplyRow> incomingSupplyRows,
        IReadOnlyList<Model_InforVisualAssociatedPartRunRow> associatedPartRuns
    )
    {
        var partIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var row in currentStockRows)
        {
            if (string.IsNullOrWhiteSpace(row.PartId) is false)
            {
                partIds.Add(row.PartId);
            }
        }

        foreach (var row in incomingSupplyRows)
        {
            if (string.IsNullOrWhiteSpace(row.PartId) is false)
            {
                partIds.Add(row.PartId);
            }
        }

        foreach (var row in associatedPartRuns)
        {
            if (string.IsNullOrWhiteSpace(row.InputPartNumber) is false)
            {
                partIds.Add(row.InputPartNumber);
            }
        }

        if (requestedPart is not null && string.IsNullOrWhiteSpace(requestedPart.PartID) is false)
        {
            partIds.Add(requestedPart.PartID);
        }

        var cards = new List<Model_Tool_MaterialAvailabilityCard>();

        foreach (var partId in partIds)
        {
            var partCurrentRows = currentStockRows
                .Where(row => string.Equals(row.PartId, partId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var partIncomingRows = incomingSupplyRows
                .Where(row => string.Equals(row.PartId, partId, StringComparison.OrdinalIgnoreCase))
                .ToList();
            var partAssociatedRuns = associatedPartRuns
                .Where(row =>
                    string.Equals(row.InputPartNumber, partId, StringComparison.OrdinalIgnoreCase)
                )
                .ToList();

            var currentLocations = partCurrentRows
                .OrderByDescending(row =>
                    string.IsNullOrWhiteSpace(searchLocationId) is false
                    && string.Equals(
                        row.LocationId,
                        searchLocationId,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                .ThenBy(row => row.LocationId, StringComparer.OrdinalIgnoreCase)
                .Select(row => new Model_Tool_MaterialAvailabilityLocation
                {
                    LocationId = row.LocationId,
                    Quantity = row.Quantity,
                    IsSearchLocation =
                        string.IsNullOrWhiteSpace(searchLocationId) is false
                        && string.Equals(
                            row.LocationId,
                            searchLocationId,
                            StringComparison.OrdinalIgnoreCase
                        ),
                })
                .ToList();

            var incomingPresentation = BuildIncomingPresentation(
                partIncomingRows,
                incomingWindowDays
            );
            var searchLocationQuantity = currentLocations
                .Where(location => location.IsSearchLocation)
                .Sum(location => location.Quantity);
            var totalPositiveQuantity = currentLocations.Sum(location => location.Quantity);
            var availableOnHandForJobs = currentLocations
                .Where(location => IsJobConsumableLocation(location.LocationId))
                .Sum(location => location.Quantity);
            var associatedPartPresentation = BuildAssociatedPartPresentation(
                partAssociatedRuns,
                incomingWindowDays,
                availableOnHandForJobs
            );
            var partDescription =
                partCurrentRows
                    .Select(row => row.PartDescription)
                    .Concat(partIncomingRows.Select(row => row.PartDescription))
                    .Concat(partAssociatedRuns.Select(row => row.InputPartDescription))
                    .Concat(
                        requestedPart is not null
                        && string.Equals(
                            requestedPart.PartID,
                            partId,
                            StringComparison.OrdinalIgnoreCase
                        )
                            ? new[] { requestedPart.Description }
                            : Array.Empty<string>()
                    )
                    .FirstOrDefault(description => string.IsNullOrWhiteSpace(description) is false)
                ?? string.Empty;

            var headerSummary =
                associatedPartPresentation.AssociatedPartRuns.Count > 0
                    ? associatedPartPresentation.SummaryText
                    : incomingPresentation.NextDateSummary;
            var headerSortBucket =
                associatedPartPresentation.AssociatedPartRuns.Count > 0
                    ? associatedPartPresentation.SortBucket
                    : incomingPresentation.SortBucket;
            var headerSortDate =
                associatedPartPresentation.AssociatedPartRuns.Count > 0
                    ? associatedPartPresentation.SortDate
                    : incomingPresentation.SortDate;

            cards.Add(
                new Model_Tool_MaterialAvailabilityCard
                {
                    PartId = partId,
                    PartDescription = partDescription,
                    SearchLocationId = searchLocationId ?? string.Empty,
                    QuantityInSearchLocation = searchLocationQuantity,
                    TotalPositiveQuantity = totalPositiveQuantity,
                    CurrentLocations = currentLocations,
                    IncomingRollup = incomingPresentation.Rollup,
                    IncomingLines = incomingPresentation.IncomingLines,
                    UpcomingDates = incomingPresentation.UpcomingDates,
                    HasConfirmedDelivery = incomingPresentation.EarliestConfirmedDate.HasValue,
                    ConfirmedDeliveryDisplay = FormatDeliveryDisplay(
                        "Confirmed",
                        incomingPresentation.EarliestConfirmedDate,
                        incomingWindowDays
                    ),
                    HasRequestedDelivery = incomingPresentation.EarliestRequestedDate.HasValue,
                    RequestedDeliveryDisplay = FormatDeliveryDisplay(
                        "Requested",
                        incomingPresentation.EarliestRequestedDate,
                        incomingWindowDays
                    ),
                    AssociatedPartRuns = associatedPartPresentation.AssociatedPartRuns,
                    NextDateSummary = headerSummary,
                    EarliestRelevantDate =
                        headerSortDate == DateTime.MaxValue ? null : headerSortDate,
                    SortBucket = headerSortBucket,
                    SortDate = headerSortDate,
                    IsExpanded = false,
                }
            );
        }

        return cards
            .OrderBy(card => card.SortBucket)
            .ThenBy(card => card.SortDate)
            .ThenBy(card => card.PartId, StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    private static IncomingPresentation BuildIncomingPresentation(
        IReadOnlyList<Model_InforVisualIncomingSupplyRow> partIncomingRows,
        int? incomingWindowDays
    )
    {
        var today = DateTime.Today;
        var horizon = today.AddDays(incomingWindowDays ?? 30);

        var qualifyingLines = new List<IncomingLinePresentation>();
        var qualifyingRollupRows = new List<Model_InforVisualIncomingSupplyRow>();

        foreach (var row in partIncomingRows)
        {
            if (row.IsBlanketOrder)
            {
                qualifyingRollupRows.Add(row);

                if (row.LineLastReceivedDate is DateTime lastReceivedDate)
                {
                    qualifyingLines.Add(
                        new IncomingLinePresentation(
                            row,
                            lastReceivedDate.Date,
                            "Last received on",
                            true,
                            IsConfirmed: false
                        )
                    );
                }

                // A blanket release frequently carries a promise or desired date without ever
                // having been received. Ignoring those dates left open blanket lines with a
                // balance and a real date showing no delivery date at all.
                var blanketDelivery = SelectBestIncomingDate(row);
                if (blanketDelivery.Date.HasValue)
                {
                    qualifyingLines.Add(blanketDelivery);
                }

                continue;
            }

            // Undated lines are kept so the detail dialog still shows the quantity source with a
            // "No delivery date on the PO" caption instead of dropping the purchase order.
            qualifyingRollupRows.Add(row);
            qualifyingLines.Add(SelectBestIncomingDate(row));
        }

        if (qualifyingRollupRows.Count == 0)
        {
            return IncomingPresentation.Empty;
        }

        var dateableLines = qualifyingLines.Where(line => line.Date.HasValue).ToList();

        // One entry per calendar date. Several lines can share a date under different labels, and
        // repeating the same date once per label made the printed date table hard to scan.
        var distinctDateLines = dateableLines
            .GroupBy(line => line.Date!.Value.Date)
            .Select(group => group.OrderBy(line => line.IsHistorical ? 1 : 0).First())
            .OrderBy(line => line.IsHistorical ? 1 : 0)
            .ThenBy(line => line.IsHistorical ? DateTime.MaxValue : line.Date)
            .ThenByDescending(line => line.IsHistorical ? line.Date : DateTime.MinValue)
            .ThenBy(line => line.Label, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var distinctDates = distinctDateLines.ConvertAll(
            line => new Model_Tool_MaterialAvailabilityIncomingDate
            {
                Label = line.Label,
                Date = line.Date!.Value,
            }
        );

        var incomingLines = qualifyingLines
            .GroupBy(line => new
            {
                PONumber = (line.Row.PONumber ?? string.Empty).Trim().ToUpperInvariant(),
                POLineNumber = (line.Row.POLineNumber ?? string.Empty).Trim().ToUpperInvariant(),
            })
            .Select(group =>
                group
                    .OrderBy(line => line.IsHistorical ? 1 : 0)
                    .ThenBy(line => line.Date ?? DateTime.MaxValue)
                    .First()
            )
            .OrderBy(line => line.IsHistorical ? 1 : 0)
            .ThenBy(line => line.Date ?? DateTime.MaxValue)
            .ThenBy(line => line.Row.PONumber, StringComparer.OrdinalIgnoreCase)
            .Select(line => new Model_Tool_MaterialAvailabilityIncomingLine
            {
                PONumber = line.Row.PONumber,
                POLineNumber = line.Row.POLineNumber,
                VendorName = line.Row.VendorName,
                DateLabel = line.Label,
                Date = line.Date,
                DeliveryConfidence = line.IsHistorical ? "Received"
                    : line.Date is null ? string.Empty
                    : line.IsConfirmed ? "Confirmed"
                    : "Requested",
                IsOutsideHighlightWindow =
                    line.IsHistorical is false
                    && incomingWindowDays.HasValue
                    && line.Date is DateTime outsideDate
                    && outsideDate.Date > horizon,
                IsOverdue =
                    line.IsHistorical is false
                    && line.Date is DateTime overdueDate
                    && overdueDate.Date < today
                    && line.Row.RemainingQty > 0,
                OrderedQty = line.Row.OrderedQty,
                ReceivedQty = line.Row.ReceivedQty,
                RemainingQty = line.Row.RemainingQty,
            })
            .ToList();

        var distinctPoLines = qualifyingRollupRows
            .GroupBy(row => new
            {
                PONumber = (row.PONumber ?? string.Empty).Trim().ToUpperInvariant(),
                POLineNumber = row.POLineNumber,
            })
            .Select(group => group.First())
            .ToList();

        var rollup = new Model_Tool_MaterialAvailabilityRollup
        {
            OrderedQty = distinctPoLines.Sum(line => line.OrderedQty),
            ReceivedQty = distinctPoLines.Sum(line => line.ReceivedQty),
            RemainingQty = distinctPoLines.Sum(line => line.RemainingQty),
            PurchaseOrderCount = distinctPoLines
                .Select(line => line.PONumber)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .Count(),
            POLineCount = distinctPoLines.Count,
        };

        var earliestDisplayDate = distinctDateLines
            .Where(line => line.IsHistorical is false)
            .Min(line => line.Date);
        var latestHistoricalDate = distinctDateLines
            .Where(line => line.IsHistorical)
            .Max(line => line.Date);

        var sortBucket =
            earliestDisplayDate.HasValue ? 0
            : latestHistoricalDate.HasValue ? 1
            : 2;
        var sortDate = earliestDisplayDate ?? latestHistoricalDate ?? DateTime.MaxValue;
        var firstDisplayLine = distinctDateLines.FirstOrDefault();
        var nextDateSummary = firstDisplayLine is not null
            ? firstDisplayLine.IsHistorical
                ? $"{firstDisplayLine.Label}: {firstDisplayLine.Date:MM/dd/yyyy}"
                : $"Next material date: {firstDisplayLine.Label} {firstDisplayLine.Date:MM/dd/yyyy}"
            : distinctPoLines.Count > 0
                ? "Incoming material found, but no qualifying due dates are available."
                : incomingWindowDays.HasValue
                    ? $"No inbound material due in the next {incomingWindowDays.Value} days."
                    : "No inbound material found.";

        var openDatedLines = dateableLines.Where(line => line.IsHistorical is false).ToList();
        var earliestConfirmedDate = openDatedLines
            .Where(line => line.IsConfirmed)
            .Min(line => line.Date);
        var earliestRequestedDate = openDatedLines
            .Where(line => line.IsConfirmed is false)
            .Min(line => line.Date);

        return new IncomingPresentation(
            distinctDates,
            incomingLines,
            rollup,
            nextDateSummary,
            sortBucket,
            sortDate,
            earliestConfirmedDate,
            earliestRequestedDate
        );
    }

    private static AssociatedPartPresentation BuildAssociatedPartPresentation(
        IReadOnlyList<Model_InforVisualAssociatedPartRunRow> partAssociatedRuns,
        int? incomingWindowDays,
        decimal availableOnHandForJobs
    )
    {
        if (partAssociatedRuns.Count == 0)
        {
            return AssociatedPartPresentation.Empty();
        }

        var horizon = incomingWindowDays.HasValue
            ? DateTime.Today.AddDays(incomingWindowDays.Value)
            : DateTime.MaxValue;

        var associatedRuns = partAssociatedRuns
            .GroupBy(row => row.AssociatedPartNumber, StringComparer.OrdinalIgnoreCase)
            .Select(group =>
                group
                    .OrderBy(row => GetAssociatedPartPriority(row, incomingWindowDays, horizon))
                    .ThenByDescending(row => GetAssociatedPartCurrentSortDate(row))
                    .ThenBy(row => GetAssociatedPartFutureSortDate(row))
                    .ThenByDescending(row => GetAssociatedPartHistoricalSortDate(row))
                    .ThenBy(row => row.AssociatedPartNumber, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(row => row.WorkOrderBaseId, StringComparer.OrdinalIgnoreCase)
                    .ThenBy(row => row.OperationSeqNo)
                    .ThenBy(row => row.RequirementPieceNo)
                    .First()
            )
            .OrderBy(row => GetAssociatedPartPriority(row, incomingWindowDays, horizon))
            .ThenByDescending(row => GetAssociatedPartCurrentSortDate(row))
            .ThenBy(row => GetAssociatedPartFutureSortDate(row))
            .ThenByDescending(row => GetAssociatedPartHistoricalSortDate(row))
            .ThenBy(row => row.AssociatedPartNumber, StringComparer.OrdinalIgnoreCase)
            .Select(row => new Model_Tool_MaterialAvailabilityAssociatedPartRun
            {
                AssociatedPartNumber = row.AssociatedPartNumber,
                AssociatedPartDescription = row.AssociatedPartDescription,
                ComponentPartNumber = row.ComponentPartNumber,
                NextDueToRunDate = row.NextDueToRunDate?.Date,
                IsFutureOrTodayRun = row.IsFutureOrTodayRun,
                IsOpenDemand = row.IsOpenDemand,
                IsCurrentlyRunning = row.IsCurrentlyRunning,
                IsPastJob = row.IsPastJob,
                IsOutsideSelectedLookAheadWindow =
                    row.NextDueToRunDate.HasValue
                    && row.IsPastJob is false
                    && incomingWindowDays.HasValue
                    && row.NextDueToRunDate.Value.Date > horizon,
                OutsideWindowHintDisplay =
                    row.NextDueToRunDate.HasValue
                    && row.IsPastJob is false
                    && incomingWindowDays.HasValue
                    && row.NextDueToRunDate.Value.Date > horizon
                        ? $"beyond {incomingWindowDays.Value}-day highlight"
                        : string.Empty,
                NextDueDateSource = row.NextDueDateSource,
                WorkOrderDisplay = FormatInforVisualWorkOrder(row.WorkOrderBaseId),
                WorkOrderStatus = row.WorkOrderStatus,
                WorkOrderStatusEffectiveDate = row.WorkOrderStatusEffectiveDate,
                SiteId = row.SiteId,
                ScheduledStartDate = row.ScheduledStartDate,
                ScheduledFinishDate = row.ScheduledFinishDate,
                RequiredDate = row.RequiredDate,
                OperationSequence = row.OperationSeqNo,
                QtyPer = row.QtyPer,
                FixedQty = row.FixedQty,
                CalculatedQty = row.CalcQty,
                IssuedQty = row.IssuedQty,
                AllocatedQty = row.AllocatedQty,
                FulfilledQty = row.FulfilledQty,
                UsageUnitOfMeasure = row.UsageUm,
                ScrapPercent = row.ScrapPercent,
                OperationType = row.OperationType,
                ResourceId = row.ResourceId,
                ServiceId = row.ServiceId,
                OperationWarehouseId = row.OperationWarehouseId,
                RunQtyPerCycle = row.RunQtyPerCycle,
                SetupHours = row.SetupHours,
                RunHours = row.RunHours,
                Dimensions = row.Dimensions,
                DimensionExpression = row.DimensionExpression,
                Length = row.Length,
                Width = row.Width,
                Height = row.Height,
                DrawingId = row.DrawingId,
                DrawingRevision = row.DrawingRevision,
                RequiredPartsQuantity = CalculateRequiredPartsQuantity(row),
                EstimatedCoilUse = CalculateEstimatedCoilUse(row),
                NormalizedUsageUnitOfMeasure = NormalizeUsageUnit(row.UsageUm),
            })
            .ToList();

        if (associatedRuns.Count == 0)
        {
            return AssociatedPartPresentation.Empty();
        }

        var firstRun = associatedRuns[0];
        var usageUnit = string.IsNullOrWhiteSpace(firstRun.NormalizedUsageUnitOfMeasure)
            ? string.Empty
            : $" {firstRun.NormalizedUsageUnitOfMeasure}";
        var summarySubject = string.IsNullOrWhiteSpace(firstRun.WorkOrderDisplay)
            ? firstRun.AssociatedPartNumber
            : $"{firstRun.WorkOrderDisplay} / {firstRun.AssociatedPartNumber}";
        var summaryDate = firstRun.NextDueToRunDate.HasValue
            ? $" on {firstRun.NextRunDateDisplay}"
            : string.Empty;
        var summaryText =
            $"{firstRun.RunTimingLabel}: {summarySubject}{summaryDate} | Required Parts: {firstRun.RequiredPartsQuantityDisplay} | Estimated Coil Use: {firstRun.EstimatedCoilUseDisplay}{usageUnit}";

        // The board lists the jobs by run date and walks the on-hand balance down that order, so a
        // job that has not run yet shows what is left after it consumes its material. Past jobs are
        // history: they carry no requirement, no balance, and do not reduce what is left.
        var datedRuns = associatedRuns
            .OrderBy(run => run.RunSortDate ?? DateTime.MaxValue)
            .ThenBy(run => run.AssociatedPartNumber, StringComparer.OrdinalIgnoreCase)
            .ThenBy(run => run.WorkOrderDisplay, StringComparer.OrdinalIgnoreCase)
            .ToList();

        var remainingOnHand = availableOnHandForJobs;
        foreach (var run in datedRuns)
        {
            if (run.IsPastJob)
            {
                run.JobMaterialRequirement = 0m;
                run.RemainingOnHandAfterRun = null;
                continue;
            }

            run.JobMaterialRequirement = run.EstimatedCoilUse;
            remainingOnHand -= run.JobMaterialRequirement;
            run.RemainingOnHandAfterRun = remainingOnHand;
        }

        return new AssociatedPartPresentation(
            datedRuns,
            summaryText,
            GetAssociatedPartSortBucket(firstRun),
            firstRun.NextDueToRunDate ?? DateTime.MaxValue
        );
    }

    /// <summary>
    /// True when material sitting in the location can be issued to a job. Shipping and
    /// non-conforming material cannot, so a location named SHIP - or one whose id mentions NCM - is
    /// left out of the on-hand figure the associated parts are projected against.
    /// </summary>
    private static bool IsJobConsumableLocation(string? locationId)
    {
        if (string.IsNullOrWhiteSpace(locationId))
        {
            return true;
        }

        var trimmedLocationId = locationId.Trim();

        return string.Equals(trimmedLocationId, "SHIP", StringComparison.OrdinalIgnoreCase) is false
            && trimmedLocationId.Contains("NCM", StringComparison.OrdinalIgnoreCase) is false;
    }

    private static IncomingLinePresentation SelectBestIncomingDate(
        Model_InforVisualIncomingSupplyRow row
    )
    {
        if (row.LinePromiseDate is DateTime linePromiseDate)
        {
            return new IncomingLinePresentation(
                row,
                linePromiseDate.Date,
                "Line promise delivery",
                false,
                IsConfirmed: true
            );
        }

        if (row.LinePromiseShipDate is DateTime linePromiseShipDate)
        {
            return new IncomingLinePresentation(
                row,
                linePromiseShipDate.Date,
                "Line promise ship",
                false,
                IsConfirmed: true
            );
        }

        if (row.HeaderPromiseDate is DateTime headerPromiseDate)
        {
            return new IncomingLinePresentation(
                row,
                headerPromiseDate.Date,
                "PO promise delivery",
                false,
                IsConfirmed: true
            );
        }

        if (row.HeaderPromiseShipDate is DateTime headerPromiseShipDate)
        {
            return new IncomingLinePresentation(
                row,
                headerPromiseShipDate.Date,
                "PO promise ship",
                false,
                IsConfirmed: true
            );
        }

        if (row.LineDesiredReceiveDate is DateTime lineDesiredDate)
        {
            return new IncomingLinePresentation(
                row,
                lineDesiredDate.Date,
                "Line desired receive",
                false,
                IsConfirmed: false
            );
        }

        if (row.HeaderDesiredReceiveDate is DateTime headerDesiredDate)
        {
            return new IncomingLinePresentation(
                row,
                headerDesiredDate.Date,
                "PO desired receive",
                false,
                IsConfirmed: false
            );
        }

        // The purchase-order order date is when the PO was written, not when material is due, so
        // it is deliberately not used as a delivery date. The line is still reported, undated.
        return new IncomingLinePresentation(
            row,
            Date: null,
            Label: "No delivery date",
            IsHistorical: false,
            IsConfirmed: false
        );
    }

    /// <summary>
    /// Builds the "Confirmed: 12/11/2026 (beyond 30-day highlight)" style caption shown on the
    /// incoming-material section. The prefix keeps a supplier promise separate from an internal
    /// requested date, which the board previously showed as one unlabeled value.
    /// </summary>
    private static string FormatDeliveryDisplay(
        string prefix,
        DateTime? date,
        int? highlightWindowDays
    )
    {
        if (date is not DateTime deliveryDate)
        {
            return string.Empty;
        }

        var text = $"{prefix}: {deliveryDate.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)}";
        var today = DateTime.Today;

        if (deliveryDate.Date < today)
        {
            var daysPast = (today - deliveryDate.Date).Days;
            text += $" (overdue {daysPast} {(daysPast == 1 ? "day" : "days")})";
        }
        else if (
            highlightWindowDays.HasValue
            && deliveryDate.Date > today.AddDays(highlightWindowDays.Value)
        )
        {
            text += $" (beyond {highlightWindowDays.Value}-day highlight)";
        }

        return text;
    }

    private static decimal CalculateRequiredPartsQuantity(Model_InforVisualAssociatedPartRunRow row)
    {
        var componentRequirementQuantity = GetComponentRequirementQuantity(row);
        if (componentRequirementQuantity <= 0)
        {
            return 0;
        }

        var qtyPer = row.QtyPer.GetValueOrDefault();
        if (qtyPer <= 0)
        {
            return componentRequirementQuantity;
        }

        var fixedQty = row.FixedQty.GetValueOrDefault();
        var variableRequirementQuantity = decimal.Max(componentRequirementQuantity - fixedQty, 0);
        if (variableRequirementQuantity <= 0)
        {
            return 0;
        }

        return decimal.Round(
            variableRequirementQuantity / qtyPer,
            2,
            MidpointRounding.AwayFromZero
        );
    }

    private static decimal CalculateEstimatedCoilUse(Model_InforVisualAssociatedPartRunRow row)
    {
        var componentRequirementQuantity = GetComponentRequirementQuantity(row);
        if (componentRequirementQuantity <= 0)
        {
            return 0;
        }

        var scrapMultiplier = 1 + (row.ScrapPercent.GetValueOrDefault() / 100M);
        return decimal.Round(
            componentRequirementQuantity * scrapMultiplier,
            2,
            MidpointRounding.AwayFromZero
        );
    }

    private static decimal GetComponentRequirementQuantity(
        Model_InforVisualAssociatedPartRunRow row
    )
    {
        if (row.CalcQty.HasValue && row.CalcQty.Value > 0)
        {
            return row.CalcQty.Value;
        }

        var fixedQty = row.FixedQty.GetValueOrDefault();
        var qtyPer = row.QtyPer.GetValueOrDefault();
        if (fixedQty > 0 || qtyPer > 0)
        {
            return fixedQty + qtyPer;
        }

        if (row.AllocatedQty.HasValue && row.AllocatedQty.Value > 0)
        {
            return row.AllocatedQty.Value;
        }

        if (row.FulfilledQty.HasValue && row.FulfilledQty.Value > 0)
        {
            return row.FulfilledQty.Value;
        }

        if (row.IssuedQty.HasValue && row.IssuedQty.Value > 0)
        {
            return row.IssuedQty.Value;
        }

        return 0;
    }

    private static string NormalizeUsageUnit(string? usageUnit)
    {
        if (string.IsNullOrWhiteSpace(usageUnit))
        {
            return string.Empty;
        }

        var trimmedValue = usageUnit.Trim();
        return s_usageUnitMap.TryGetValue(trimmedValue, out var normalizedValue)
            ? normalizedValue
            : trimmedValue;
    }

    private static string FormatInforVisualWorkOrder(string? workOrderBaseId)
    {
        var normalizedBaseId = NormalizeWorkOrderBaseId(workOrderBaseId);
        if (string.IsNullOrWhiteSpace(normalizedBaseId))
        {
            return string.Empty;
        }

        var formattedBaseId = long.TryParse(
            normalizedBaseId,
            NumberStyles.None,
            CultureInfo.InvariantCulture,
            out _
        )
            ? normalizedBaseId.PadLeft(6, '0')
            : normalizedBaseId;

        return $"WO-{formattedBaseId}";
    }

    private static string NormalizeWorkOrderBaseId(string? workOrderBaseId)
    {
        if (string.IsNullOrWhiteSpace(workOrderBaseId))
        {
            return string.Empty;
        }

        var normalizedValue = workOrderBaseId.Trim();
        while (TryTrimKnownWorkOrderPrefix(normalizedValue, out var trimmedValue))
        {
            normalizedValue = trimmedValue;
        }

        return normalizedValue.Trim();
    }

    private static bool TryTrimKnownWorkOrderPrefix(string value, out string trimmedValue)
    {
        trimmedValue = value;

        if (
            value.StartsWith("WO", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("CO", StringComparison.OrdinalIgnoreCase)
            || value.StartsWith("PO", StringComparison.OrdinalIgnoreCase)
        )
        {
            trimmedValue = value[2..].TrimStart('-', ' ');
            return true;
        }

        return false;
    }

    private static int GetAssociatedPartPriority(
        Model_InforVisualAssociatedPartRunRow row,
        int? incomingWindowDays,
        DateTime horizon
    )
    {
        if (row.IsCurrentlyRunning)
        {
            return 0;
        }

        // Closed demand is history and must never outrank a live requirement, even a live
        // requirement that has no schedule date yet.
        if (row.IsPastJob)
        {
            return 5;
        }

        if (!row.NextDueToRunDate.HasValue)
        {
            return 4;
        }

        var runDate = row.NextDueToRunDate.Value.Date;
        if (runDate < DateTime.Today)
        {
            // Open demand that is already overdue is the most urgent thing on the board.
            return 1;
        }

        return incomingWindowDays.HasValue && runDate > horizon ? 3 : 2;
    }

    private static DateTime GetAssociatedPartCurrentSortDate(
        Model_InforVisualAssociatedPartRunRow row
    )
    {
        return row.IsCurrentlyRunning
            ? (row.ScheduledStartDate ?? row.NextDueToRunDate ?? DateTime.MinValue).Date
            : DateTime.MinValue;
    }

    private static DateTime GetAssociatedPartFutureSortDate(
        Model_InforVisualAssociatedPartRunRow row
    )
    {
        return row.IsPastJob is false && row.NextDueToRunDate.HasValue
            ? row.NextDueToRunDate.Value.Date
            : DateTime.MaxValue;
    }

    private static DateTime GetAssociatedPartHistoricalSortDate(
        Model_InforVisualAssociatedPartRunRow row
    )
    {
        return row.IsPastJob
            ? (row.ScheduledFinishDate ?? row.NextDueToRunDate ?? DateTime.MinValue).Date
            : DateTime.MinValue;
    }

    private static int GetAssociatedPartSortBucket(
        Model_Tool_MaterialAvailabilityAssociatedPartRun associatedRun
    )
    {
        if (associatedRun.IsCurrentlyRunning)
        {
            return 0;
        }

        if (associatedRun.IsPastJob)
        {
            return 5;
        }

        if (associatedRun.NextDueToRunDate.HasValue is false)
        {
            return 4;
        }

        if (associatedRun.NextDueToRunDate.Value.Date < DateTime.Today)
        {
            return 1;
        }

        return associatedRun.IsOutsideSelectedLookAheadWindow ? 3 : 2;
    }

    /// <summary>
    /// Resolves the receipt window used for the skid / package counts. A missing bound falls back
    /// to today, and reversed bounds are swapped so the range is always start-first.
    /// </summary>
    private static (DateTime Start, DateTime End) NormalizeReceiptDateRange(
        DateTime? startDate,
        DateTime? endDate
    )
    {
        var start = (startDate ?? endDate ?? DateTime.Today).Date;
        var end = (endDate ?? startDate ?? DateTime.Today).Date;

        return start <= end ? (start, end) : (end, start);
    }

    private static string FormatReceiptDateRange(DateTime start, DateTime end)
    {
        return start == end
            ? start.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)
            : $"{start.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)} - {end.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture)}";
    }

    /// <summary>
    /// Receiving label counts (skids / packages) per part for the receipt window. A failed lookup
    /// returns <c>null</c> so the sheet still prints and every row reports <c>n/a</c>.
    /// </summary>
    private async Task<Dictionary<string, int>?> GetReceivedLabelCountsAsync(
        DateTime start,
        DateTime end
    )
    {
        var result = await _receiptsDao.GetReceivedLabelCountsAsync(start, end);
        if (!result.IsSuccess || result.Data is null)
        {
            _logger.LogWarning(
                $"Could not read received skid / package counts for {FormatReceiptDateRange(start, end)}: {result.ErrorMessage}"
            );
            return null;
        }

        return result.Data;
    }

    /// <summary>
    /// Location a part belongs to on the transaction sheet. Falls back to the searched location
    /// when the card carries none, so a part-number search still produces a labelled sheet.
    /// </summary>
    private static string ResolveCardLocation(
        Model_Tool_MaterialAvailabilityCard card,
        string fallbackLocationId
    )
    {
        return string.IsNullOrWhiteSpace(card.SearchLocationId)
            ? fallbackLocationId
            : card.SearchLocationId;
    }

    private sealed record IncomingLinePresentation(
        Model_InforVisualIncomingSupplyRow Row,
        DateTime? Date,
        string Label,
        bool IsHistorical,
        bool IsConfirmed
    );

    private sealed record IncomingPresentation(
        List<Model_Tool_MaterialAvailabilityIncomingDate> UpcomingDates,
        List<Model_Tool_MaterialAvailabilityIncomingLine> IncomingLines,
        Model_Tool_MaterialAvailabilityRollup Rollup,
        string NextDateSummary,
        int SortBucket,
        DateTime SortDate,
        DateTime? EarliestConfirmedDate,
        DateTime? EarliestRequestedDate
    )
    {
        public static IncomingPresentation Empty { get; } =
            new(
                UpcomingDates: [],
                IncomingLines: [],
                Rollup: new Model_Tool_MaterialAvailabilityRollup(),
                NextDateSummary: "No inbound material found.",
                SortBucket: 2,
                SortDate: DateTime.MaxValue,
                EarliestConfirmedDate: null,
                EarliestRequestedDate: null
            );
    }

    private sealed record AssociatedPartPresentation(
        List<Model_Tool_MaterialAvailabilityAssociatedPartRun> AssociatedPartRuns,
        string SummaryText,
        int SortBucket,
        DateTime SortDate
    )
    {
        public static AssociatedPartPresentation Empty()
        {
            var summaryText = "No associated parts were found.";

            return new AssociatedPartPresentation([], summaryText, 2, DateTime.MaxValue);
        }
    }
}

