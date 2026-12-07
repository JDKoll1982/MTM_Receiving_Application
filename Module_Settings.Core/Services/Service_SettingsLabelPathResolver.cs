using System;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;

namespace MTM_Receiving_Application.Module_Settings.Core.Services;

/// <inheritdoc />
public class Service_SettingsLabelPathResolver : IService_SettingsLabelPathResolver
{
    private readonly IService_SettingsUserLabelButtons _labelButtonSettings;
    private readonly IService_SettingsUserValues _userValues;
    private readonly IService_SettingsCoreFacade _settingsCore;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_LoggingUtility _logger;

    public Service_SettingsLabelPathResolver(
        IService_SettingsUserLabelButtons labelButtonSettings,
        IService_SettingsUserValues userValues,
        IService_SettingsCoreFacade settingsCore,
        IService_LabelViewLauncher labelViewLauncher,
        IService_LoggingUtility logger
    )
    {
        _labelButtonSettings =
            labelButtonSettings ?? throw new ArgumentNullException(nameof(labelButtonSettings));
        _userValues = userValues ?? throw new ArgumentNullException(nameof(userValues));
        _settingsCore = settingsCore ?? throw new ArgumentNullException(nameof(settingsCore));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> ResolveAsync(Model_LabelPathSource source)
    {
        ArgumentNullException.ThrowIfNull(source);

        var buttonPath = await ReadButtonPathAsync(source);
        if (_labelViewLauncher.IsLabelFilePathValid(buttonPath))
        {
            return buttonPath;
        }

        var userPath = await ReadUserPathAsync(source);
        if (_labelViewLauncher.IsLabelFilePathValid(userPath))
        {
            return userPath;
        }

        return await ReadSystemPathAsync(source);
    }

    private async Task<string> ReadButtonPathAsync(Model_LabelPathSource source)
    {
        try
        {
            var buttons = await _labelButtonSettings.GetButtonsAsync();
            var button = buttons.FirstOrDefault(candidate => Matches(candidate, source));
            return button?.LabelPath ?? string.Empty;
        }
        catch (Exception exception)
        {
            _logger.LogError($"Reading a label button path failed: {exception.Message}");
            return string.Empty;
        }
    }

    private static bool Matches(Model_MainWindowLabelButton button, Model_LabelPathSource source) =>
        (
            !string.IsNullOrWhiteSpace(source.ButtonId)
            && string.Equals(button.Id, source.ButtonId, StringComparison.OrdinalIgnoreCase)
        )
        || (
            !string.IsNullOrWhiteSpace(source.ButtonLabel)
            && string.Equals(button.Label, source.ButtonLabel, StringComparison.OrdinalIgnoreCase)
        );

    private async Task<string> ReadUserPathAsync(Model_LabelPathSource source)
    {
        try
        {
            return await _userValues.GetAsync(source.UserCategory, source.UserKey);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"Reading the user label path '{source.UserCategory}/{source.UserKey}' failed: {exception.Message}"
            );
            return string.Empty;
        }
    }

    private async Task<string> ReadSystemPathAsync(Model_LabelPathSource source)
    {
        try
        {
            var result = await _settingsCore.GetSettingAsync(source.SystemCategory, source.SystemKey);
            return result.IsSuccess ? result.Data?.Value ?? string.Empty : string.Empty;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"Reading the system label path '{source.SystemCategory}/{source.SystemKey}' failed: {exception.Message}"
            );
            return string.Empty;
        }
    }
}
