using System;
using System.Collections.Generic;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using MySql.Data.MySqlClient;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Executes <c>sp_visual_&lt;shape&gt;_get</c> against the dedicated <c>mtm_mock</c> schema with MySql.Data.
/// </summary>
public sealed class Service_InforVisualMirrorReader : Interface_InforVisualMirrorReader
{
    private const string NotConfiguredMessage =
        "No mtm_mock connection is configured. Set MTM_MOCK_DB_CONNECTION_STRING or a MySQL connection string.";

    private readonly Service_InforVisualMirrorConnectionProvider _connectionProvider;

    public Service_InforVisualMirrorReader(Service_InforVisualMirrorConnectionProvider connectionProvider)
    {
        _connectionProvider = connectionProvider ?? throw new ArgumentNullException(nameof(connectionProvider));
    }

    public async Task<IReadOnlyList<IReadOnlyDictionary<string, object?>>> ExecuteQueryAsync(
        string procedureName,
        IReadOnlyDictionary<string, object?> parameters,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(procedureName);
        ArgumentNullException.ThrowIfNull(parameters);

        var connectionString = _connectionProvider.Resolve()
            ?? throw new InvalidOperationException(NotConfiguredMessage);

        await using var connection = new MySqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken).ConfigureAwait(false);

        await using var command = new MySqlCommand(procedureName, connection)
        {
            CommandType = CommandType.StoredProcedure,
        };

        foreach (var parameter in parameters)
        {
            var name = parameter.Key.StartsWith('@') ? parameter.Key : $"@{parameter.Key}";
            command.Parameters.AddWithValue(name, parameter.Value ?? DBNull.Value);
        }

        var rows = new List<IReadOnlyDictionary<string, object?>>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken).ConfigureAwait(false);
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
