using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Data.Authentication;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Settings;

namespace MTM_Receiving_Application.Module_Core.Services.Search;

/// <summary>
/// Loads, caches and saves the per-user separator used by multi-term "find anything" searches.
/// </summary>
public class Service_SearchTokenService : IService_SearchTokenService
{
    private readonly Dao_User _userDao;
    private readonly IService_SettingsCoreFacade _settingsCore;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    private char _delimiter = Helper_SearchTokens.DefaultDelimiter;

    public Service_SearchTokenService(
        Dao_User userDao,
        IService_SettingsCoreFacade settingsCore,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        _userDao = userDao ?? throw new ArgumentNullException(nameof(userDao));
        _settingsCore = settingsCore ?? throw new ArgumentNullException(nameof(settingsCore));
        _sessionManager =
            sessionManager ?? throw new ArgumentNullException(nameof(sessionManager));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
    }

    public char Delimiter => _delimiter;

    public IReadOnlyList<string> DelimiterOptions => Helper_SearchTokens.DelimiterOptions;

    public async Task InitializeAsync()
    {
        var userId = await ResolveCurrentUserIdAsync();
        if (!userId.HasValue)
        {
            return;
        }

        var result = await _settingsCore.GetSettingAsync(
            CoreSettingsKeys.UserCategory,
            CoreSettingsKeys.Search.TokenDelimiter,
            userId.Value
        );
        if (
            result.IsSuccess
            && result.Data is not null
            && string.IsNullOrWhiteSpace(result.Data.Value) is false
        )
        {
            _delimiter = Helper_SearchTokens.NormalizeDelimiter(result.Data.Value.Trim());
        }
    }

    public async Task<bool> SaveDelimiterAsync(char delimiter)
    {
        if (Helper_SearchTokens.IsAllowedDelimiter(delimiter) is false)
        {
            return false;
        }

        var userId = await ResolveCurrentUserIdAsync();
        if (!userId.HasValue)
        {
            return false;
        }

        var result = await _settingsCore.SetSettingAsync(
            CoreSettingsKeys.UserCategory,
            CoreSettingsKeys.Search.TokenDelimiter,
            delimiter.ToString(),
            userId.Value
        );
        if (!result.IsSuccess)
        {
            _logger.LogWarning(
                $"Failed to persist the multi-term search separator: {result.ErrorMessage}"
            );
            return false;
        }

        _delimiter = delimiter;
        return true;
    }

    public string[] Split(string? searchText) =>
        Helper_SearchTokens.Split(searchText, _delimiter);

    public bool MatchesAll(string? searchText, Func<string, bool> tokenMatches) =>
        Helper_SearchTokens.MatchesAll(searchText, _delimiter, tokenMatches);

    private async Task<int?> ResolveCurrentUserIdAsync()
    {
        if (
            _sessionManager.CurrentSession?.User?.EmployeeNumber is int currentUserId
            && currentUserId > 0
        )
        {
            return currentUserId;
        }

        var userResult = await _userDao.GetUserByWindowsUsernameAsync(Environment.UserName);
        if (!userResult.IsSuccess || userResult.Data is null)
        {
            return null;
        }

        return userResult.Data.EmployeeNumber;
    }
}
