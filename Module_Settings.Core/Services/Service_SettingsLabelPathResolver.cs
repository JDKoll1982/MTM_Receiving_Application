using System;
using System.Linq;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Models;

namespace MTM_Receiving_Application.Module_Settings.Core.Services;

/// <summary>
/// Resolves a module's master label file in the pinned order: the settings-page footer button,
/// then the user-scoped key, then the system-scoped fallback. The first non-empty value wins, and
/// an empty string means nothing is configured.
/// </summary>
public class Service_SettingsLabelPathResolver : IService_SettingsLabelPathResolver
{
    private readonly IService_SettingsUserLabelButtons _footerButtons;
    private readonly Dao_SettingsCoreUser _userSettingsDao;
    private readonly IService_SettingsCoreFacade _settingsCore;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    public Service_SettingsLabelPathResolver(
        IService_SettingsUserLabelButtons footerButtons,
        Dao_SettingsCoreUser userSettingsDao,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        _footerButtons =
            footerButtons ?? throw new ArgumentNullException(nameof(footerButtons));
        _userSettingsDao =
            userSettingsDao ?? throw new ArgumentNullException(nameof(userSettingsDao));
        _settingsCore = settingsCore ?? throw new ArgumentNullException(nameof(settingsCore));
        _sessionManager =
            sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<Model_Dao_Result<string>> ResolveAsync(
        Model_SettingsLabelPathRequest request
    )
    {
        if (request is null)
        {
            return Model_Dao_Result_Factory.Success(string.Empty);
        }

        try
        {
            var fromFooterButton = await ResolveFromFooterButtonAsync(request.FooterButtonId);
            if (!string.IsNullOrWhiteSpace(fromFooterButton))
            {
                return Model_Dao_Result_Factory.Success(fromFooterButton);
            }

            var fromUser = await ResolveFromUserSettingAsync(request);
            if (!string.IsNullOrWhiteSpace(fromUser))
            {
                return Model_Dao_Result_Factory.Success(fromUser);
            }

            var fromSystem = await ResolveFromSystemSettingAsync(request);
            if (!string.IsNullOrWhiteSpace(fromSystem))
            {
                return Model_Dao_Result_Factory.Success(fromSystem);
            }

            return Model_Dao_Result_Factory.Success(string.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                $"Failed to resolve the master label path for {request.Module}",
                ex,
                nameof(Service_SettingsLabelPathResolver)
            );
            return Model_Dao_Result_Factory.Failure<string>(ex.Message, ex);
        }
    }

    private async Task<string> ResolveFromFooterButtonAsync(string footerButtonId)
    {
        if (string.IsNullOrWhiteSpace(footerButtonId))
        {
            return string.Empty;
        }

        var buttons = await _footerButtons.GetButtonsAsync();
        var button = buttons.FirstOrDefault(candidate =>
            string.Equals(candidate.Id, footerButtonId, StringComparison.OrdinalIgnoreCase)
        );

        return button?.LabelPath?.Trim() ?? string.Empty;
    }

    private async Task<string> ResolveFromUserSettingAsync(Model_SettingsLabelPathRequest request)
    {
        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
        if (
            userId <= 0
            || string.IsNullOrWhiteSpace(request.UserCategory)
            || string.IsNullOrWhiteSpace(request.UserKey)
        )
        {
            return string.Empty;
        }

        var result = await _userSettingsDao.GetByKeyAsync(
            userId,
            request.UserCategory,
            request.UserKey
        );

        return result.IsSuccess ? result.Data?.SettingValue?.Trim() ?? string.Empty : string.Empty;
    }

    private async Task<string> ResolveFromSystemSettingAsync(Model_SettingsLabelPathRequest request)
    {
        if (
            string.IsNullOrWhiteSpace(request.Module)
            || string.IsNullOrWhiteSpace(request.SystemKey)
        )
        {
            return string.Empty;
        }

        var result = await _settingsCore.GetSettingAsync(request.Module, request.SystemKey);
        return result.IsSuccess ? result.Data?.Value?.Trim() ?? string.Empty : string.Empty;
    }
}
