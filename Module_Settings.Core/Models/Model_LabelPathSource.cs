namespace MTM_Receiving_Application.Module_Settings.Core.Models;

/// <summary>
/// Tells the label path resolver which MainWindow button and which settings keys hold one label
/// file, so every module resolves its path the same way instead of each owning a private copy.
/// </summary>
public sealed record Model_LabelPathSource
{
    /// <summary>Gets the id of the MainWindow footer button that carries the operator's path.</summary>
    public required string ButtonId { get; init; }

    /// <summary>
    /// Gets the button label to match when the button was created by hand and therefore carries a
    /// generated id. Empty means the id is the only identity.
    /// </summary>
    public string ButtonLabel { get; init; } = string.Empty;

    /// <summary>Gets the user-scoped category that holds the operator's path.</summary>
    public required string UserCategory { get; init; }

    /// <summary>Gets the user-scoped key that holds the operator's path.</summary>
    public required string UserKey { get; init; }

    /// <summary>Gets the system-scoped category used as the last fallback.</summary>
    public required string SystemCategory { get; init; }

    /// <summary>Gets the system-scoped key used as the last fallback.</summary>
    public required string SystemKey { get; init; }
}
