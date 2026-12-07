using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Settings.Core.Services;

/// <inheritdoc />
public class Service_SettingsUserValues : IService_SettingsUserValues
{
    private readonly Dao_SettingsCoreUser _userSettingsDao;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    public Service_SettingsUserValues(
        Dao_SettingsCoreUser userSettingsDao,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        _userSettingsDao =
            userSettingsDao ?? throw new ArgumentNullException(nameof(userSettingsDao));
        _sessionManager =
            sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public async Task<string> GetAsync(string category, string key)
    {
        var userId = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
        if (userId <= 0)
        {
            return string.Empty;
        }

        try
        {
            var result = await _userSettingsDao.GetByKeyAsync(userId, category, key);
            return result.IsSuccess ? result.Data?.SettingValue ?? string.Empty : string.Empty;
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"Reading the user setting '{category}/{key}' failed: {exception.Message}"
            );
            return string.Empty;
        }
    }
}
