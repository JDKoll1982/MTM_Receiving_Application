using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Contracts;

/// <summary>
/// The one store a print setup lives in, keyed by print type and operator. Reads are total: a missing or
/// unreadable payload yields a default setup and never blocks printing.
/// </summary>
public interface IService_SharedPrintSettings
{
    /// <summary>Reads the setup saved for a print type by the signed-in operator.</summary>
    /// <param name="printTypeKey">The print type's stable key from the catalogue.</param>
    /// <returns>The saved setup, or the print type's defaults when nothing usable is stored.</returns>
    Task<Model_PrintSetup> GetAsync(string printTypeKey);

    /// <summary>Saves a setup for a print type, stamped with the time it was written.</summary>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <param name="setup">The setup to keep.</param>
    /// <returns>The outcome of the write.</returns>
    Task<Model_Dao_Result> SaveAsync(string printTypeKey, Model_PrintSetup setup);

    /// <summary>
    /// Clears the printer-specific fields a print type is using, keeping the print type's own defaults.
    /// This is what <c>Use printer defaults</c> calls.
    /// </summary>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <returns>The outcome of the write.</returns>
    Task<Model_Dao_Result> ApplyDefaultsAsync(string printTypeKey);

    /// <summary>
    /// Moves the older per-label setups onto their print types, once per operator. Nothing is deleted:
    /// the legacy rows stay as the record of what moved.
    /// </summary>
    /// <returns>The outcome of the migration.</returns>
    Task<Model_Dao_Result> MigrateLegacySetupsAsync();
}
