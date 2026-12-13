using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Dunnage.Models;

/// <summary>
/// Represents a dynamic spec input field for dunnage label generation
/// </summary>
public partial class Model_SpecInput : ObservableObject
{
    [ObservableProperty]
    public partial string SpecName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SpecType { get; set; } = "text"; // "text", "number", "boolean"

    [ObservableProperty]
    public partial object? Value { get; set; }

    [ObservableProperty]
    public partial string? Unit { get; set; }

    [ObservableProperty]
    public partial bool IsRequired { get; set; }

    [ObservableProperty]
    public partial List<string> Choices { get; set; } = new();
}
