using System;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Resolves the dedicated <c>mtm_mock</c> connection without persisting a password.
/// </summary>
/// <remarks>
/// Resolution order: <c>MTM_MOCK_DB_CONNECTION_STRING</c> when set, otherwise the application's configured
/// MySQL connection with its database replaced by <c>mtm_mock</c>. The cache is never the application's own
/// database (<c>mtm_receiving_application</c>) or its cloned test database.
/// </remarks>
public sealed class Service_InforVisualMirrorConnectionProvider
{
    /// <summary>Environment variable naming a complete connection string for the <c>mtm_mock</c> cache.</summary>
    public const string MockConnectionStringEnvironmentVariable = "MTM_MOCK_DB_CONNECTION_STRING";

    /// <summary>Name of the dedicated mirror schema.</summary>
    public const string MirrorDatabaseName = "mtm_mock";

    private readonly Func<string?> _applicationConnectionStringProvider;

    /// <summary>Creates the provider.</summary>
    /// <param name="applicationConnectionStringProvider">
    /// Supplies the application's configured MySQL connection string, or <see langword="null"/> when none.
    /// </param>
    public Service_InforVisualMirrorConnectionProvider(Func<string?> applicationConnectionStringProvider)
    {
        _applicationConnectionStringProvider = applicationConnectionStringProvider
            ?? throw new ArgumentNullException(nameof(applicationConnectionStringProvider));
    }

    /// <summary>Resolves the <c>mtm_mock</c> connection string, or <see langword="null"/> when none is configured.</summary>
    public string? Resolve()
    {
        var dedicated = Environment.GetEnvironmentVariable(MockConnectionStringEnvironmentVariable);
        if (!string.IsNullOrWhiteSpace(dedicated))
        {
            return WithMirrorDatabase(dedicated);
        }

        var applicationConnectionString = _applicationConnectionStringProvider();
        return string.IsNullOrWhiteSpace(applicationConnectionString)
            ? null
            : WithMirrorDatabase(applicationConnectionString);
    }

    private static string WithMirrorDatabase(string connectionString)
    {
        try
        {
            var builder = new MySqlConnectionStringBuilder(connectionString)
            {
                Database = MirrorDatabaseName,
            };
            return builder.ConnectionString;
        }
        catch (ArgumentException)
        {
            throw new InvalidOperationException(
                $"The configured MySQL connection string could not be parsed for the '{MirrorDatabaseName}' mirror database.");
        }
    }
}
