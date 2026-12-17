using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.Contracts;

/// <summary>
/// Resolves the parts, dies (FGT#) and die locations printed on the MTM Die Location Label, strictly
/// from the read-only Infor Visual database.
/// </summary>
public interface IService_LabelDieLocation
{
    /// <summary>
    /// Searches Infor Visual part numbers for the page's autosuggest.
    /// </summary>
    /// <param name="term">The full or partial part number the operator typed.</param>
    /// <param name="cancellationToken">Cancels the search before it runs.</param>
    /// <returns>The matching Infor Visual parts, or a failure when Infor Visual could not be read.</returns>
    public Task<Model_Dao_Result<IReadOnlyList<Model_FuzzySearchResult>>> SearchPartsAsync(
        string term,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Resolves one part number to its die (FGT#) and die location in Infor Visual and refuses any part
    /// that has no usable die association, the placeholder die FGT0001-01, a missing die location, or a
    /// die location that does not exist in warehouse 002.
    /// </summary>
    /// <param name="partNumber">The part number the operator entered.</param>
    /// <param name="cancellationToken">Cancels the lookup before it runs.</param>
    /// <returns>The validated part/die/location entry, or the reason it cannot be printed.</returns>
    public Task<Model_Dao_Result<Model_DieLocationPartEntry>> ResolvePartAsync(
        string partNumber,
        CancellationToken cancellationToken = default
    );

    /// <summary>
    /// Lists every printable part/die entry whose die location falls inside an inclusive start-to-stop
    /// location range, using the same range rules as the MTM Rack Label. Dies without a real warehouse
    /// location and the placeholder die FGT0001-01 are excluded.
    /// </summary>
    /// <param name="startLocation">The start location typed by the operator.</param>
    /// <param name="stopLocation">The stop location typed by the operator.</param>
    /// <param name="cancellationToken">Cancels the lookup before it runs.</param>
    /// <returns>The validated entries ordered by location, die and part, or the range or read failure.</returns>
    public Task<Model_Dao_Result<IReadOnlyList<Model_DieLocationPartEntry>>> GetDiesInRangeAsync(
        string startLocation,
        string stopLocation,
        CancellationToken cancellationToken = default
    );
}
