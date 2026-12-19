using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.Database;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Live-first / cache-second read algorithm for Receiving: a successful live read wins (including an empty
/// result), only confirmed unreachability reads the mirror, and every other failure surfaces.
/// </summary>
public sealed class Service_InforVisualQueryGateway : Interface_InforVisualQueryGateway
{
    private const int DefaultCommandTimeoutSeconds = 15;
    private const int BoundedConnectTimeoutSeconds = 2;

    private readonly string _connectionString;
    private readonly IService_LoggingUtility? _logger;
    private readonly Interface_InforVisualReachabilityDetector? _detector;
    private readonly Interface_InforVisualMirrorReader? _mirrorReader;

    public Service_InforVisualQueryGateway(
        string connectionString,
        IService_LoggingUtility? logger = null,
        Interface_InforVisualReachabilityDetector? detector = null,
        Interface_InforVisualMirrorReader? mirrorReader = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
        _logger = logger;
        _detector = detector;
        _mirrorReader = mirrorReader;
    }

    public async Task<Model_InforVisualQueryResult> ReadAsync(
        string shapeKey,
        string liveQueryResourcePath,
        IReadOnlyDictionary<string, object?> liveParameters,
        IReadOnlyDictionary<string, object?> cacheParameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(shapeKey);
        ArgumentException.ThrowIfNullOrWhiteSpace(liveQueryResourcePath);
        ArgumentNullException.ThrowIfNull(liveParameters);
        ArgumentNullException.ThrowIfNull(cacheParameters);

        // A settled verdict is reused rather than rediscovering it through another connect timeout.
        if (_detector?.Current == Model_InforVisualReadStatus.Cached)
        {
            return await ReadFromMirrorAsync(shapeKey, cacheParameters, cancellationToken).ConfigureAwait(false);
        }

        string script;
        try
        {
            script = Helper_SqlQueryLoader.LoadAndPrepareQuery(liveQueryResourcePath);
        }
        catch (Exception exception)
        {
            _logger?.LogError($"Infor Visual read script '{liveQueryResourcePath}' could not be loaded: {exception.Message}", exception);
            return Model_InforVisualQueryResult.Failed(
                $"Infor Visual read script '{liveQueryResourcePath}' could not be loaded.");
        }

        try
        {
            await using var connection = new SqlConnection(BoundConnectAttempt(_connectionString));
            await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

            await using var command = new SqlCommand(script, connection)
            {
                CommandType = CommandType.Text,
                CommandTimeout = DefaultCommandTimeoutSeconds,
            };
            AddParameters(command, liveParameters);

            await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
            var rows = await ReadRowsAsync(reader, cancellationToken).ConfigureAwait(false);
            return Model_InforVisualQueryResult.Ok(rows, servedFromCache: false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            var unreachable = Service_InforVisualErrorClassifier.IsUnreachable(
                exception,
                cancellationToken.IsCancellationRequested);

            _logger?.LogError(
                $"Infor Visual read for shape '{shapeKey}' failed ({(unreachable ? "unreachable" : "query fault")}): {exception.Message}",
                exception);

            if (!unreachable)
            {
                return Model_InforVisualQueryResult.Failed($"Infor Visual query failed: {exception.Message}");
            }

            return await ReadFromMirrorAsync(shapeKey, cacheParameters, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task<Model_InforVisualQueryResult> ReadFromMirrorAsync(
        string shapeKey,
        IReadOnlyDictionary<string, object?> cacheParameters,
        CancellationToken cancellationToken)
    {
        if (_mirrorReader is null)
        {
            return Model_InforVisualQueryResult.Failed(
                $"Infor Visual is unreachable and no mirror cache is configured for shape '{shapeKey}'.");
        }

        try
        {
            var rows = await _mirrorReader
                .ExecuteQueryAsync(InforVisualCacheShapeCatalog.GetProcedureName(shapeKey), cacheParameters, cancellationToken)
                .ConfigureAwait(false);
            return Model_InforVisualQueryResult.Ok(rows, servedFromCache: true);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger?.LogError(
                $"Infor Visual is unreachable and the mtm_mock mirror read for shape '{shapeKey}' failed: {exception.Message}",
                exception);
            return Model_InforVisualQueryResult.Failed(
                $"Infor Visual is unreachable and the cached read failed: {exception.Message}");
        }
    }

    internal static string BoundConnectAttempt(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        try
        {
            var builder = new SqlConnectionStringBuilder(connectionString) { ConnectRetryCount = 0 };
            builder.ConnectTimeout = Math.Min(builder.ConnectTimeout, BoundedConnectTimeoutSeconds);
            return builder.ConnectionString;
        }
        catch (ArgumentException)
        {
            return connectionString;
        }
    }

    private static void AddParameters(SqlCommand command, IReadOnlyDictionary<string, object?> parameters)
    {
        foreach (var parameter in parameters)
        {
            var name = parameter.Key.StartsWith('@') ? parameter.Key : $"@{parameter.Key}";
            command.Parameters.AddWithValue(name, parameter.Value ?? DBNull.Value);
        }
    }

    private static async Task<List<IReadOnlyDictionary<string, object?>>> ReadRowsAsync(
        DbDataReader reader,
        CancellationToken cancellationToken)
    {
        var rows = new List<IReadOnlyDictionary<string, object?>>();
        while (await reader.ReadAsync(cancellationToken).ConfigureAwait(false))
        {
            var row = new Dictionary<string, object?>(StringComparer.OrdinalIgnoreCase);
            for (var index = 0; index < reader.FieldCount; index++)
            {
                row[reader.GetName(index)] = reader.IsDBNull(index) ? null : reader.GetValue(index);
            }

            rows.Add(row);
        }

        return rows;
    }
}
