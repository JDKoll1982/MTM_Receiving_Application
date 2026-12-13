using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Dunnage.Models;

/// <summary>
/// Represents a user-defined custom field (UDC slot) for dunnage types.
/// Corresponds to dunnage_custom_fields table.
/// </summary>
public partial class Model_CustomFieldDefinition : ObservableObject
{
    [ObservableProperty]
    public partial int Id { get; set; }

    [ObservableProperty]
    public partial int DunnageTypeId { get; set; }

    [ObservableProperty]
    public partial string FieldName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string FieldType { get; set; } = "Text";

    [ObservableProperty]
    public partial int DisplayOrder { get; set; }

    [ObservableProperty]
    public partial bool IsRequired { get; set; }

    [ObservableProperty]
    public partial string? Unit { get; set; }

    [ObservableProperty]
    public partial decimal? MinValue { get; set; }

    [ObservableProperty]
    public partial decimal? MaxValue { get; set; }

    [ObservableProperty]
    public partial string? DefaultValue { get; set; }

    [ObservableProperty]
    public partial string? ValidationRules { get; set; }

    [ObservableProperty]
    public partial List<string> Choices { get; set; } = new();

    [ObservableProperty]
    public partial DateTime CreatedDate { get; set; } = DateTime.Now;

    [ObservableProperty]
    public partial string CreatedBy { get; set; } = string.Empty;

    /// <summary>
    /// Gets the udc slot column name (udc1..udc10) that backs this field.
    /// DisplayOrder is 1-based; values outside 1-10 map to an empty string.
    /// </summary>
    public string UdcColumnName =>
        DisplayOrder is >= 1 and <= 10 ? $"udc{DisplayOrder}" : string.Empty;

    /// <summary>
    /// Returns a summary string for display in the UI
    /// </summary>
    public string GetSummary()
    {
        string required = IsRequired ? " (Required)" : string.Empty;
        return $"{FieldType}{required}";
    }
}
