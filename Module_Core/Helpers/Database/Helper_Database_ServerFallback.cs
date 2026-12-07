using System;
using System.Collections.Generic;
using System.Net.Sockets;
using System.Threading;
using Microsoft.Extensions.Configuration;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Helpers.Database;

/// <summary>
/// Picks the MySQL server the app talks to at startup: the server in
/// <c>ConnectionStrings:MySql</c> when it answers, otherwise the spare server (172.16.1.104 by default).
/// </summary>
/// <remarks>
/// The deployment tool has always resolved its server this way, and the app now uses the same rule, so
/// a PC that cannot see the shop server still starts instead of hanging on connect timeouts.
/// The probe is a TCP connect with a short budget; it never proves credentials, only reachability, so a
/// wrong password still surfaces as a sign-in failure instead of a silent retarget.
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
    /// Reachability probe, injectable for tests. Defaults to a short TCP connect.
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

        var probe = canReach ?? CanReach;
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

    private static bool CanReach(string server, int port)
    {
        try
        {
            using var client = new TcpClient();
            using var cancellation = new CancellationTokenSource(ProbeTimeoutMilliseconds);
            client.ConnectAsync(server, port, cancellation.Token).AsTask().GetAwaiter().GetResult();
            return client.Connected;
        }
        catch (Exception exception)
            when (exception is SocketException
                or OperationCanceledException
                or AggregateException
                or ArgumentException)
        {
            return false;
        }
    }
}
