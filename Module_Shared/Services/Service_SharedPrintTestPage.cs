using System;
using System.Collections.Generic;
using System.Drawing.Printing;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Sends one page to a print type's printer from Settings, so the printer and the media can be proved
/// without spending a real job (FR-042, SC-010).
/// </summary>
/// <remarks>
/// The page is a table-shaped document drawn by <see cref="Helper_SharedPrintTablePageRenderer"/>, the
/// same renderer every report goes through, so the test proves the pipeline and not only the device. It
/// is exactly one page because only the plan's first page is ever sent, and the facts it prints are few
/// enough to fit on it.
/// </remarks>
public sealed class Service_SharedPrintTestPage : IService_SharedPrintTestPage
{
    private const string LogContext = "Printing.TestPage";

    private readonly IService_SharedPrinterCapabilities _capabilities;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Creates the service.</summary>
    /// <param name="settings">Where each print type's setup is kept.</param>
    /// <param name="capabilities">The one owner of printer capabilities.</param>
    /// <param name="sessionManager">Who is signed in, for the page and for the job log.</param>
    /// <param name="logger">Where the outcome is written.</param>
    public Service_SharedPrintTestPage(
        IService_SharedPrintSettings settings,
        IService_SharedPrinterCapabilities capabilities,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        _capabilities = capabilities ?? throw new ArgumentNullException(nameof(capabilities));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public Model_PrintDocument BuildDocument(
        Model_PrintTypeDefinition printType,
        Model_PrintSetup setup,
        string operatorName
    )
    {
        ArgumentNullException.ThrowIfNull(printType);
        ArgumentNullException.ThrowIfNull(setup);

        var favorite = _capabilities
            .GetFavoriteSettings(setup.PrinterName)
            ?.FirstOrDefault(item =>
                string.Equals(
                    item.Name,
                    setup.FavoriteSettingName,
                    StringComparison.OrdinalIgnoreCase
                )
            );
        var lines = new List<Model_PrintBlock>
        {
            new(Enum_PrintBlockKind.Text, Text: "MTM print test", Style: Enum_PrintTextStyle.Title),
            new(Enum_PrintBlockKind.Text, Text: $"Print type: {printType.DisplayName}"),
            new(Enum_PrintBlockKind.Text, Text: $"Printer: {setup.PrinterName}"),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Favorite Setting: {setup.FavoriteSettingName}"
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text:
                    $"Configuration: {(string.IsNullOrWhiteSpace(favorite?.Summary) ? "printer's own defaults" : favorite.Summary)}"
            ),
            new(
                Enum_PrintBlockKind.Text,
                Text: $"Asked by: {(string.IsNullOrWhiteSpace(operatorName) ? "unknown" : operatorName)}"
            ),
            new(Enum_PrintBlockKind.Text, Text: $"When: {DateTime.Now:yyyy-MM-dd HH:mm}"),
        };

        return new Model_PrintDocument(
            Enum_PrintDocumentKind.Table,
            $"{printType.DisplayName} test",
            printType.Key,
            Blocks: lines
        );
    }

    /// <inheritdoc />
    public async Task<Model_PrintJobResult> PrintOnePageAsync(
        string printTypeKey,
        Model_PrintSetup setup,
        string operatorName,
        CancellationToken cancellationToken = default
    )
    {
        ArgumentNullException.ThrowIfNull(setup);

        var printType = PrintTypeCatalog.Get(printTypeKey);
        var document = BuildDocument(printType, setup, operatorName);

        var result = new Model_PrintJobResult
        {
            JobId = Guid.NewGuid().ToString("N"),
            PrintTypeKey = printTypeKey,
            PrinterName = setup.PrinterName,
            OperatorId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0,
            PageCount = 1,
        };

        try
        {
            await Task.Run(
                () =>
                {
                    using var printDocument = new PrintDocument
                    {
                        DocumentName = document.Title,

                        // The drawing origin stays at the page's own corner, the same as every other
                        // job, so the test page proves the same path the real ones take.
                        OriginAtMargins = false,
                    };

                    printDocument.DefaultPageSettings.Margins = new Margins(0, 0, 0, 0);

                    if (!_capabilities.ApplyToJob(printDocument, setup))
                    {
                        throw new InvalidOperationException(
                            $"The printer '{setup.PrinterName}' is not installed on this machine, so the test page could not be prepared."
                        );
                    }

                    printDocument.PrinterSettings.Copies = 1;

                    var drawn = 0;

                    printDocument.PrintPage += (_, args) =>
                    {
                        if (args.Graphics is null)
                        {
                            args.HasMorePages = false;
                            return;
                        }

                        var area = args.PageSettings.PrintableArea;

                        var plan = Helper_SharedPrintTablePageRenderer.BuildPlan(
                            document,
                            new Model_PrintOptions(),
                            new System.Drawing.RectangleF(
                                0f,
                                0f,
                                area.Width * 25.4f / 100f,
                                area.Height * 25.4f / 100f
                            )
                        );

                        // The guarantee is one page: the plan's first page, and nothing after it.
                        Helper_SharedPrintTablePageRenderer.Draw(args.Graphics, plan, 0);

                        drawn++;
                        args.HasMorePages = false;
                    };

                    printDocument.Print();

                    result.Outcome =
                        drawn == 1 ? Enum_PrintJobOutcome.Sent : Enum_PrintJobOutcome.Failed;
                    result.SentAt = DateTimeOffset.UtcNow;
                },
                cancellationToken
            );
        }
        catch (OperationCanceledException)
        {
            result.Outcome = Enum_PrintJobOutcome.Cancelled;
        }
        catch (Exception exception)
            when (exception is InvalidPrinterException or InvalidOperationException)
        {
            _logger.LogError(
                $"The test page for '{printTypeKey}' could not be printed.",
                exception,
                LogContext
            );

            result.Outcome = Enum_PrintJobOutcome.Failed;
            result.Message = $"The test page could not be printed: {exception.Message}";
        }

        result.Message = string.IsNullOrWhiteSpace(result.Message)
            ? Helper_SharedPrintResultText.Describe(result)
            : result.Message;

        return result;
    }
}
