using System;
using System.Collections.Generic;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Writes the one structured log entry every print job gets, keyed by the identifier the operator can
/// quote, so a job can be found afterwards whatever its outcome (FR-073).
/// </summary>
public sealed class Service_SharedPrintJobLogger
{
    private const string LogContext = "PrintJob";

    private readonly IService_LoggingUtility _logger;

    /// <summary>
    /// Creates the job logger.
    /// </summary>
    /// <param name="logger">The application log, which takes named properties.</param>
    public Service_SharedPrintJobLogger(IService_LoggingUtility logger)
    {
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>Records one job as a single entry with its fields named rather than formatted together.</summary>
    /// <param name="result">The job's result, refused or sent.</param>
    public void Record(Model_PrintJobResult result)
    {
        ArgumentNullException.ThrowIfNull(result);

        var properties = new Dictionary<string, object?>(StringComparer.Ordinal)
        {
            ["JobId"] = result.JobId,
            ["PrintTypeKey"] = result.PrintTypeKey,
            ["PrinterName"] = result.PrinterName,
            ["Copies"] = result.Copies,
            ["PageCount"] = result.PageCount,
            ["OperatorId"] = result.OperatorId,
            ["Outcome"] = result.Outcome.ToString(),
        };

        if (!string.IsNullOrWhiteSpace(result.LabelKey))
        {
            properties["LabelKey"] = result.LabelKey;
        }

        if (!string.IsNullOrWhiteSpace(result.TemplateRevision))
        {
            properties["TemplateRevision"] = result.TemplateRevision;
        }

        if (!string.IsNullOrWhiteSpace(result.Message))
        {
            properties["Message"] = result.Message;
        }

        if (result.SentAt is not null)
        {
            properties["SentAt"] = result.SentAt.Value.ToString("O");
        }

        _logger.LogInfo($"Print job {result.JobId} finished as {result.Outcome}.", properties, LogContext);
    }
}
