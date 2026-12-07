using System;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Receiving.Services;

/// <summary>
/// Reads the receiving label path from the operator's own configuration before the application-wide
/// setting, and only accepts a path that points to an existing .lbl file so a stale entry falls
/// through to the next store instead of failing the launch.
/// </summary>
public class Service_ReceivingLabelPathResolver : IService_ReceivingLabelPathResolver
{
    /// <summary>
    /// Id of the default Receiving button on the MainWindow footer. The LabelView settings page
    /// stores the operator's receiving label file path on this button.
    /// </summary>
    private const string ReceivingLabelButtonId = "receiving";

    /// <summary>Id of the default Mini Receiving button on the MainWindow footer.</summary>
    private const string MiniReceivingLabelButtonId = "mini-receiving";

    private readonly IService_SettingsUserLabelButtons _labelButtonSettings;
    private readonly IService_ReceivingUserLabelSettings _userLabelSettings;
    private readonly IService_ReceivingSettings _receivingSettings;
    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly IService_LoggingUtility _logger;

    public Service_ReceivingLabelPathResolver(
        IService_SettingsUserLabelButtons labelButtonSettings,
        IService_ReceivingUserLabelSettings userLabelSettings,
        IService_ReceivingSettings receivingSettings,
        IService_LabelViewLauncher labelViewLauncher,
        IService_LoggingUtility logger
    )
    {
        _labelButtonSettings =
            labelButtonSettings ?? throw new ArgumentNullException(nameof(labelButtonSettings));
        _userLabelSettings =
            userLabelSettings ?? throw new ArgumentNullException(nameof(userLabelSettings));
        _receivingSettings =
            receivingSettings ?? throw new ArgumentNullException(nameof(receivingSettings));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> ResolveAsync()
    {
        try
        {
            var buttonPath = (await _labelButtonSettings.GetButtonsAsync())
                .FirstOrDefault(button =>
                    string.Equals(
                        button.Id,
                        ReceivingLabelButtonId,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                ?.LabelPath;
            if (_labelViewLauncher.IsLabelFilePathValid(buttonPath ?? string.Empty))
            {
                return buttonPath!;
            }
        }
        catch (Exception exception)
        {
            _logger.LogError($"Reading the Receiving label button path failed: {exception.Message}");
        }

        var userPath = await _userLabelSettings.GetReceivingLabelPathAsync();
        if (_labelViewLauncher.IsLabelFilePathValid(userPath))
        {
            return userPath;
        }

        return await _receivingSettings.GetStringAsync(
            ReceivingSettingsKeys.Labels.ReceivingLabelPath
        );
    }

    public async Task<string> ResolveMiniAsync()
    {
        try
        {
            var buttonPath = (await _labelButtonSettings.GetButtonsAsync())
                .FirstOrDefault(button =>
                    string.Equals(
                        button.Id,
                        MiniReceivingLabelButtonId,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                ?.LabelPath;
            if (_labelViewLauncher.IsLabelFilePathValid(buttonPath ?? string.Empty))
            {
                return buttonPath!;
            }
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"Reading the Mini Receiving label button path failed: {exception.Message}"
            );
        }

        var userPath = await _userLabelSettings.GetMiniReceivingLabelPathAsync();
        if (_labelViewLauncher.IsLabelFilePathValid(userPath))
        {
            return userPath;
        }

        return await _receivingSettings.GetStringAsync(
            ReceivingSettingsKeys.Labels.MiniReceivingLabelPath
        );
    }
}
