using System;

namespace MTM_Receiving_Application.Module_Core.Helpers.Database;

/// <summary>
/// The sentence an operator reads when the database refused the connection.
/// </summary>
/// <remarks>
/// A reachable port and a server that refuses are different facts, and the dialog that showed only "did
/// not accept a connection" beside "the server answered" read as a contradiction. The server's own
/// sentence says why — a blocked host, a wrong password, too many connections — and one of those
/// refusals cannot be fixed by trying again, so it says what to ask for instead.
/// </remarks>
public static class Helper_Database_ConnectFailure
{
    /// <summary>The part of error 1129 that says the host has been cut off.</summary>
    private const string BlockedMarker = "blocked because of many connection errors";

    /// <summary>
    /// Builds the dialog's body from what the startup check knows.
    /// </summary>
    /// <param name="server">The server the configuration resolved to.</param>
    /// <param name="summary">What the startup probe recorded about the servers it tried.</param>
    /// <param name="exception">The failure the driver reported, when there is one.</param>
    /// <returns>The message, as the dialog shows it.</returns>
    public static string Describe(string server, string summary, Exception? exception)
    {
        var reason = exception?.GetBaseException().Message?.Trim() ?? string.Empty;
        var newLine = Environment.NewLine;
        var message = new System.Text.StringBuilder();

        message.Append($"The database server {server} did not accept a connection.");

        if (reason.Length > 0)
        {
            message.Append(newLine).Append(newLine).Append(reason);
        }

        message.Append(newLine).Append(newLine).Append(summary ?? string.Empty);

        if (reason.Contains(BlockedMarker, StringComparison.OrdinalIgnoreCase))
        {
            message
                .Append(newLine)
                .Append(newLine)
                .Append(
                    "The server has blocked this PC after too many failed connection attempts, so "
                        + "trying again will not help. Ask IT to run FLUSH HOSTS on the server "
                        + "(mysqladmin flush-hosts), then start the application again."
                );
        }

        message
            .Append(newLine)
            .Append(newLine)
            .Append("The application cannot start without the database.");

        return message.ToString();
    }
}
