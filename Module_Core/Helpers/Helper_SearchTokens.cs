using System;
using System.Collections.Generic;
using System.Linq;

namespace MTM_Receiving_Application.Module_Core.Helpers;

/// <summary>
/// Splits a search box into terms that must all match, using the separator chosen in Core Settings.
/// </summary>
public static class Helper_SearchTokens
{
    public const char DefaultDelimiter = '|';

    private static readonly char[] s_allowedDelimiters =
    [
        '|',
        '~',
        '^',
        '¦',
        '§',
        '¤',
        '‡',
        '†',
        '¬',
        '±',
    ];
    private static readonly string[] s_delimiterOptions = Array.ConvertAll(
        s_allowedDelimiters,
        character => character.ToString()
    );

    public static IReadOnlyList<char> AllowedDelimiters => s_allowedDelimiters;

    public static IReadOnlyList<string> DelimiterOptions => s_delimiterOptions;

    public static bool IsAllowedDelimiter(char value) =>
        Array.IndexOf(s_allowedDelimiters, value) >= 0;

    public static char NormalizeDelimiter(string? value) =>
        value is { Length: 1 } && IsAllowedDelimiter(value[0])
            ? value[0]
            : DefaultDelimiter;

    public static char NormalizeDelimiter(char value) =>
        IsAllowedDelimiter(value) ? value : DefaultDelimiter;

    public static string[] Split(string? searchText, char delimiter)
    {
        if (string.IsNullOrWhiteSpace(searchText))
        {
            return [];
        }

        return searchText.Split(
            delimiter,
            StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
        );
    }

    public static bool MatchesAll(string? searchText, char delimiter, Func<string, bool> tokenMatches)
    {
        ArgumentNullException.ThrowIfNull(tokenMatches);

        var tokens = Split(searchText, delimiter);
        return tokens.Length == 0 || tokens.All(tokenMatches);
    }
}
