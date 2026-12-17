using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Resolves parts for the MTM Home Location Label across the non-inventoried parts list and Infor
/// Visual, validates locations with the rack label's own check, and writes a non-inventoried part's
/// home location back to its part row.
/// </summary>
public sealed class Service_LabelHomeLocation : IService_LabelHomeLocation
{
    private const int MaximumSuggestions = 20;

    private readonly IService_MySQL_Dunnage _dunnage;
    private readonly IService_InforVisual _inforVisual;
    private readonly IService_LabelRack _rackLocations;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the home location label service.</summary>
    /// <param name="dunnage">Reads and updates the receiving app's non-inventoried parts.</param>
    /// <param name="inforVisual">Reads parts and locations from Infor Visual.</param>
    /// <param name="rackLocations">Provides the rack label's location validation.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelHomeLocation(
        IService_MySQL_Dunnage dunnage,
        IService_InforVisual inforVisual,
        IService_LabelRack rackLocations,
        IService_LoggingUtility logger
    )
    {
        _dunnage = dunnage ?? throw new ArgumentNullException(nameof(dunnage));
        _inforVisual = inforVisual ?? throw new ArgumentNullException(nameof(inforVisual));
        _rackLocations = rackLocations ?? throw new ArgumentNullException(nameof(rackLocations));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<
        Model_Dao_Result<IReadOnlyList<Model_HomeLocationPartSuggestion>>
    > SearchPartsAsync(string term, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmed = term?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Model_Dao_Result_Factory.Success<IReadOnlyList<Model_HomeLocationPartSuggestion>>(
                []
            );
        }

        var dunnageResult = await _dunnage.SearchPartsAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();
        var visualResult = await _inforVisual.FuzzySearchPartsAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();

        if (!dunnageResult.IsSuccess && !visualResult.IsSuccess)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_HomeLocationPartSuggestion>>(
                "Parts could not be searched in the non-inventoried parts list or in Infor Visual."
            );
        }

        if (!dunnageResult.IsSuccess)
        {
            _logger.LogWarning(
                $"The non-inventoried parts search failed while typing '{trimmed}': {dunnageResult.ErrorMessage}"
            );
        }

        if (!visualResult.IsSuccess)
        {
            _logger.LogWarning(
                $"The Infor Visual part search failed while typing '{trimmed}': {visualResult.ErrorMessage}"
            );
        }

        var suggestions = new List<Model_HomeLocationPartSuggestion>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        if (dunnageResult.IsSuccess && dunnageResult.Data is not null)
        {
            foreach (var part in dunnageResult.Data)
            {
                if (
                    string.IsNullOrWhiteSpace(part.PartId)
                    || !seen.Add(part.PartId.Trim())
                    || suggestions.Count >= MaximumSuggestions
                )
                {
                    continue;
                }

                var storedLocation = Helper_RackLabelLocation.Normalize(part.HomeLocation);
                var detail = string.IsNullOrWhiteSpace(part.DunnageTypeName)
                    ? "Non-inventoried"
                    : $"Non-inventoried · {part.DunnageTypeName}";
                detail = storedLocation.Length > 0
                    ? $"{detail} · Home {storedLocation}"
                    : $"{detail} · No home location";

                suggestions.Add(
                    new Model_HomeLocationPartSuggestion(
                        part.PartId.Trim(),
                        detail,
                        true,
                        storedLocation
                    )
                );
            }
        }

        if (visualResult.IsSuccess && visualResult.Data is not null)
        {
            foreach (var candidate in visualResult.Data)
            {
                if (
                    string.IsNullOrWhiteSpace(candidate.Key)
                    || !seen.Add(candidate.Key.Trim())
                    || suggestions.Count >= MaximumSuggestions
                )
                {
                    continue;
                }

                var detail = string.IsNullOrWhiteSpace(candidate.Detail)
                    ? "Infor Visual"
                    : $"Infor Visual · {candidate.Detail}";

                suggestions.Add(
                    new Model_HomeLocationPartSuggestion(
                        candidate.Key.Trim(),
                        detail,
                        false,
                        string.Empty
                    )
                );
            }
        }

        IReadOnlyList<Model_HomeLocationPartSuggestion> results = suggestions;
        return Model_Dao_Result_Factory.Success(results);
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<Model_HomeLocationPartResolution>> ResolvePartAsync(
        string partNumber,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmed = partNumber?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<Model_HomeLocationPartResolution>(
                "Enter a part number."
            );
        }

        var dunnageResult = await _dunnage.GetPartByIdAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();

        if (dunnageResult.IsSuccess && dunnageResult.Data is not null)
        {
            var part = dunnageResult.Data;

            return Model_Dao_Result_Factory.Success(
                new Model_HomeLocationPartResolution(
                    part.PartId,
                    true,
                    Helper_RackLabelLocation.Normalize(part.HomeLocation)
                )
            );
        }

        var existsResult = await _inforVisual.PartExistsAsync(trimmed);
        cancellationToken.ThrowIfCancellationRequested();

        if (!existsResult.IsSuccess)
        {
            _logger.LogWarning(
                $"Part '{trimmed}' could not be checked against Infor Visual: {existsResult.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<Model_HomeLocationPartResolution>(
                $"Part '{trimmed}' could not be verified against Infor Visual: {existsResult.ErrorMessage}",
                existsResult.Exception
            );
        }

        if (!existsResult.Data)
        {
            return Model_Dao_Result_Factory.Failure<Model_HomeLocationPartResolution>(
                $"Part '{trimmed}' was not found in Infor Visual or the non-inventoried parts list, so it cannot be used."
            );
        }

        return Model_Dao_Result_Factory.Success(
            new Model_HomeLocationPartResolution(trimmed, false, string.Empty)
        );
    }

    /// <inheritdoc />
    public Task<Model_Dao_Result<Model_RackLabelLocationRow>> ValidateLocationAsync(
        string location,
        CancellationToken cancellationToken = default
    ) => _rackLocations.ValidateLocationAsync(location, cancellationToken);

    /// <inheritdoc />
    public async Task<
        Model_Dao_Result<IReadOnlyList<Model_HomeLocationLabelRow>>
    > GetPartsInRangeAsync(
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
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_HomeLocationLabelRow>>(
                "Enter both a Start Location and a Stop Location."
            );
        }

        var plan = Helper_RackLabelLocation.TryBuildRange(start, stop, out var error);

        if (plan is null)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_HomeLocationLabelRow>>(
                error ?? "Enter a valid Start Location and Stop Location."
            );
        }

        var partsResult = await _dunnage.GetAllPartsAsync();
        cancellationToken.ThrowIfCancellationRequested();

        if (!partsResult.IsSuccess || partsResult.Data is null)
        {
            _logger.LogWarning(
                $"The receiving app's home locations could not be read: {partsResult.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_HomeLocationLabelRow>>(
                $"The receiving app's home locations could not be read: {partsResult.ErrorMessage}",
                partsResult.Exception
            );
        }

        var rangeLocations = new HashSet<string>(
            plan.Locations,
            StringComparer.OrdinalIgnoreCase
        );
        var matches = new List<(string PartNumber, string Location)>();
        var seenParts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var part in partsResult.Data)
        {
            if (part is null || string.IsNullOrWhiteSpace(part.PartId))
            {
                continue;
            }

            var location = Helper_RackLabelLocation.Normalize(part.HomeLocation);

            if (location.Length == 0 || !rangeLocations.Contains(location))
            {
                continue;
            }

            var partNumber = part.PartId.Trim();

            if (!seenParts.Add(partNumber))
            {
                continue;
            }

            matches.Add((partNumber, location));
        }

        matches.Sort(
            (left, right) =>
            {
                var byLocation = StringComparer.OrdinalIgnoreCase.Compare(
                    left.Location,
                    right.Location
                );

                return byLocation != 0
                    ? byLocation
                    : StringComparer.OrdinalIgnoreCase.Compare(left.PartNumber, right.PartNumber);
            }
        );

        if (matches.Count == 0)
        {
            IReadOnlyList<Model_HomeLocationLabelRow> none =
                (Model_HomeLocationLabelRow[])[];
            return Model_Dao_Result_Factory.Success(none);
        }

        var validationByLocation = new Dictionary<string, Model_RackLabelLocationRow>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (
            var location in matches
                .Select(match => match.Location)
                .Distinct(StringComparer.OrdinalIgnoreCase)
        )
        {
            var validation = await _rackLocations.ValidateLocationAsync(
                location,
                cancellationToken
            );
            cancellationToken.ThrowIfCancellationRequested();

            if (!validation.IsSuccess || validation.Data is null)
            {
                _logger.LogWarning(
                    $"Home location '{location}' could not be verified while searching a range: {validation.ErrorMessage}"
                );

                return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_HomeLocationLabelRow>>(
                    $"The home location '{location}' could not be verified against Infor Visual: {validation.ErrorMessage}",
                    validation.Exception
                );
            }

            validationByLocation[location] = validation.Data;
        }

        var rows = new List<Model_HomeLocationLabelRow>();

        foreach (var match in matches)
        {
            var validation = validationByLocation[match.Location];
            var status = validation.Exists
                ? Enum_HomeLocationStatus.Ready
                : Enum_HomeLocationStatus.InvalidLocation;
            rows.Add(
                new Model_HomeLocationLabelRow(
                    match.PartNumber,
                    validation.Location,
                    status,
                    true
                )
            );
        }

        IReadOnlyList<Model_HomeLocationLabelRow> result = rows;
        return Model_Dao_Result_Factory.Success(result);
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result> SaveHomeLocationAsync(
        string partNumber,
        string location,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var trimmedPartNumber = partNumber?.Trim() ?? string.Empty;
        var normalizedLocation = Helper_RackLabelLocation.Normalize(location);

        if (trimmedPartNumber.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure(
                "A non-inventoried part number is required to save a home location."
            );
        }

        if (normalizedLocation.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure(
                $"No home location was entered for '{trimmedPartNumber}'."
            );
        }

        var partResult = await _dunnage.GetPartByIdAsync(trimmedPartNumber);
        cancellationToken.ThrowIfCancellationRequested();

        if (!partResult.IsSuccess || partResult.Data is null)
        {
            return Model_Dao_Result_Factory.Failure(
                $"The non-inventoried part '{trimmedPartNumber}' could not be loaded to save its home location."
            );
        }

        var part = partResult.Data;
        var storedLocation = Helper_RackLabelLocation.Normalize(part.HomeLocation);

        if (
            string.Equals(storedLocation, normalizedLocation, StringComparison.OrdinalIgnoreCase)
        )
        {
            return Model_Dao_Result_Factory.Success();
        }

        part.HomeLocation = normalizedLocation;
        var updateResult = await _dunnage.UpdatePartAsync(part);
        cancellationToken.ThrowIfCancellationRequested();

        if (!updateResult.IsSuccess)
        {
            _logger.LogWarning(
                $"The home location for non-inventoried part '{part.PartId}' could not be saved: {updateResult.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure(
                $"The home location for '{part.PartId}' could not be saved: {updateResult.ErrorMessage}",
                updateResult.Exception
            );
        }

        return Model_Dao_Result_Factory.Success();
    }
}
