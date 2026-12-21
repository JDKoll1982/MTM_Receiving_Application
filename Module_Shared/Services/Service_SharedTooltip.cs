using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Shared.Contracts;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// Builds the application's shared custom tooltip: a themed card whose text comes from the help
/// service, with a developer variant for the Developer role.
/// </summary>
/// <remarks>
/// Ported from the MTM_Waitlist tooltip service. Receiving keeps tooltip copy in
/// <see cref="IService_Help"/> rather than in resource maps, so a resource key is a help tooltip key
/// (for example <c>Button.Refresh</c>). A value-echo tooltip carries its text as fallback only.
/// </remarks>
public sealed class Service_SharedTooltip : IService_SharedTooltip
{
    internal const string DefaultText = "More details";

    private const string DeveloperRole = "Developer";

    private const string StandardChromeStyleKey = "TooltipStandardChromeStyle";
    private const string StandardContainerStyleKey = "TooltipStandardContainerStyle";
    private const string StandardTextStyleKey = "TooltipStandardTextStyle";

    private const string DeveloperChromeStyleKey = "TooltipDeveloperChromeStyle";
    private const string DeveloperContainerStyleKey = "TooltipDeveloperContainerStyle";
    private const string DeveloperRootPanelStyleKey = "TooltipDeveloperRootPanelStyle";
    private const string DeveloperTitleStyleKey = "TooltipDeveloperTitleStyle";

    private readonly IService_Help? _helpService;
    private readonly IService_UserPrivileges? _userPrivileges;

    /// <summary>Creates the tooltip service.</summary>
    /// <param name="helpService">Resolves a resource key to its tooltip text.</param>
    /// <param name="userPrivileges">Answers whether the signed-in user holds the Developer role.</param>
    public Service_SharedTooltip(
        IService_Help? helpService = null,
        IService_UserPrivileges? userPrivileges = null
    )
    {
        _helpService = helpService;
        _userPrivileges = userPrivileges;
    }

    private bool IsDeveloper => _userPrivileges?.HasRole(DeveloperRole) ?? false;

    /// <inheritdoc />
    public Model_TooltipPresentation ResolvePresentation(
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    )
    {
        var files =
            associatedFiles?
                .Where(static item => !string.IsNullOrWhiteSpace(item))
                .Select(static item => item.Trim())
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToArray()
            ?? Array.Empty<string>();

        if (string.IsNullOrWhiteSpace(resourceKey))
        {
            return new Model_TooltipPresentation(
                string.IsNullOrWhiteSpace(fallbackText) ? DefaultText : fallbackText!,
                files,
                IsDeveloper
            );
        }

        return new Model_TooltipPresentation(
            GetTooltipText(resourceKey, fallbackText),
            files,
            IsDeveloper
        );
    }

    /// <inheritdoc />
    public ToolTip CreateTooltip(
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    )
    {
        var presentation = ResolvePresentation(resourceKey, associatedFiles, fallbackText);
        return presentation.IsDeveloperMode
            ? CreateDeveloperTooltip(presentation.Text)
            : CreateStandardTooltip(presentation.Text);
    }

    /// <inheritdoc />
    public void ApplyToElement(
        FrameworkElement element,
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    )
    {
        if (element is null)
        {
            return;
        }

        ToolTipService.SetToolTip(element, CreateTooltip(resourceKey, associatedFiles, fallbackText));
    }

    private string GetTooltipText(string resourceKey, string? fallbackText)
    {
        var localized = _helpService?.GetTooltip(resourceKey);

        if (!string.IsNullOrWhiteSpace(localized))
        {
            return localized;
        }

        if (!string.IsNullOrWhiteSpace(fallbackText))
        {
            return fallbackText;
        }

        return resourceKey;
    }

    private static ToolTip CreateStandardTooltip(string text)
    {
        var textBlock = new TextBlock { Text = text };
        ApplyStyle(textBlock, StandardTextStyleKey);

        var content = new Border { Child = textBlock };
        ApplyStyle(content, StandardContainerStyleKey);

        return CreateChromeTooltip(content, StandardChromeStyleKey);
    }

    private static ToolTip CreateDeveloperTooltip(string text)
    {
        var root = new StackPanel();
        ApplyStyle(root, DeveloperRootPanelStyleKey);

        var title = new TextBlock { Text = text };
        ApplyStyle(title, DeveloperTitleStyleKey);
        root.Children.Add(title);

        var chrome = new Border { Child = root };
        ApplyStyle(chrome, DeveloperContainerStyleKey);

        return CreateChromeTooltip(chrome, DeveloperChromeStyleKey);
    }

    private static ToolTip CreateChromeTooltip(UIElement content, string chromeStyleKey)
    {
        var tooltip = new ToolTip { Content = content };
        ApplyStyle(tooltip, chromeStyleKey);
        return tooltip;
    }

    private static void ApplyStyle(FrameworkElement element, string styleKey)
    {
        if (TryGetResource(styleKey, out Style? style) && style is not null)
        {
            element.Style = style;
        }
    }

    private static bool TryGetResource<T>(string resourceKey, out T? resource)
        where T : class
    {
        resource = null;

        try
        {
            if (
                Application.Current?.Resources.TryGetValue(resourceKey, out var value) == true
                && value is T typed
            )
            {
                resource = typed;
                return true;
            }
        }
        catch (Exception)
        {
            // Resource lookup can fail in headless hosts; callers keep safe defaults.
        }

        return false;
    }
}
