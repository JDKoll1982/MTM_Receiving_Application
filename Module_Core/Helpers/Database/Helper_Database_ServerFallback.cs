using System;
using System.Collections.Generic;
using Microsoft.Extensions.Configuration;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Helpers.Database;

/// <summary>
/// Picks the MySQL server the app talks to at startup: the server in
/// <c>ConnectionStrings:MySql</c> when it answers, otherwise the spare server named by
/// <c>AppSettings:MySqlFallbackServer</c> (127.0.0.1 by default).
/// </summary>
/// <remarks>
/// <para>
/// The deployment tool has always resolved its server this way, and the app now uses the same rule, so
/// a PC that cannot see the shop server still starts instead of hanging on connect timeouts.
/// </para>
/// <para>
/// The probe is a real connection attempt, not a bare TCP connect. MySQL counts a socket that is opened
/// and closed before the handshake as a connection error toward <c>max_connect_errors</c> — measured on
/// the shop server, three bare TCP probes to port 3306 moved the host's handshake-error count by three —
/// and enough of those in a row make the server refuse the whole PC until someone runs <c>FLUSH HOSTS</c>.
/// A completed handshake clears that count instead of adding to it. A server that answers and then
/// refuses (a wrong password, a blocked host, no free connection) still counts as answered, so the
/// startup check keeps reporting the real reason rather than pretending nothing is there.
/// </para>
/// </remarks>
public static class Helper_Database_ServerFallback
{
    /// <summary>
    /// Configuration key that names the spare server. Optional; defaults to 172.16.1.104.
    /// </summary>
    public const string FallbackServerConfigurationKey = "AppSettings:MySqlFallbackServer";

    /// <summary>
    /// Server used when the configured one does not answer and no spare was configured.
    /// </summary>
    public const string DefaultFallbackServer = "127.0.0.1";

    /// <summary>
    /// Configuration key carrying the host that answered, so startup can report on it. Empty when
    /// nothing answered.
    /// </summary>
    public const string SelectedServerConfigurationKey = "Database:Startup:SelectedServer";

    /// <summary>
    /// Configuration key carrying the attempt log, written for the operator.
    /// </summary>
    public const string SummaryConfigurationKey = "Database:Startup:Summary";

    /// <summary>
    /// Configuration key saying whether the spare was used instead of the configured server.
    /// </summary>
    public const string UsedFallbackConfigurationKey = "Database:Startup:UsedFallback";

    /// <summary>
    /// How long the probe may take before the server counts as unavailable.
    /// </summary>
    public const int ProbeTimeoutMilliseconds = 2000;

    /// <summary>
    /// Builds the configuration values that should override <c>ConnectionStrings:MySql</c>.
    /// </summary>
    /// <returns>
    /// An empty dictionary when the configured server already answers (or when no fallback is
    /// reachable), so nothing is retargeted without a reason.
    /// </returns>
    public static IReadOnlyDictionary<string, string?> BuildConfigurationOverride(
        IConfiguration configuration,
        Func<string, int, bool>? canReach = null)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var resolution = Resolve(
            configuration.GetConnectionString("MySql"),
            configuration[FallbackServerConfigurationKey],
            canReach
        );

        return resolution.UsedFallback && resolution.ConnectionString is not null
            ? new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase)
            {
                ["ConnectionStrings:MySql"] = resolution.ConnectionString,
            }
            : new Dictionary<string, string?>(StringComparer.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Returns a connection string aimed at the spare server, or <c>null</c> when the configured
    /// server is reachable or no spare server answers.
    /// </summary>
    public static string? ResolveConnectionString(
        string? configuredConnectionString,
        string? fallbackServer = null,
        Func<string, int, bool>? canReach = null)
    {
        var resolution = Resolve(configuredConnectionString, fallbackServer, canReach);
        return resolution.UsedFallback ? resolution.ConnectionString : null;
    }

    /// <summary>
    /// Asks the configured server and then the spare, and reports what each said.
    /// </summary>
    /// <remarks>
    /// This is the version callers should use when the outcome matters. Returning only a nullable
    /// connection string cannot distinguish "the configured server answered, keep it" from
    /// "nothing answered", and the second case must stop the launch rather than leave every later
    /// call to fail on its own.
    /// </remarks>
    /// <param name="configuredConnectionString">The connection string from configuration.</param>
    /// <param name="fallbackServer">The spare host. Defaults to <see cref="DefaultFallbackServer"/>.</param>
    /// <param name="canReach">
    /// Reachability probe, injectable for tests. Defaults to a short real connection attempt on the
    /// credentials the connection string carries, because a bare TCP connect is what the server counts
    /// against this PC.
    /// </param>
    /// <returns>What answered, in the order it was asked.</returns>
    public static Model_DatabaseServerResolution Resolve(
        string? configuredConnectionString,
        string? fallbackServer = null,
        Func<string, int, bool>? canReach = null)
    {
        var attempts = new List<Model_DatabaseServerAttempt>();

        if (string.IsNullOrWhiteSpace(configuredConnectionString))
        {
            attempts.Add(new("(none)", 0, false, "is not configured"));
            return new Model_DatabaseServerResolution { Attempts = attempts };
        }

        MySqlConnectionStringBuilder builder;
        try
        {
            builder = new MySqlConnectionStringBuilder(configuredConnectionString);
        }
        catch (Exception exception) when (IsUnparsable(exception))
        {
            // An unparsable connection string is reported by the normal connection path too, but
            // startup still has to say something useful about it.
            attempts.Add(new("(unreadable)", 0, false, "is not a readable connection string"));
            return new Model_DatabaseServerResolution { Attempts = attempts };
        }

        var probe =
            canReach
            ?? ((server, port) => CanAnswer(builder, server, port));
        var primaryServer = builder.Server?.Trim() ?? string.Empty;
        var port = (int)builder.Port;

        if (string.IsNullOrWhiteSpace(primaryServer))
        {
            attempts.Add(new("(none)", port, false, "is not named in the connection string"));
            return new Model_DatabaseServerResolution { Attempts = attempts };
        }

        if (probe(primaryServer, port))
        {
            attempts.Add(new(primaryServer, port, true, "answered"));
            return new Model_DatabaseServerResolution
            {
                ConnectionString = builder.ConnectionString,
                SelectedServer = primaryServer,
                Attempts = attempts,
            };
        }

        attempts.Add(new(primaryServer, port, false, "did not answer"));

        var spareServer = string.IsNullOrWhiteSpace(fallbackServer)
            ? DefaultFallbackServer
            : fallbackServer.Trim();

        if (string.Equals(spareServer, primaryServer, StringComparison.OrdinalIgnoreCase))
        {
            return new Model_DatabaseServerResolution { Attempts = attempts };
        }

        if (probe(spareServer, port) is false)
        {
            attempts.Add(new(spareServer, port, false, "did not answer"));
            return new Model_DatabaseServerResolution { Attempts = attempts };
        }

        attempts.Add(new(spareServer, port, true, "answered"));
        builder.Server = spareServer;
        return new Model_DatabaseServerResolution
        {
            ConnectionString = builder.ConnectionString,
            SelectedServer = spareServer,
            UsedFallback = true,
            Attempts = attempts,
        };
    }

    /// <summary>
    /// Names the server a connection string points at, for logging.
    /// </summary>
    public static string? DescribeTargetServer(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return null;
        }

        try
        {
            var builder = new MySqlConnectionStringBuilder(connectionString);
            return string.IsNullOrWhiteSpace(builder.Server)
                ? null
                : $"{builder.Server}:{builder.Port}";
        }
        catch (Exception exception) when (IsUnparsable(exception))
        {
            return null;
        }
    }

    /// <summary>
    /// MySql.Data reports a malformed connection string with its own exception type, so the
    /// shape check covers the three ways a string can fail to parse.
    /// </summary>
    private static bool IsUnparsable(Exception exception) =>
        exception is ArgumentException or FormatException or MySqlException;

    /// <summary>
    /// Asks a host whether it is there, by trying to connect to it. A completed handshake answers yes,
    /// and a server that completes the handshake then refuses (a wrong password, a blocked host, no free
    /// connection) also answers yes: it is present, and the reason it refused is the startup check's to
    /// report. A host that cannot be reached, or does not speak MySQL, answers no.
    /// </summary>
    /// <remarks>
    /// The attempt is deliberately a real one rather than a TCP connect: the server counts a socket that
    /// closes before the handshake as a connection error, and a host that collects enough of them is
    /// blocked outright. A successful handshake clears that count.
    /// </remarks>
    /// <param name="template">The configured connection string, which carries the credentials.</param>
    /// <param name="server">The host to ask.</param>
    /// <param name="port">The port to ask on.</param>
    private static bool CanAnswer(MySqlConnectionStringBuilder template, string server, int port)
    {
        try
        {
            var attempt = new MySqlConnectionStringBuilder(template.ConnectionString)
            {
                Server = server,
                Port = (uint)port,
                ConnectionTimeout = (uint)Math.Max(1, ProbeTimeoutMilliseconds / 1000),

                // The probe is a one-off: it must not leave a pool behind for a host the app may not use,
                // and must not borrow a pooled connection that was opened against another server.
                Pooling = false,
            };

            using var connection = new MySqlConnection(attempt.ConnectionString);
            connection.Open();

            return true;
        }
        catch (MySqlException exception)
        {
            // 1042 (and 0 on older drivers) is the driver's own "could not reach any host"; anything else
            // came from a server that answered (access denied, host blocked, too many connections,
            // unknown database).
            return CameFromAServer(exception.Number);
        }
        catch (Exception exception) when (exception is InvalidOperationException or TimeoutException)
        {
            return false;
        }
    }

    /// <summary>
    /// Driver error number for "could not reach any of the specified hosts".
    /// </summary>
    /// <remarks>
    /// MySql.Data 9.7 reports an unreachable host as 1042 and wraps a socket timeout in the inner
    /// exception; older drivers used 0. Measured against a closed port, a host with no listener, and an
    /// unroutable address, all three came back as 1042. Treating 0 as the only "nothing answered" result
    /// made every dead host look alive, so the spare server was never chosen.
    /// </remarks>
    public const int UnreachableHostErrorNumber = 1042;

    /// <summary>
    /// Whether a driver error number means a server answered. <see cref="UnreachableHostErrorNumber"/>
    /// (and 0 on older drivers) is the driver's own "could not reach any host"; every other number came
    /// back from a MySQL server that was there and said no.
    /// </summary>
    /// <param name="driverErrorNumber">The number on the driver's exception.</param>
    /// <returns>True when a server answered, false when nothing was reached.</returns>
    public static bool CameFromAServer(int driverErrorNumber) =>
        driverErrorNumber is not 0 and not UnreachableHostErrorNumber;
}
