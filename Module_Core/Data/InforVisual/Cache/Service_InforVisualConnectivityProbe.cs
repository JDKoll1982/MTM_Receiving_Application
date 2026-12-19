using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Data.SqlClient;
using MTM_Receiving_Application.Module_Core.Contracts.Services;

namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// Probes Infor Visual by opening a connection and immediately closing it. It issues no statement text.
/// </summary>
public sealed class Service_InforVisualConnectivityProbe : Interface_InforVisualConnectivityProbe
{
    internal static readonly TimeSpan s_probeTimeout = TimeSpan.FromSeconds(2);
    internal const int ProbeConnectTimeoutSeconds = 2;

    private readonly string _connectionString;
    private readonly IService_LoggingUtility? _logger;
    private readonly TimeSpan _probeTimeout;

    public Service_InforVisualConnectivityProbe(
        string connectionString,
        IService_LoggingUtility? logger = null,
        TimeSpan? probeTimeout = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        _connectionString = connectionString;
        _logger = logger;
        _probeTimeout = probeTimeout ?? s_probeTimeout;
    }

    public async Task<bool> ProbeAsync(CancellationToken cancellationToken = default)
    {
        using var timeoutSource = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeoutSource.CancelAfter(_probeTimeout);
        var stopwatch = Stopwatch.StartNew();

        try
        {
            await using var connection = new SqlConnection(BuildProbeConnectionString(_connectionString));
            await connection.OpenAsync(timeoutSource.Token).ConfigureAwait(false);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger?.LogInfo(
                $"Infor Visual did not answer within {stopwatch.ElapsedMilliseconds} ms. {exception.GetType().Name}: {exception.Message}");
            return false;
        }
    }

    internal static string BuildProbeConnectionString(string connectionString)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(connectionString);
        var builder = new SqlConnectionStringBuilder(connectionString) { ConnectRetryCount = 0 };
        builder.ConnectTimeout = Math.Min(builder.ConnectTimeout, ProbeConnectTimeoutSeconds);
        return builder.ConnectionString;
    }
}
