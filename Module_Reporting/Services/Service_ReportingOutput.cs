using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Win32;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Models;

namespace MTM_Receiving_Application.Module_Reporting.Services;

/// <summary>
/// Owns the file-system side of saving a report PDF: making sure the configured output folder
/// exists, writing the file there, and revealing it in File Explorer.
/// </summary>
public class Service_ReportingOutput : IService_ReportingOutput
{
    private static readonly string s_printHandoffFolder = Path.Combine(
        Path.GetTempPath(),
        "mtm-print-documents"
    );

    private readonly IService_ReportingPdf _reportingPdf;
    private readonly IService_LoggingUtility _logger;

    public Service_ReportingOutput(
        IService_ReportingPdf reportingPdf,
        IService_LoggingUtility logger
    )
    {
        _reportingPdf = reportingPdf ?? throw new ArgumentNullException(nameof(reportingPdf));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Model_Dao_Result<string>> WriteReportPdfAsync(
        IReadOnlyList<Model_ReportingPreviewModuleCard> previewModuleCards,
        string documentTitle,
        string folderPath,
        string fileName,
        DateTime generatedAt,
        string generatedBy,
        CancellationToken cancellationToken = default
    )
    {
        var normalizedFolder = folderPath?.Trim() ?? string.Empty;
        if (normalizedFolder.Length == 0)
        {
            return Model_Dao_Result_Factory.Failure<string>(
                "No report output folder is configured. Set it in Settings > Reporting."
            );
        }

        if (string.IsNullOrWhiteSpace(fileName))
        {
            return Model_Dao_Result_Factory.Failure<string>(
                "A report file name could not be determined."
            );
        }

        try
        {
            Directory.CreateDirectory(normalizedFolder);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Could not create the report output folder '{normalizedFolder}': {ex.Message}",
                ex,
                nameof(Service_ReportingOutput)
            );

            return Model_Dao_Result_Factory.Failure<string>(
                $"Could not reach the report folder '{normalizedFolder}'. Check the path in Settings > Reporting. Details: {ex.Message}",
                ex
            );
        }

        var filePath = Path.Combine(normalizedFolder, fileName);

        return await _reportingPdf.CreateReportPdfAsync(
            previewModuleCards,
            documentTitle,
            generatedAt,
            generatedBy,
            filePath,
            cancellationToken
        );
    }

    public Task<Model_Dao_Result> PrintSavedFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath) || File.Exists(filePath.Trim()) is false)
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure("There is no saved report file to print.")
            );
        }

        var normalizedPath = filePath.Trim();

        try
        {
            // The shell print verb cannot start a file on a UNC share; hand it a local copy. The
            // copy stays in the temporary folder while the PDF handler reads it for the print job.
            Directory.CreateDirectory(s_printHandoffFolder);
            var localPrintPath = Path.Combine(
                s_printHandoffFolder,
                $"report-{Guid.NewGuid():N}.pdf"
            );
            File.Copy(normalizedPath, localPrintPath, overwrite: true);

            // The shell print verb follows the user's PDF choice; when that is a browser it has no
            // print verb at all, so use the registered Print command (Acrobat's /p) when present.
            var startInfo =
                CreateRegisteredPdfPrintStartInfo(localPrintPath)
                ?? new ProcessStartInfo(localPrintPath)
                {
                    UseShellExecute = true,
                    Verb = "print",
                };

            Process.Start(startInfo);

            _logger.LogInfo(
                $"Sent the saved report PDF to print: {normalizedPath} (local copy {localPrintPath})",
                nameof(Service_ReportingOutput)
            );

            return Task.FromResult(Model_Dao_Result_Factory.Success());
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to print the saved report '{normalizedPath}': {ex.Message}",
                ex,
                nameof(Service_ReportingOutput)
            );

            return Task.FromResult(
                Model_Dao_Result_Factory.Failure(
                    $"The PDF was saved, but Windows could not send it to a printer. Open {normalizedPath} and print it from there. Details: {ex.Message}",
                    ex
                )
            );
        }
    }

    private static ProcessStartInfo? CreateRegisteredPdfPrintStartInfo(string localPdfPath)
    {
        using var extensionKey = Registry.ClassesRoot.OpenSubKey(".pdf");
        var progId = extensionKey?.GetValue(null) as string;

        foreach (
            var candidateProgId in new[] { progId, "Acrobat.Document.DC", "AcroExch.Document.DC" }
        )
        {
            if (string.IsNullOrWhiteSpace(candidateProgId))
            {
                continue;
            }

            using var commandKey = Registry.ClassesRoot.OpenSubKey(
                $@"{candidateProgId}\shell\Print\command"
            );
            if (commandKey?.GetValue(null) is not string command || string.IsNullOrWhiteSpace(command))
            {
                continue;
            }

            var trimmed = command.Trim();
            string executable;
            string arguments;

            if (trimmed.StartsWith('"'))
            {
                var closingQuote = trimmed.IndexOf('"', 1);
                if (closingQuote < 0)
                {
                    continue;
                }

                executable = trimmed[1..closingQuote];
                arguments = trimmed[(closingQuote + 1)..].Trim();
            }
            else
            {
                var firstSpace = trimmed.IndexOf(' ');
                executable = firstSpace < 0 ? trimmed : trimmed[..firstSpace];
                arguments = firstSpace < 0 ? string.Empty : trimmed[(firstSpace + 1)..].Trim();
            }

            if (File.Exists(executable) is false)
            {
                continue;
            }

            // Acrobat's registered Print command uses /p /h, which suppresses the print dialog;
            // /p alone opens the interactive print dialog so the operator can pick the printer.
            if (
                Path.GetFileName(executable)
                    .Contains("Acrobat", StringComparison.OrdinalIgnoreCase)
                || Path.GetFileName(executable)
                    .Contains("AcroRd", StringComparison.OrdinalIgnoreCase)
            )
            {
                return new ProcessStartInfo(executable)
                {
                    Arguments = $"/p \"{localPdfPath}\"",
                    UseShellExecute = false,
                };
            }

            return new ProcessStartInfo(executable)
            {
                Arguments = arguments.Replace(
                    "%1",
                    localPdfPath,
                    StringComparison.OrdinalIgnoreCase
                ),
                UseShellExecute = false,
            };
        }

        return null;
    }

    public Task<Model_Dao_Result> RevealSavedFileAsync(string filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
        {
            return Task.FromResult(
                Model_Dao_Result_Factory.Failure("There is no saved report file to show.")
            );
        }

        try
        {
            // /select opens the containing folder and highlights the file, which answers both
            // "where did it go" and "show me the report".
            Process.Start(
                new ProcessStartInfo("explorer.exe", $"/select,\"{filePath.Trim()}\"")
                {
                    UseShellExecute = true,
                }
            );

            _logger.LogInfo(
                $"Revealed the saved report PDF in File Explorer: {filePath}",
                nameof(Service_ReportingOutput)
            );

            return Task.FromResult(Model_Dao_Result_Factory.Success());
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to open File Explorer for the saved report '{filePath}': {ex.Message}",
                ex,
                nameof(Service_ReportingOutput)
            );

            return Task.FromResult(
                Model_Dao_Result_Factory.Failure(
                    $"The report was saved, but File Explorer could not be opened: {ex.Message}",
                    ex
                )
            );
        }
    }
}
