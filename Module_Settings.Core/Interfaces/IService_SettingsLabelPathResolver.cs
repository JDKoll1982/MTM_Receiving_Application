using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Models;

namespace MTM_Receiving_Application.Module_Settings.Core.Interfaces;

/// <summary>
/// Resolves a module's master label output path across the footer button, user and system settings.
/// </summary>
public interface IService_SettingsLabelPathResolver
{
    /// <summary>
    /// Returns the first configured path, or an empty string with success when nothing is configured.
    /// </summary>
    Task<Model_Dao_Result<string>> ResolveAsync(Model_SettingsLabelPathRequest request);
}
