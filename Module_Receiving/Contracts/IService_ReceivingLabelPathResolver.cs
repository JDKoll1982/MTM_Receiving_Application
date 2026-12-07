using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Receiving.Contracts;

/// <summary>
/// Resolves the receiving label file the signed-in operator configured.
/// </summary>
/// <remarks>
/// Three stores can hold a receiving label path, and only one of them has an editor: the user's
/// Receiving footer button on the LabelView settings page. The user-scoped label path and the
/// application-wide key are older homes for the same value. Every screen that opens the receiving
/// label asks this service instead of choosing a store of its own.
/// </remarks>
public interface IService_ReceivingLabelPathResolver
{
    /// <summary>
    /// Gets the first configured receiving label path that points to an existing .lbl file: the
    /// operator's Receiving button, then the user-scoped label path, then the application-wide path.
    /// </summary>
    /// <returns>The resolved path, or an empty string when no store holds a usable path.</returns>
    Task<string> ResolveAsync();

    /// <summary>
    /// Gets the first configured mini receiving label path that points to an existing .lbl file:
    /// the operator's Mini Receiving button, then the user-scoped label path, then the
    /// application-wide path.
    /// </summary>
    /// <returns>The resolved path, or an empty string when no store holds a usable path.</returns>
    Task<string> ResolveMiniAsync();
}
