using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using Material.Icons;
using MTM_Receiving_Application.Module_Core.Models.Enums;

namespace MTM_Receiving_Application.Module_Core.Models.Core;

/// <summary>
/// Model representing help content for the application
/// Used by IService_Help to provide contextual help, tips, tooltips, and tutorials
/// </summary>
public partial class Model_HelpContent : ObservableObject
{
    [ObservableProperty]
    public partial string Key { get; set; }

    [ObservableProperty]
    public partial string Title { get; set; }

    [ObservableProperty]
    public partial string Content { get; set; }

    [ObservableProperty]
    public partial string Category { get; set; }

    [ObservableProperty]
    public partial Enum_HelpType HelpType { get; set; }

    [ObservableProperty]
    public partial string Icon { get; set; }

    [ObservableProperty]
    public partial Enum_HelpSeverity Severity { get; set; }

    [ObservableProperty]
    public partial string TooltipFooter { get; set; }

    [ObservableProperty]
    public partial List<string> RelatedKeys { get; set; }

    [ObservableProperty]
    public partial DateTime LastUpdated { get; set; }

    public Model_HelpContent()
    {
        Key = string.Empty;
        Title = string.Empty;
        Content = string.Empty;
        Category = string.Empty;
        HelpType = Enum_HelpType.Info;
        Icon = "HelpCircle";
        Severity = Enum_HelpSeverity.Info;
        TooltipFooter = string.Empty;
        RelatedKeys = [];
        LastUpdated = DateTime.Now;
    }

    /// <summary>
    /// Gets the MaterialIconKind enum for displaying the icon
    /// </summary>
    public MaterialIconKind IconKind
    {
        get
        {
            if (
                !string.IsNullOrEmpty(Icon)
                && Enum.TryParse<MaterialIconKind>(Icon, true, out var kind)
            )
            {
                return kind;
            }
            return MaterialIconKind.HelpCircle;
        }
    }
}
