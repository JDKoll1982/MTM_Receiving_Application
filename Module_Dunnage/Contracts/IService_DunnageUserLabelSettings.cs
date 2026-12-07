using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Dunnage.Contracts;

/// <summary>
/// Service contract for user-scoped Dunnage label path settings.
/// </summary>
public interface IService_DunnageUserLabelSettings
{
    /// <summary>
    /// Gets the current user's Dunnage label file path.
    /// </summary>
    /// <returns>The configured path, or empty string if not set.</returns>
    Task<string> GetDunnageLabelPathAsync();

    /// <summary>
    /// Gets the current user's Master Dunnage label file path.
    /// </summary>
    /// <returns>The configured path, or empty string if not set.</returns>
    Task<string> GetMasterLabelPathAsync();

    /// <summary>
    /// Saves the current user's Dunnage label file path.
    /// </summary>
    /// <param name="path">The path to save.</param>
    Task SaveDunnageLabelPathAsync(string path);

    /// <summary>
    /// Saves the current user's Master Dunnage label file path.
    /// </summary>
    /// <param name="path">The path to save.</param>
    Task SaveMasterLabelPathAsync(string path);
    /// Gets the current user's mini Dunnage label file path.
    /// </summary>
    /// <returns>The configured path, or empty string if not set.</returns>
    Task<string> GetMiniDunnageLabelPathAsync();

    /// <summary>
    /// Saves the current user's mini Dunnage label file path.
    /// </summary>
    /// <param name="path">The path to save.</param>
    Task SaveMiniDunnageLabelPathAsync(string path);
}
