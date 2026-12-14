using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MTM_Receiving_Application.Module_Core.Behaviors;
/// <summary>
/// Forces textbox input to uppercase while preserving the caret position.
/// </summary>
public static class Behavior_TextBoxCharacterCasing
{
    private static readonly StringComparer s_comparison = StringComparer.OrdinalIgnoreCase;
    private static readonly ConcurrentDictionary<string, byte> s_presetHeatLotExceptions = new(
        StringComparer.OrdinalIgnoreCase)
    {
        ["Refer to Vendor Tag"] = 0,
        ["N/A"] = 0,
        ["Old Coil"] = 0,
        ["Old Flatstock"] = 0,
        ["Old Product"] = 0,
    };

    /// <summary>
    /// Adds heat/lot preset names whose casing must survive the uppercase textbox behavior.
    /// </summary>
    /// <param name="presetFillers">Preset names loaded from settings.</param>
    public static void RegisterHeatLotPresetFillers(IEnumerable<string> presetFillers)
    {
        ArgumentNullException.ThrowIfNull(presetFillers);

        foreach (var presetFiller in presetFillers)
        {
            if (!string.IsNullOrWhiteSpace(presetFiller))
            {
                s_presetHeatLotExceptions[presetFiller.Trim()] = 0;
            }
        }
    }

    // Lazy registration avoids WinRT DependencyProperty init in non-XAML hosts (unit tests).
    private static readonly Lazy<DependencyProperty> s_forceUppercaseProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "ForceUppercase",
                typeof(bool),
                typeof(Behavior_TextBoxCharacterCasing),
                new PropertyMetadata(false, OnForceUppercaseChanged)
            )
    );

    private static readonly Lazy<DependencyProperty> s_isUpdatingTextProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "IsUpdatingText",
                typeof(bool),
                typeof(Behavior_TextBoxCharacterCasing),
                new PropertyMetadata(false)
            )
    );

    public static bool GetForceUppercase(DependencyObject obj)
    {
        return (bool)obj.GetValue(s_forceUppercaseProperty.Value);
    }

    public static void SetForceUppercase(DependencyObject obj, bool value)
    {
        obj.SetValue(s_forceUppercaseProperty.Value, value);
    }

    private static bool GetIsUpdatingText(DependencyObject obj)
    {
        return (bool)obj.GetValue(s_isUpdatingTextProperty.Value);
    }

    private static void SetIsUpdatingText(DependencyObject obj, bool value)
    {
        obj.SetValue(s_isUpdatingTextProperty.Value, value);
    }

    private static void OnForceUppercaseChanged(
        DependencyObject dependencyObject,
        DependencyPropertyChangedEventArgs args
    )
    {
        if (dependencyObject is not TextBox textBox)
        {
            return;
        }

        textBox.TextChanging -= TextBox_TextChanging;

        if (args.NewValue is true)
        {
            textBox.TextChanging += TextBox_TextChanging;
        }
    }

    private static void TextBox_TextChanging(TextBox sender, TextBoxTextChangingEventArgs args)
    {
        if (GetIsUpdatingText(sender))
        {
            return;
        }

        var currentText = sender.Text ?? string.Empty;
        var upperText = NormalizeText(currentText);
        if (string.Equals(currentText, upperText, StringComparison.Ordinal))
        {
            return;
        }

        var selectionStart = sender.SelectionStart;
        var selectionLength = sender.SelectionLength;

        SetIsUpdatingText(sender, true);
        sender.Text = upperText;
        sender.SelectionStart = selectionStart;
        sender.SelectionLength = selectionLength;
        SetIsUpdatingText(sender, false);
    }

    /// <summary>
    /// Returns the forced-uppercase text unless the value matches one of the exception values.
    /// </summary>
    /// <param name="text">The current text value.</param>
    /// <param name="uppercaseExceptions">Values that should preserve their original casing.</param>
    /// <returns>The normalized text value.</returns>
    public static string NormalizeText(string? text, IEnumerable<string>? uppercaseExceptions)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return string.Empty;
        }

        var trimmedText = text.Trim();
        var exceptions = uppercaseExceptions ?? s_presetHeatLotExceptions.Keys;
        if (MatchesException(trimmedText, exceptions))
        {
            return trimmedText;
        }

        return trimmedText.ToUpperInvariant();
    }

    /// <summary>
    /// Returns the default forced-uppercase text behavior with built-in Heat/Lot exceptions.
    /// </summary>
    /// <param name="text">The current text value.</param>
    /// <returns>The normalized text value.</returns>
    public static string NormalizeText(string? text)
    {
        return NormalizeText(text, s_presetHeatLotExceptions.Keys);
    }

    private static bool MatchesException(string text, IEnumerable<string>? uppercaseExceptions)
    {
        if (uppercaseExceptions is null)
        {
            return false;
        }

        foreach (var uppercaseException in uppercaseExceptions)
        {
            if (!string.IsNullOrWhiteSpace(uppercaseException) && s_comparison.Equals(text, uppercaseException.Trim()))
            {
                return true;
            }
        }

        return false;
    }
}
