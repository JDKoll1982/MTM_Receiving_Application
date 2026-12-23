using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Attached properties that give an element the application's shared custom tooltip.
/// </summary>
/// <remarks>
/// Ported from MTM_Waitlist. <c>ResourceKey</c> names a help-service tooltip key (the argument
/// accepted by <c>IService_Help.GetTooltip</c>, for example <c>Button.Refresh</c>);
/// <c>FallbackText</c> is shown when no key is set or the key resolves to nothing, so a value-echo
/// tooltip sets only fallback text. A control that declares neither gets no tooltip.
/// <c>AssociatedFiles</c> is pipe-separated and records where the tooltip's state lives.
/// </remarks>
public static class TooltipBehavior
{
    private static readonly ConditionalWeakTable<FrameworkElement, TooltipOwnership> s_ownedTooltips =
        new();

    private static readonly Lazy<DependencyProperty> s_isApplyScheduledProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "IsApplyScheduled",
                typeof(bool),
                typeof(TooltipBehavior),
                new PropertyMetadata(false)
            )
    );

    private static readonly Lazy<DependencyProperty> s_resourceKeyProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "ResourceKey",
                typeof(string),
                typeof(TooltipBehavior),
                new PropertyMetadata(null, OnTooltipMetadataChanged)
            )
    );

    private static readonly Lazy<DependencyProperty> s_associatedFilesProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "AssociatedFiles",
                typeof(string),
                typeof(TooltipBehavior),
                new PropertyMetadata(null, OnTooltipMetadataChanged)
            )
    );

    private static readonly Lazy<DependencyProperty> s_fallbackTextProperty = new(
        () =>
            DependencyProperty.RegisterAttached(
                "FallbackText",
                typeof(string),
                typeof(TooltipBehavior),
                new PropertyMetadata(null, OnTooltipMetadataChanged)
            )
    );

    /// <summary>Gets the help-service tooltip key attached to an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <returns>The key, or null when none is set.</returns>
    public static string? GetResourceKey(DependencyObject obj) =>
        (string?)obj.GetValue(s_resourceKeyProperty.Value);

    /// <summary>Sets the help-service tooltip key on an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <param name="value">The key, or null to clear it.</param>
    public static void SetResourceKey(DependencyObject obj, string? value) =>
        obj.SetValue(s_resourceKeyProperty.Value, value);

    /// <summary>Gets the pipe-separated associated files attached to an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <returns>The associated files, or null when none is set.</returns>
    public static string? GetAssociatedFiles(DependencyObject obj) =>
        (string?)obj.GetValue(s_associatedFilesProperty.Value);

    /// <summary>Sets the pipe-separated associated files on an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <param name="value">The associated files, or null to clear them.</param>
    public static void SetAssociatedFiles(DependencyObject obj, string? value) =>
        obj.SetValue(s_associatedFilesProperty.Value, value);

    /// <summary>Gets the fallback tooltip text attached to an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <returns>The fallback text, or null when none is set.</returns>
    public static string? GetFallbackText(DependencyObject obj) =>
        (string?)obj.GetValue(s_fallbackTextProperty.Value);

    /// <summary>Sets the fallback tooltip text on an element.</summary>
    /// <param name="obj">The element carrying the property.</param>
    /// <param name="value">The fallback text, or null to clear it.</param>
    public static void SetFallbackText(DependencyObject obj, string? value) =>
        obj.SetValue(s_fallbackTextProperty.Value, value);

    private static bool GetIsApplyScheduled(DependencyObject obj) =>
        (bool)obj.GetValue(s_isApplyScheduledProperty.Value);

    private static void SetIsApplyScheduled(DependencyObject obj, bool value) =>
        obj.SetValue(s_isApplyScheduledProperty.Value, value);

    private static void OnTooltipMetadataChanged(
        DependencyObject d,
        DependencyPropertyChangedEventArgs e
    )
    {
        if (d is FrameworkElement element)
        {
            ScheduleTooltipApply(element);
        }
    }

    private static void ScheduleTooltipApply(FrameworkElement element)
    {
        // Avoid resolving resources or DI while XAML is still parsing during startup.
        if (element.IsLoaded)
        {
            ApplyTooltip(element);
            return;
        }

        if (GetIsApplyScheduled(element))
        {
            return;
        }

        SetIsApplyScheduled(element, true);
        element.Loaded += OnElementLoaded;
    }

    private static void OnElementLoaded(object sender, RoutedEventArgs e)
    {
        if (sender is not FrameworkElement element)
        {
            return;
        }

        element.Loaded -= OnElementLoaded;
        SetIsApplyScheduled(element, false);
        ApplyTooltip(element);
    }

    private static void ApplyTooltip(FrameworkElement element)
    {
        try
        {
            var resourceKey = GetResourceKey(element);
            var associatedFiles = ParseFiles(GetAssociatedFiles(element));
            var fallbackText = GetFallbackText(element);

            // A control that declares neither a key nor text has nothing to say: applying the
            // service's "More details" placeholder to it would invent a tooltip nobody asked for.
            if (string.IsNullOrWhiteSpace(resourceKey) && string.IsNullOrWhiteSpace(fallbackText))
            {
                RemoveOwnedTooltip(element);
                return;
            }

            var tooltipService = SharedServiceLocator.TooltipService;
            if (tooltipService is null)
            {
                return;
            }

            var tooltip = tooltipService.CreateTooltip(resourceKey, associatedFiles, fallbackText);
            ToolTipService.SetToolTip(element, tooltip);
            s_ownedTooltips.GetOrCreateValue(element).AppliedTooltip = tooltip;
        }
        catch (Exception)
        {
            // Tooltip wiring must never break page construction or startup.
        }
    }

    private static void RemoveOwnedTooltip(FrameworkElement element)
    {
        if (
            !s_ownedTooltips.TryGetValue(element, out var ownership)
            || ownership.AppliedTooltip is not { } ownedTooltip
        )
        {
            return;
        }

        if (ReferenceEquals(ToolTipService.GetToolTip(element), ownedTooltip))
        {
            ToolTipService.SetToolTip(element, null);
        }

        s_ownedTooltips.Remove(element);
    }

    private static IEnumerable<string> ParseFiles(string? files)
    {
        if (string.IsNullOrWhiteSpace(files))
        {
            return Array.Empty<string>();
        }

        return files.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
    }

    private sealed class TooltipOwnership
    {
        public ToolTip? AppliedTooltip { get; set; }
    }
}
