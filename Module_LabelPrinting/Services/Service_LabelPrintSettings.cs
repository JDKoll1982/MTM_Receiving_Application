using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_LabelPrinting.Services;

/// <summary>
/// Stores each label's print setup against the signed-in operator, so one person's tray and printer
/// choices never appear on a colleague's screen and the receiving label keeps its own setup separate
/// from the mini receiving label.
/// </summary>
public class Service_LabelPrintSettings : IService_LabelPrintSettings
{
    /// <summary>The settings category every label's print setup is stored under.</summary>
    public const string Category = "LabelPrinting";

    private readonly IService_SettingsCoreFacade _settings;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    /// <summary>
    /// Creates the settings store.
    /// </summary>
    /// <param name="settings">The settings core, which keeps the values per user.</param>
    /// <param name="sessionManager">The session, which names the operator.</param>
    /// <param name="logger">The application log.</param>
    public Service_LabelPrintSettings(
        IService_SettingsCoreFacade settings,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        _sessionManager = sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    /// <inheritdoc />
    public async Task<Model_PrintSetup> GetAsync(string labelKey)
    {
        var key = KeyFor(labelKey);
        var userId = CurrentUserId();

        try
        {
            var stored = await _settings.GetSettingAsync(Category, key, userId);

            return stored.IsSuccess
                ? Model_PrintSetup.FromJson(stored.Data?.Value)
                : new Model_PrintSetup();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The print setup for '{labelKey}' could not be read, so the printer's own defaults are used: {exception.Message}"
            );

            return new Model_PrintSetup();
        }
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result> SaveAsync(string labelKey, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var key = KeyFor(labelKey);
        var userId = CurrentUserId();

        if (userId <= 0)
        {
            // Without an operator there is nobody to keep the setup for, and printing still worked.
            _logger.LogWarning(
                $"The print setup for '{labelKey}' was not saved because no operator is signed in."
            );

            return Model_Dao_Result_Factory.Success();
        }

        try
        {
            var result = await _settings.SetSettingAsync(Category, key, setup.ToJson(), userId);

            if (!result.IsSuccess)
            {
                _logger.LogWarning(
                    $"The print setup for '{labelKey}' was not saved: {result.ErrorMessage}"
                );
            }

            return result;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"The print setup for '{labelKey}' could not be saved: {exception.Message}",
                exception,
                nameof(Service_LabelPrintSettings)
            );

            return Model_Dao_Result_Factory.Failure(
                $"The print setup could not be saved: {exception.Message}",
                exception
            );
        }
    }

    /// <summary>The settings key one label's setup is kept under.</summary>
    /// <param name="labelKey">The label's stable key.</param>
    /// <returns>The key, with the label's own name inside it.</returns>
    public static string KeyFor(string labelKey) =>
        $"{SanitizeLabelKey(labelKey)}.PrintSetup";

    private int CurrentUserId() => _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;

    /// <summary>
    /// The label key as it can be stored: the settings keys are dotted paths, so a label name with a dot
    /// or a space in it is folded onto the safe characters.
    /// </summary>
    private static string SanitizeLabelKey(string labelKey)
    {
        if (string.IsNullOrWhiteSpace(labelKey))
        {
            return "Label";
        }

        var trimmed = labelKey.Trim();

        return trimmed
            .Replace(" ", string.Empty, StringComparison.Ordinal)
            .Replace(".", "_", StringComparison.Ordinal);
    }
}
