using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Validates rack label locations against the read-only Infor Visual warehouse location table.
/// </summary>
public sealed class Service_LabelRack : IService_LabelRack
{
    /// <summary>The warehouse every MTM location check is scoped to.</summary>
    public const string DefaultWarehouseCode = "002";

    private readonly IService_InforVisual _inforVisual;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the rack label location service.</summary>
    /// <param name="inforVisual">The read-only Infor Visual service.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelRack(IService_InforVisual inforVisual, IService_LoggingUtility logger)
    {
        _inforVisual = inforVisual ?? throw new ArgumentNullException(nameof(inforVisual));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<Model_RackLabelLocationRow>> ValidateLocationAsync(
        string location,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        var normalized = Helper_RackLabelLocation.Normalize(location);

        if (normalized.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<Model_RackLabelLocationRow>(
                "Enter a location to validate."
            );
        }

        var existsResult = await _inforVisual.LocationExistsAsync(
            normalized,
            DefaultWarehouseCode
        );
        cancellationToken.ThrowIfCancellationRequested();

        if (!existsResult.IsSuccess)
        {
            _logger.LogWarning(
                $"Rack label location '{normalized}' could not be verified against Infor Visual: {existsResult.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<Model_RackLabelLocationRow>(
                $"Location '{normalized}' could not be verified against Infor Visual: {existsResult.ErrorMessage}",
                existsResult.Exception
            );
        }

        return Model_Dao_Result_Factory.Success(
            new Model_RackLabelLocationRow(normalized, existsResult.Data)
        );
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result<IReadOnlyList<Model_RackLabelLocationRow>>> ValidateLocationsAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default
    )
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (locations is null || locations.Count == 0)
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_RackLabelLocationRow>>(
                "There are no locations to validate."
            );
        }

        var normalized = locations.Select(Helper_RackLabelLocation.Normalize).ToList();

        if (normalized.Any(static location => location.Length == 0))
        {
            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_RackLabelLocationRow>>(
                "Every label location must have a value."
            );
        }

        if (normalized.Count == 1)
        {
            var single = await ValidateLocationAsync(normalized[0], cancellationToken);

            if (!single.IsSuccess || single.Data is null)
            {
                return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_RackLabelLocationRow>>(
                    single.ErrorMessage,
                    single.Exception
                );
            }

            IReadOnlyList<Model_RackLabelLocationRow> singleRows =
                (Model_RackLabelLocationRow[])[single.Data];

            return Model_Dao_Result_Factory.Success(singleRows);
        }

        var maxResults = Math.Min(500, normalized.Count + 20);
        var rangeResult = await _inforVisual.GetLocationsInRangeAsync(
            normalized[0],
            normalized[^1],
            DefaultWarehouseCode,
            maxResults
        );
        cancellationToken.ThrowIfCancellationRequested();

        if (!rangeResult.IsSuccess || rangeResult.Data is null)
        {
            _logger.LogWarning(
                $"Rack label locations '{normalized[0]}' to '{normalized[^1]}' could not be verified against Infor Visual: {rangeResult.ErrorMessage}"
            );

            return Model_Dao_Result_Factory.Failure<IReadOnlyList<Model_RackLabelLocationRow>>(
                $"The locations could not be verified against Infor Visual: {rangeResult.ErrorMessage}",
                rangeResult.Exception
            );
        }

        var existing = new HashSet<string>(
            rangeResult
                .Data.Select(row => row.LocationId?.Trim().ToUpperInvariant() ?? string.Empty)
                .Where(static id => id.Length > 0),
            StringComparer.OrdinalIgnoreCase
        );

        IReadOnlyList<Model_RackLabelLocationRow> rows = normalized
            .Select(location => new Model_RackLabelLocationRow(location, existing.Contains(location)))
            .ToList();

        return Model_Dao_Result_Factory.Success(rows);
    }
}
