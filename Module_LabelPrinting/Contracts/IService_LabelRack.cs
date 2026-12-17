using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Checks rack label locations against Infor Visual's stored warehouse locations.
/// </summary>
public interface IService_LabelRack
{
    /// <summary>
    /// Checks one location against Infor Visual and returns its canonical spelling with the result.
    /// </summary>
    /// <param name="location">The location text the operator entered.</param>
    /// <param name="cancellationToken">Cancels the check before it runs.</param>
    /// <returns>The location row with its Found/Missing state, or a failure when the check could not run.</returns>
    public Task<Model_Dao_Result<Model_RackLabelLocationRow>> ValidateLocationAsync(
        string location,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Checks every generated location against Infor Visual. A range is checked with one range read so
    /// a 99-label run does not open 99 connections.
    /// </summary>
    /// <param name="locations">The canonical locations in print order.</param>
    /// <param name="cancellationToken">Cancels the check before it runs.</param>
    /// <returns>One row per location with its Found/Missing state, or a failure when the check could not run.</returns>
    public Task<Model_Dao_Result<IReadOnlyList<Model_RackLabelLocationRow>>> ValidateLocationsAsync(
        IReadOnlyList<string> locations,
        CancellationToken cancellationToken = default
    );
}
