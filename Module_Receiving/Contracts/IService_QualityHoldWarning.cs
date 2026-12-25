using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Receiving.Models;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;

/// <summary>
/// The one quality-hold policy shared by Manual Entry and Edit Mode: part classification, the initial
/// hold notice, and the save-time confirmation. Both entry modes delegate here so wording, styling
/// and classification cannot drift between them.
/// </summary>
public interface IService_QualityHoldWarning
{
    /// <summary>
    /// Classifies a part under the shared quality-hold policy.
    /// </summary>
    /// <param name="partID">The part ID to check</param>
    /// <returns>The quality-hold restriction type, or an empty string when the part needs no hold</returns>
    string GetRestrictionType(string? partID);

    /// <summary>
    /// Determines if a part ID requires quality hold under the shared classification policy.
    /// </summary>
    /// <param name="partID">The part ID to check</param>
    /// <returns>True if part requires quality hold</returns>
    bool IsRestrictedPart(string? partID);

    /// <summary>
    /// Shows the initial hold notice for a restricted part. This notice is distinct from the save-time
    /// confirmation and never substitutes for it.
    /// </summary>
    /// <param name="partID">The part ID to check</param>
    /// <param name="load">Optional receiving load context</param>
    /// <returns>True if the notice was acknowledged, or no hold applies; false if cancelled</returns>
    Task<bool> CheckAndWarnAsync(string? partID, Model_ReceivingLoad? load = null);

    /// <summary>
    /// The single save-time confirmation entry point, used by Manual Entry, Edit Mode and the save
    /// workflow alike. Shows the shared acknowledgment for the loads that still require one.
    /// </summary>
    /// <param name="loadsWithHolds">Loads that still require the save-time acknowledgment</param>
    /// <returns>True only when the operator confirms; false when cancelled or no dialog can be shown</returns>
    Task<bool> ConfirmBeforeSaveAsync(IReadOnlyList<Model_ReceivingLoad> loadsWithHolds);
}
