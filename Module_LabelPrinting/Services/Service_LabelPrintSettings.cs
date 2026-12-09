using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Keeps the label-keyed face the label surfaces hold, while the setup itself lives in the one store
/// keyed by print type. A label key resolves to its print type through the catalogue, so the receiving
/// tag and the master label share one setup and the mini labels share another (FR-036).
/// </summary>
public class Service_LabelPrintSettings : IService_LabelPrintSettings
{
    private readonly IService_SharedPrintSettings _settings;
    private readonly IService_LoggingUtility _logger;

    /// <summary>
    /// Creates the label-keyed face.
    /// </summary>
    /// <param name="settings">The one print setup store.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelPrintSettings(IService_SharedPrintSettings settings, IService_LoggingUtility logger)
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <summary>The settings category every print setup is stored under.</summary>
    public const string Category = Service_SharedPrintSettings.Category;

    /// <inheritdoc />
    public async Task<Model_PrintSetup> GetAsync(string labelKey)
    {
        if (!TryResolvePrintTypeKey(labelKey, out var printTypeKey))
        {
            return new Model_PrintSetup();
        }

        return await _settings.GetAsync(printTypeKey);
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result> SaveAsync(string labelKey, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        if (!TryResolvePrintTypeKey(labelKey, out var printTypeKey))
        {
            return Model_Dao_Result_Factory.Failure(
                $"'{labelKey}' is not a label this application prints, so its setup could not be saved."
            );
        }

        return await _settings.SaveAsync(printTypeKey, setup);
    }

    /// <summary>
    /// The settings key one label's setup is kept under. Two labels that print as the same type share the
    /// key, which is what makes one setup serve them both.
    /// </summary>
    /// <param name="labelKey">The label's stable key.</param>
    /// <returns>The key, with the print type inside it.</returns>
    public static string KeyFor(string labelKey) =>
        Service_SharedPrintSettings.KeyFor(PrintTypeKeyFor(labelKey));

    private static string PrintTypeKeyFor(string labelKey) =>
        LabelCatalog.PrintTypeFor(labelKey).Key;

    private bool TryResolvePrintTypeKey(string labelKey, out string printTypeKey)
    {
        printTypeKey = string.Empty;

        try
        {
            printTypeKey = PrintTypeKeyFor(labelKey);

            return true;
        }
        catch (ArgumentException)
        {
            // A label the catalogue does not know prints with the printer's own defaults rather than
            // failing the run; the caller still sees a usable setup.
            _logger.LogWarning(
                $"The print setup for '{labelKey}' could not be resolved, so the printer's own defaults are used."
            );

            return false;
        }
    }
}
