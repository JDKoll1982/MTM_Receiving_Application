using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Settings.Core.Interfaces;

/// <summary>
/// Reads one user-scoped settings value for the signed-in session without going through the
/// metadata registry, which is how the per-user label path keys are stored.
/// </summary>
public interface IService_SettingsUserValues
{
    /// <summary>
    /// Gets the stored value for the signed-in user.
    /// </summary>
    /// <returns>The stored value, or an empty string when there is no session, no row, or the read fails.</returns>
    Task<string> GetAsync(string category, string key);
}
