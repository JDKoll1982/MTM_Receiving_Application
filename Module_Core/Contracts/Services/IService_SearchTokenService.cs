using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace MTM_Receiving_Application.Module_Core.Contracts.Services;

/// <summary>
/// Keeps the signed-in user's multi-term search separator and splits search text with it.
/// </summary>
public interface IService_SearchTokenService
{
    char Delimiter { get; }

    IReadOnlyList<string> DelimiterOptions { get; }

    Task InitializeAsync();

    Task<bool> SaveDelimiterAsync(char delimiter);

    string[] Split(string? searchText);

    bool MatchesAll(string? searchText, Func<string, bool> tokenMatches);
}
