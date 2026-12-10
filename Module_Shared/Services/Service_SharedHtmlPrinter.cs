using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Opens an HTML report in the machine's default browser and lets the browser print it, which is what the
/// report tools did before the print window existed and what their CSS-designed pages still want.
/// </summary>
/// <remarks>
/// The print dialog is raised by a script in the page rather than by the application, because a browser
/// started on a file cannot be told to print from the outside without a driver of its own. The file is
/// left in the temporary folder: the browser keeps reading it while the dialog is open, and the next run
/// writes a new name.
/// </remarks>
public sealed class Service_SharedHtmlPrinter : IService_SharedHtmlPrinter
{
    /// <summary>The script that asks the browser for its print dialog once the page has been painted.</summary>
    private const string PrintScript =
        "<script>window.addEventListener('load',function(){setTimeout(function(){window.print();},250);});</script>";

    /// <summary>The folder every handed-off document is written to, under the machine's temporary files.</summary>
    private static readonly string s_outputFolder = Path.Combine(
        Path.GetTempPath(),
        "mtm-print-documents"
    );

    /// <inheritdoc />
    public async Task<Model_PrintJobResult> PrintAsync(
        string html,
        string documentTitle,
        string printTypeKey,
        CancellationToken cancellationToken = default
    )
    {
        var result = new Model_PrintJobResult
        {
            JobId = Guid.NewGuid().ToString("N"),
            PrintTypeKey = printTypeKey,
            PrinterName = "Default browser",
        };

        if (string.IsNullOrWhiteSpace(html))
        {
            result.Outcome = Enum_PrintJobOutcome.Failed;
            result.Message = "There was no document to hand to the browser.";
            return result;
        }

        try
        {
            Directory.CreateDirectory(s_outputFolder);

            var path = Path.Combine(
                s_outputFolder,
                $"{FileStem(documentTitle)}-{DateTime.Now:yyyyMMdd-HHmmss}.html"
            );

            await File.WriteAllTextAsync(path, WithPrintScript(html), cancellationToken);

            using var process = Process.Start(
                new ProcessStartInfo(path) { UseShellExecute = true }
            );

            result.Outcome = Enum_PrintJobOutcome.Sent;
            result.SentAt = DateTimeOffset.Now;
            result.Message = path;

            return result;
        }
        catch (OperationCanceledException)
        {
            result.Outcome = Enum_PrintJobOutcome.Cancelled;
            result.Message = "The hand-off to the browser was cancelled.";
            return result;
        }
        catch (Exception ex)
        {
            result.Outcome = Enum_PrintJobOutcome.Failed;
            result.Message = $"The browser could not be opened: {ex.Message}";
            return result;
        }
    }

    private static string WithPrintScript(string html)
    {
        var closing = html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase);

        return closing < 0
            ? html + PrintScript
            : html[..closing] + PrintScript + html[closing..];
    }

    private static string FileStem(string documentTitle)
    {
        if (string.IsNullOrWhiteSpace(documentTitle))
        {
            return "document";
        }

        var invalid = Path.GetInvalidFileNameChars();
        var stem = new char[documentTitle.Length];
        var length = 0;

        foreach (var character in documentTitle.Trim())
        {
            stem[length++] = Array.IndexOf(invalid, character) >= 0 ? '-' : character;
        }

        var cleaned = new string(stem, 0, length).Replace(' ', '-');

        return cleaned.Length == 0 ? "document" : cleaned.ToLowerInvariant();
    }
}
