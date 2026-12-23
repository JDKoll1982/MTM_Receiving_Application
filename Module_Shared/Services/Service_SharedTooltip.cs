using System;
using System.Collections.Generic;
using System.Linq;
using Material.Icons;
using Material.Icons.WinUI3;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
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

    private const string RichContainerStyleKey = "TooltipRichContainerStyle";
    private const string DeveloperRichContainerStyleKey = "TooltipDeveloperRichContainerStyle";
    private const string RichPanelStyleKey = "TooltipRichPanelStyle";
    private const string RichHeaderStyleKey = "TooltipRichHeaderStyle";
    private const string RichTitleStyleKey = "TooltipRichTitleStyle";
    private const string RichBodyStyleKey = "TooltipRichBodyStyle";
    private const string RichFooterStyleKey = "TooltipRichFooterStyle";
    private const string RichAccentStyleKey = "TooltipRichAccentStyle";
    private const string RichWarningAccentStyleKey = "TooltipRichWarningAccentStyle";
    private const string RichCriticalAccentStyleKey = "TooltipRichCriticalAccentStyle";
    private const string RichIconTileStyleKey = "TooltipRichIconTileStyle";
    private const string RichIconStyleKey = "TooltipRichIconStyle";
    private const string RichWarningIconStyleKey = "TooltipRichWarningIconStyle";
    private const string RichCriticalIconStyleKey = "TooltipRichCriticalIconStyle";
    private const string RichDividerStyleKey = "TooltipRichDividerStyle";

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

        var helpRecord = _helpService?.GetHelpContent($"Tooltip.{resourceKey}");
        var title = NormalizeOptional(helpRecord?.Title);
        var footer = NormalizeOptional(helpRecord?.TooltipFooter);
        var hasRichMetadata = title is not null || footer is not null;

        return new Model_TooltipPresentation(
            GetTooltipText(resourceKey, fallbackText),
            files,
            IsDeveloper
        )
        {
            Title = title,
            Footer = footer,
            IconKind = hasRichMetadata ? ResolveIconKind(helpRecord) : null,
            Severity = hasRichMetadata
                ? helpRecord?.Severity ?? Enum_HelpSeverity.Info
                : Enum_HelpSeverity.Info,
        };
    }

    /// <inheritdoc />
    public ToolTip CreateTooltip(
        string? resourceKey,
        IEnumerable<string>? associatedFiles = null,
        string? fallbackText = null
    )
    {
        var presentation = ResolvePresentation(resourceKey, associatedFiles, fallbackText);

        if (IsRich(presentation))
        {
            return CreateRichTooltip(presentation);
        }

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

    private static bool IsRich(Model_TooltipPresentation presentation) =>
        !string.IsNullOrWhiteSpace(presentation.Title)
        || !string.IsNullOrWhiteSpace(presentation.Footer);

    private static string? NormalizeOptional(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static MaterialIconKind? ResolveIconKind(Model_HelpContent? helpRecord)
    {
        if (helpRecord is null || string.IsNullOrWhiteSpace(helpRecord.Icon))
        {
            return null;
        }

        var iconKind = helpRecord.IconKind;
        return Enum.IsDefined(iconKind) ? iconKind : MaterialIconKind.HelpCircle;
    }

    private static ToolTip CreateRichTooltip(Model_TooltipPresentation presentation)
    {
        var layout = new Grid();
        layout.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
        layout.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        );

        var accent = new Border();
        ApplyStyle(accent, AccentStyleKey(presentation.Severity));
        layout.Children.Add(accent);

        var panel = new StackPanel();
        ApplyStyle(panel, RichPanelStyleKey);
        Grid.SetColumn(panel, 1);

        if (!string.IsNullOrWhiteSpace(presentation.Title))
        {
            panel.Children.Add(CreateRichHeader(presentation));
        }

        var body = new TextBlock { Text = presentation.Text };
        ApplyStyle(body, RichBodyStyleKey);
        panel.Children.Add(body);

        if (!string.IsNullOrWhiteSpace(presentation.Footer))
        {
            var divider = new Border();
            ApplyStyle(divider, RichDividerStyleKey);
            panel.Children.Add(divider);

            var footer = new TextBlock { Text = presentation.Footer };
            ApplyStyle(footer, RichFooterStyleKey);
            panel.Children.Add(footer);
        }

        layout.Children.Add(panel);

        var container = new Border { Child = layout };
        ApplyStyle(
            container,
            presentation.IsDeveloperMode
                ? DeveloperRichContainerStyleKey
                : RichContainerStyleKey
        );

        return CreateChromeTooltip(
            container,
            presentation.IsDeveloperMode ? DeveloperChromeStyleKey : StandardChromeStyleKey
        );
    }

    private static Grid CreateRichHeader(Model_TooltipPresentation presentation)
    {
        var header = new Grid();
        ApplyStyle(header, RichHeaderStyleKey);

        var column = 0;

        if (presentation.IconKind is { } iconKind)
        {
            header.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var icon = new MaterialIcon { Kind = iconKind };
            ApplyStyle(icon, IconStyleKey(presentation.Severity));

            var tile = new Border { Child = icon };
            ApplyStyle(tile, RichIconTileStyleKey);
            Grid.SetColumn(tile, column++);
            header.Children.Add(tile);
        }

        header.ColumnDefinitions.Add(
            new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }
        );

        var title = new TextBlock { Text = presentation.Title };
        ApplyStyle(title, RichTitleStyleKey);
        Grid.SetColumn(title, column);
        header.Children.Add(title);

        return header;
    }

    private static string AccentStyleKey(Enum_HelpSeverity severity) =>
        severity switch
        {
            Enum_HelpSeverity.Warning => RichWarningAccentStyleKey,
            Enum_HelpSeverity.Critical => RichCriticalAccentStyleKey,
            _ => RichAccentStyleKey,
        };

    private static string IconStyleKey(Enum_HelpSeverity severity) =>
        severity switch
        {
            Enum_HelpSeverity.Warning => RichWarningIconStyleKey,
            Enum_HelpSeverity.Critical => RichCriticalIconStyleKey,
            _ => RichIconStyleKey,
        };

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
