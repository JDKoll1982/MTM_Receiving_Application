using System;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Applies the print type's pre-print rules and the printer's own capability check before anything is
/// sent, and answers with the failing check named. It never throws to the UI: a printer the driver
/// refuses to describe is a refusal, not an exception on the operator's screen (FR-064, FR-065).
/// </summary>
public sealed class Service_SharedPrintJobValidator
{
    private const string LogContext = nameof(Service_SharedPrintJobValidator);

    private readonly IService_SharedPrinterCapabilities _capabilities;
    private readonly IService_LoggingUtility _logger;

    /// <summary>
    /// Creates the validator.
    /// </summary>
    /// <param name="capabilities">The one owner of printer discovery and resolution.</param>
    /// <param name="logger">The application log.</param>
    public Service_SharedPrintJobValidator(
        IService_SharedPrinterCapabilities capabilities,
        IService_LoggingUtility logger
    )
    {
        _capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>
    /// Runs every check the print type's rules name, and the printer's own health, against one job.
    /// </summary>
    /// <param name="jobId">The identifier the job will carry, so a refusal is traceable too.</param>
    /// <param name="document">The document about to be sent.</param>
    /// <param name="setup">The setup the job would use.</param>
    /// <param name="operatorId">The signed-in operator.</param>
    /// <returns><c>null</c> when nothing refuses the job; otherwise a refused result naming the check.</returns>
    public Model_PrintJobResult? FindRefusal(
        string jobId,
        Model_PrintDocument document,
        Model_PrintSetup setup,
        int operatorId
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        return FindDocumentRefusal(jobId, document, setup, operatorId)
            ?? FindPrinterRefusal(jobId, document, setup, operatorId);
    }

    /// <summary>
    /// Runs the print type's own rules, which are about the document and cannot be settled in the
    /// preview: a tag with no part number, a barcode Code 128 cannot encode, a copies count outside the
    /// ceiling, an empty table. A caller that shows the preview asks this before opening it, because
    /// there is nothing in the window for the operator to fix.
    /// </summary>
    /// <param name="jobId">The identifier the job will carry.</param>
    /// <param name="document">The document about to be sent.</param>
    /// <param name="setup">The setup the job would use.</param>
    /// <param name="operatorId">The signed-in operator.</param>
    /// <returns><c>null</c> when the document meets its rules; otherwise a refused result naming the rule.</returns>
    public Model_PrintJobResult? FindDocumentRefusal(
        string jobId,
        Model_PrintDocument document,
        Model_PrintSetup setup,
        int operatorId
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        var ruleRefusal = PrintValidationRules.Check(document.PrintTypeKey, document, setup.Copies);

        return ruleRefusal is null
            ? null
            : Refuse(CreateResult(jobId, document, setup, operatorId), ruleRefusal);
    }

    /// <summary>
    /// Checks the printer alone: that one is chosen, that the saved settings block still applies to it,
    /// that it is installed and that it reports a printable area. A caller that shows the preview keeps
    /// this refusal rather than returning it, because the operator can choose another printer in the
    /// window, which is what the spec asks of the preview when the printer is wrong (FR-006, FR-062).
    /// </summary>
    /// <param name="jobId">The identifier the job would carry.</param>
    /// <param name="document">The document about to be sent.</param>
    /// <param name="setup">The setup the job would use.</param>
    /// <param name="operatorId">The signed-in operator.</param>
    /// <returns><c>null</c> when the printer can take the job; otherwise a refused result naming why not.</returns>
    public Model_PrintJobResult? FindPrinterRefusal(
        string jobId,
        Model_PrintDocument document,
        Model_PrintSetup setup,
        int operatorId
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        var result = CreateResult(jobId, document, setup, operatorId);

        if (string.IsNullOrWhiteSpace(setup.PrinterName))
        {
            return Refuse(result, "No printer is chosen for this print type, so nothing was sent.");
        }

        Model_PrintResolution resolution;

        try
        {
            resolution = _capabilities.Resolve(document.PrintTypeKey, setup);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The printer '{setup.PrinterName}' could not be checked before the job: {exception.Message}",
                LogContext
            );

            return Refuse(
                result,
                $"The printer '{setup.PrinterName}' could not be checked, so nothing was sent: {exception.Message}"
            );
        }

        if (!resolution.Applies)
        {
            var failing = string.Join(", ", resolution.FailingSettings);

            return Refuse(
                result,
                $"The saved setup no longer applies to '{setup.PrinterName}'"
                    + (string.IsNullOrWhiteSpace(failing) ? "." : $": {failing}.")
                    + " Choose Reconfigure or Use printer defaults.",
                recommendsReconfigure: true
            );
        }

        Model_PrinterCapabilities capabilities;

        try
        {
            capabilities = _capabilities.GetCapabilities(setup.PrinterName);
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The printer '{setup.PrinterName}' could not be described before the job: {exception.Message}",
                LogContext
            );

            return Refuse(
                result,
                $"The printer '{setup.PrinterName}' could not be described, so nothing was sent: {exception.Message}"
            );
        }

        if (!capabilities.IsValid)
        {
            return Refuse(
                result,
                $"The printer '{setup.PrinterName}' is not installed on this machine, so nothing was sent."
            );
        }

        // A page is fitted to what the printer can mark, so the only way a page cannot fit is a printer
        // that reports no printable area at all. Naming that here keeps a job from reaching a spooler
        // that would silently clip it.
        if (capabilities.PrintableAreaWidthMm <= 0f || capabilities.PrintableAreaHeightMm <= 0f)
        {
            return Refuse(
                result,
                $"The printer '{setup.PrinterName}' reports no printable area, so the pages would be clipped."
            );
        }

        return null;
    }

    /// <summary>
    /// Builds the result one job is reported with, before anything is sent. A caller that prepares a
    /// valid job uses this so the refusal path and the sent path describe the job the same way.
    /// </summary>
    /// <param name="jobId">The identifier the job carries.</param>
    /// <param name="document">The document about to be sent.</param>
    /// <param name="setup">The setup the job would use.</param>
    /// <param name="operatorId">The signed-in operator.</param>
    /// <param name="labelKey">The label that printed, when the document is label-shaped.</param>
    /// <param name="templateRevision">The label's template revision, when it has one.</param>
    /// <returns>The job's result, still at its default outcome.</returns>
    public Model_PrintJobResult CreateResult(
        string jobId,
        Model_PrintDocument document,
        Model_PrintSetup setup,
        int operatorId,
        string? labelKey = null,
        string? templateRevision = null
    )
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(setup);

        return new Model_PrintJobResult
        {
            JobId = jobId,
            PrintTypeKey = document.PrintTypeKey,
            LabelKey = labelKey ?? string.Empty,
            TemplateRevision = templateRevision,
            PrinterName = setup.PrinterName,
            Copies = setup.ResolveCopies(),
            PageCount = document.Pages?.Count ?? 0,
            OperatorId = operatorId,
        };
    }

    private static Model_PrintJobResult Refuse(
        Model_PrintJobResult result,
        string reason,
        bool recommendsReconfigure = false
    )
    {
        result.Outcome = Enum_PrintJobOutcome.Refused;
        result.Message = reason;
        result.RecommendsReconfigure = recommendsReconfigure;

        return result;
    }
}
