using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Resolves parts, dies (FGT#) and die locations for the MTM Die Location Label from Infor Visual.
/// </summary>
/// <remarks>
/// In MTMFG a part's <c>USER_1</c> field holds its die number (for example <c>FGT0475-01</c>). The die
/// is itself a <c>PART</c> row with <c>TOOL_OR_FIXTURE = 'Y'</c>, and that row's <c>USER_2</c> field
/// holds the die location (for example <c>U-B0-09</c>). <c>FGT0001-01</c> is the
/// "Die still needs location" placeholder and is never printable. Every die location is checked with
/// the same warehouse-002 location validation the MTM Rack Label uses.
/// </remarks>
public sealed class Service_LabelDieLocation : IService_LabelDieLocation
{
    /// <summary>The placeholder die that means the part's die still needs a location.</summary>
    public const string PlaceholderDieNumber = "FGT0001-01";

    private const string DefaultWarehouseCode = "002";

    private const int MaximumRangeEntries = 1000;

    private readonly IService_InforVisual _inforVisual;
    private readonly IService_LabelRack _rackLocations;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the die location label service.</summary>
    /// <param name="inforVisual">The read-only Infor Visual service.</param>
    /// <param name="rackLocations">Provides the rack label's location validation.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelDieLocation(
        IService_InforVisual inforVisual,
        IService_LabelRack rackLocations,
        IService_LoggingUtility logger
    )
    {
        _inforVisual = inforVisual ?? throw new ArgumentNullException(nameof(inforVisual));
        _rackLocations = rackLocations ?? throw new ArgumentNullException(nameof(rackLocations));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<
        Model_Dao_Result<IReadOnlyList<Model_FuzzySearchResult>>
    > SearchPartsAsync(string term, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmed = term?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Model_Dao_Result_Factory.Success<IReadOnlyList<Model_FuzzySearchResult>>(
                (Model_FuzzySearchResult[])[]
            );
        }

        var result = await _inforVisual.FuzzySearchPartsAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_FuzzySearchResult>>(
                $"Parts could not be searched in Infor Visual: {result.ErrorMessage}",
                result.Exception
            );
        }

        IReadOnlyList<Model_FuzzySearchResult> suggestions = result.Data;
        return Model_Dao_Result_Factory.Success(suggestions);
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<Model_DieLocationPartEntry>> ResolvePartAsync(
        string partNumber,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmed = partNumber?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                "Enter a part number."
            );
        }

        var result = await _inforVisual.GetPartDieAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();

        if (!result.IsSuccess || result.Data is null)
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                result.IsSuccess
                    ? $"Part '{trimmed}' was not found in Infor Visual, so it cannot be used."
                    : $"Part '{trimmed}' could not be verified against Infor Visual: {result.ErrorMessage}",
                result.Exception
            );
        }

        var part = result.Data;
        var dieNumber = part.DieNumber?.Trim().ToUpperInvariant() ?? string.Empty;

        if (!part.DieFound || dieNumber.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                $"Part '{part.PartNumber}' has no associated die (FGT#) in Infor Visual, so it cannot be printed."
            );
        }

        if (string.Equals(dieNumber, PlaceholderDieNumber, StringComparison.OrdinalIgnoreCase))
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                $"Part '{part.PartNumber}' is assigned to die FGT0001-01, which is the placeholder die (die still needs location) and cannot be printed."
            );
        }

        if (string.IsNullOrWhiteSpace(part.DieLocation))
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                $"Die '{dieNumber}' for part '{part.PartNumber}' has no location in Infor Visual, so it cannot be printed."
            );
        }

        var validation = await _rackLocations.ValidateLocationAsync(
            part.DieLocation,
            cancellationToken
        );
        cancellationToken.ThrowIfCancellationRequested();

        if (!validation.IsSuccess || validation.Data is null)
        {
            _logger.LogWarning(
                $"Die location '{part.DieLocation}' for part '{part.PartNumber}' could not be verified: {validation.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                validation.IsSuccess
                    ? $"The die location for part '{part.PartNumber}' could not be verified against Infor Visual."
                    : $"The die location for part '{part.PartNumber}' could not be verified against Infor Visual: {validation.ErrorMessage}",
                validation.Exception
            );
        }

        if (!validation.Data.Exists)
        {
            return Model_Dao_Result_Factory.Failure<Model_DieLocationPartEntry>(
                $"The die location '{validation.Data.Location}' for part '{part.PartNumber}' was not found in Infor Visual warehouse {DefaultWarehouseCode}, so it cannot be printed."
            );
        }

        return Model_Dao_Result_Factory.Success(
            new Model_DieLocationPartEntry(
                part.PartNumber,
                dieNumber,
                validation.Data.Location
            )
        );
    }

    /// <inheritdoc />
    public async Task<
        Model_Dao_Result<IReadOnlyList<Model_DieLocationPartEntry>>
    > GetDiesInRangeAsync(
        string startLocation,
        string stopLocation,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var start = Helper_RackLabelLocation.Normalize(startLocation);
        var stop = Helper_RackLabelLocation.Normalize(stopLocation);

        if (start.Length == 0 || stop.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_DieLocationPartEntry>>(
                "Enter both a Start Location and a Stop Location."
            );
        }

        var plan = Helper_RackLabelLocation.TryBuildRange(start, stop, out var error);

        if (plan is null)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_DieLocationPartEntry>>(
                error ?? "Enter a valid Start Location and Stop Location."
            );
        }

        var result = await _inforVisual.GetDiesInLocationRangeAsync(
            plan.StartLocation,
            plan.StopLocation,
            DefaultWarehouseCode,
            MaximumRangeEntries
        );
        cancellationToken.ThrowIfCancellationRequested();

        if (!result.IsSuccess || result.Data is null)
        {
            _logger.LogWarning(
                $"Dies in location range '{plan.StartLocation}'..'{plan.StopLocation}' could not be read: {result.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_DieLocationPartEntry>>(
                $"The die locations could not be read from Infor Visual: {result.ErrorMessage}",
                result.Exception
            );
        }

        var entries = new List<Model_DieLocationPartEntry>();

        foreach (var row in result.Data)
        {
            var partNumber = row.PartNumber?.Trim() ?? string.Empty;
            var dieNumber = row.DieNumber?.Trim().ToUpperInvariant() ?? string.Empty;
            var location = Helper_RackLabelLocation.Normalize(row.DieLocation);

            if (
                partNumber.Length == 0
                || dieNumber.Length == 0
                || location.Length == 0
                || string.Equals(
                    dieNumber,
                    PlaceholderDieNumber,
                    StringComparison.OrdinalIgnoreCase
                )
            )
            {
                continue;
            }

            entries.Add(new Model_DieLocationPartEntry(partNumber, dieNumber, location));
        }

        IReadOnlyList<Model_DieLocationPartEntry> list = entries;
        return Model_Dao_Result_Factory.Success(list);
    }
}
