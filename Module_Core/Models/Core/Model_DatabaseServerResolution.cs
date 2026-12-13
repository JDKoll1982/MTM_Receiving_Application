using System;
using System.Collections.Generic;
using System.Linq;

namespace MTM_Receiving_Application.Module_Core.Models.Core;

/// <summary>
/// One host the startup database check asked, and what it said.
/// </summary>
/// <remarks>
/// The outcome is written for the operator, because a failure to reach any database ends the
/// launch and this text is what they are shown. It must read on its own, without the code.
/// </remarks>
/// <param name="Server">The host that was asked.</param>
/// <param name="Port">The port that was asked.</param>
/// <param name="Answered">True when the host answered.</param>
/// <param name="Outcome">What happened, in words.</param>
public sealed record Model_DatabaseServerAttempt(
    string Server,
    int Port,
    bool Answered,
    string Outcome
)
{
    /// <summary>Host and port, written the way an operator would say it.</summary>
    public string Target => $"{Server}:{Port}";
}

/// <summary>
/// The result of asking the configured server and then the spare server, in that order.
/// </summary>
/// <remarks>
/// An unset <see cref="SelectedServer"/> means nothing answered, and that is the single case the
/// application must refuse to start from. Resolving it as "keep the configured server and hope" is
/// what let a launch continue into every later call failing one at a time.
/// </remarks>
public sealed class Model_DatabaseServerResolution
{
    /// <summary>
    /// The connection string to use, aimed at <see cref="SelectedServer"/>. Null when nothing
    /// answered.
    /// </summary>
    public string? ConnectionString { get; init; }

    /// <summary>The host that answered, or null when none did.</summary>
    public string? SelectedServer { get; init; }

    /// <summary>True when the configured server did not answer and the spare was used instead.</summary>
    public bool UsedFallback { get; init; }

    /// <summary>Every host that was asked, in the order it was asked.</summary>
    public IReadOnlyList<Model_DatabaseServerAttempt> Attempts { get; init; } = (Model_DatabaseServerAttempt[])[];

    /// <summary>True when some host answered.</summary>
    public bool Succeeded => !string.IsNullOrWhiteSpace(SelectedServer);

    /// <summary>
    /// The attempts as one readable block, for a log entry or the body of the failure dialog.
    /// </summary>
    public string Describe() =>
        Attempts.Count == 0
            ? "No database server was checked."
            : string.Join(
                Environment.NewLine,
                Attempts.Select(attempt => $"- {attempt.Target} {attempt.Outcome}")
            );
}
