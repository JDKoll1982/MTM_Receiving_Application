using System;
using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Lookup;

/// <summary>
/// Generic prefix padding rule that can be applied by typed lookup strategies.
/// </summary>
public sealed class Model_SharedLookupPrefixPaddingRule
{
    public string Prefix { get; init; } = string.Empty;

    public int MaxLength { get; init; } = 0;

    public char PadCharacter { get; init; } = '0';

    public bool IsEnabled { get; init; } = true;

    public bool AppliesTo(string value)
    {
        if (!IsEnabled || string.IsNullOrWhiteSpace(Prefix) || string.IsNullOrWhiteSpace(value))
        {
            return false;
        }

        return value.Trim().StartsWith(Prefix.Trim(), StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Parses the stored part-number padding rules into the rules a lookup control can apply.
    /// Property names are matched case-insensitively and a number may be written either as a number
    /// or as a string. A rule that cannot pad anything (blank prefix, zero length, disabled) is
    /// dropped, and malformed input yields no rules rather than an error, because padding is an
    /// optional convenience.
    /// </summary>
    /// <param name="rulesJson">The stored JSON array, or null or blank.</param>
    public static IReadOnlyList<Model_SharedLookupPrefixPaddingRule> ParseMany(string? rulesJson)
    {
        if (string.IsNullOrWhiteSpace(rulesJson))
        {
            return (Model_SharedLookupPrefixPaddingRule[])[];
        }

        try
        {
            using var document = System.Text.Json.JsonDocument.Parse(rulesJson);
            if (document.RootElement.ValueKind != System.Text.Json.JsonValueKind.Array)
            {
                return (Model_SharedLookupPrefixPaddingRule[])[];
            }

            var rules = new List<Model_SharedLookupPrefixPaddingRule>();
            foreach (var item in document.RootElement.EnumerateArray())
            {
                var prefix = ReadString(item, "Prefix");
                if (string.IsNullOrWhiteSpace(prefix))
                {
                    continue;
                }

                if (!ReadBool(item, "IsEnabled", defaultValue: true))
                {
                    continue;
                }

                var maxLength = ReadInt(item, "MaxLength", defaultValue: 10);
                if (maxLength <= 0)
                {
                    continue;
                }

                rules.Add(
                    new Model_SharedLookupPrefixPaddingRule
                    {
                        Prefix = prefix.Trim().ToUpperInvariant(),
                        MaxLength = maxLength,
                        PadCharacter = ReadChar(item, "PadChar", defaultValue: '0'),
                    }
                );
            }

            return rules;
        }
        catch (System.Text.Json.JsonException)
        {
            return (Model_SharedLookupPrefixPaddingRule[])[];
        }
    }

    private static string? ReadString(System.Text.Json.JsonElement element, string name)
    {
        if (!TryReadProperty(element, name, out var property))
        {
            return null;
        }

        return property.ValueKind == System.Text.Json.JsonValueKind.String
            ? property.GetString()
            : property.ToString();
    }

    private static bool ReadBool(
        System.Text.Json.JsonElement element,
        string name,
        bool defaultValue
    )
    {
        if (!TryReadProperty(element, name, out var property))
        {
            return defaultValue;
        }

        return property.ValueKind switch
        {
            System.Text.Json.JsonValueKind.True => true,
            System.Text.Json.JsonValueKind.False => false,
            System.Text.Json.JsonValueKind.String => bool.TryParse(
                property.GetString(),
                out var parsed
            )
                ? parsed
                : defaultValue,
            _ => defaultValue,
        };
    }

    private static int ReadInt(
        System.Text.Json.JsonElement element,
        string name,
        int defaultValue
    )
    {
        if (!TryReadProperty(element, name, out var property))
        {
            return defaultValue;
        }

        if (
            property.ValueKind == System.Text.Json.JsonValueKind.Number
            && property.TryGetInt32(out var numericValue)
        )
        {
            return numericValue;
        }

        if (
            property.ValueKind == System.Text.Json.JsonValueKind.String
            && int.TryParse(property.GetString(), out var parsed)
        )
        {
            return parsed;
        }

        return defaultValue;
    }

    private static char ReadChar(
        System.Text.Json.JsonElement element,
        string name,
        char defaultValue
    )
    {
        var value = ReadString(element, name);
        return string.IsNullOrWhiteSpace(value) ? defaultValue : value[0];
    }

    private static bool TryReadProperty(
        System.Text.Json.JsonElement element,
        string propertyName,
        out System.Text.Json.JsonElement value
    )
    {
        foreach (var property in element.EnumerateObject())
        {
            if (string.Equals(property.Name, propertyName, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }
}
