using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Resolves the parts and home locations printed on the MTM Home Location Label, reading Infor Visual
/// and the receiving app's non-inventoried parts list, and saves a non-inventoried part's home location.
/// </summary>
public interface IService_LabelHomeLocation
{
    /// <summary>
    /// Searches both the non-inventoried parts list and Infor Visual for part numbers matching the text.
    /// A part held in both lists is offered once, as the non-inventoried part.
    /// </summary>
    /// <param name="term">The full or partial part number the operator typed.</param>
    /// <param name="cancellationToken">Cancels the search before it runs.</param>
    /// <returns>The matching parts, non-inventoried first, or a failure when neither source could be read.</returns>
    public Task<Model_Dao_Result<IReadOnlyList<Model_HomeLocationPartSuggestion>>> SearchPartsAsync(
        string term,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Confirms a part number exists in the non-inventoried parts list or in Infor Visual. When it is in
    /// both, the non-inventoried part wins and its saved home location is returned with it.
    /// </summary>
    /// <param name="partNumber">The exact part number to resolve.</param>
    /// <param name="cancellationToken">Cancels the check before it runs.</param>
    /// <returns>The resolved part, or a failure naming why it cannot be used.</returns>
    public Task<Model_Dao_Result<Model_HomeLocationPartResolution>> ResolvePartAsync(
        string partNumber,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists every receiving-app non-inventoried part whose saved home location falls inside an
    /// inclusive start-to-stop rack range, using the same range rules as the MTM Rack Label, and checks
    /// each distinct home location against Infor Visual so the returned rows carry their Ready or
    /// Invalid location status.
    /// </summary>
    /// <param name="startLocation">The start location typed by the operator.</param>
    /// <param name="stopLocation">The stop location typed by the operator.</param>
    /// <param name="cancellationToken">Cancels the search before it runs.</param>
    /// <returns>The matching parts ordered by home location and part number, or a failure naming the range or read problem.</returns>
    public Task<Model_Dao_Result<IReadOnlyList<Model_HomeLocationLabelRow>>> GetPartsInRangeAsync(
        string startLocation,
        string stopLocation,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Checks one location against Infor Visual and returns its canonical spelling. This is the same
    /// check the MTM Rack Label uses.
    /// </summary>
    /// <param name="location">The location text the operator entered.</param>
    /// <param name="cancellationToken">Cancels the check before it runs.</param>
    /// <returns>The canonical location with its Found/Missing state, or a failure when it could not be checked.</returns>
    public Task<Model_Dao_Result<Model_RackLabelLocationRow>> ValidateLocationAsync(
        string location,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Saves a home location on a non-inventoried part without touching any other field. Infor Visual
    /// parts are never written, so callers must only pass non-inventoried part numbers.
    /// </summary>
    /// <param name="partNumber">The non-inventoried part whose home location is being saved.</param>
    /// <param name="location">The validated, canonical location to store.</param>
    /// <param name="cancellationToken">Cancels the save before it runs.</param>
    /// <returns>Success, including when the stored value already matched, or the failure that stopped the save.</returns>
    public Task<Model_Dao_Result> SaveHomeLocationAsync(
        string partNumber,
        string location,
        CancellationToken cancellationToken = default
    );
}
