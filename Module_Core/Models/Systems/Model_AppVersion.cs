using System;
using System.Globalization;

namespace MTM_Receiving_Application.Module_Core.Models.Systems;

/// <summary>
/// The running application's version and the database's required version, and whether they agree.
/// </summary>
/// <param name="ApplicationVersion">The running application version.</param>
/// <param name="DatabaseVersion">The required version reported by the database, or null when unreadable.</param>
public sealed record Model_AppVersion(string ApplicationVersion, string? DatabaseVersion)
{
    /// <summary>Gets the application version as the title-bar pill shows it.</summary>
    public string DisplayText
    {
        get
        {
            var parts = (ApplicationVersion ?? string.Empty).Split('.');
            return parts.Length == 4 && parts[3] == "0"
                ? "v" + string.Join('.', parts[..3])
                : "v" + ApplicationVersion;
        }
    }

    /// <summary>Gets a value indicating whether the database reports the same version.</summary>
    public bool IsCurrent =>
        string.Equals(
            Normalised(ApplicationVersion),
            Normalised(DatabaseVersion),
            StringComparison.Ordinal
        );

    private static string Normalised(string? version)
    {
        if (string.IsNullOrWhiteSpace(version))
        {
            return string.Empty;
        }

        var parts = version.Trim().TrimStart('v', 'V').Split('.');
        var numbers = new System.Collections.Generic.List<int>(parts.Length);
        foreach (var part in parts)
        {
            numbers.Add(
                int.TryParse(
                    part,
                    NumberStyles.Integer,
                    CultureInfo.InvariantCulture,
                    out var value
                )
                    ? value
                    : -1
            );
        }

        while (numbers.Count > 1 && numbers[^1] == 0)
        {
            numbers.RemoveAt(numbers.Count - 1);
        }

        return string.Join('.', numbers);
    }
}
