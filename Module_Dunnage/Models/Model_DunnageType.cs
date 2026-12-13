using System;
using CommunityToolkit.Mvvm.ComponentModel;
using Material.Icons;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Dunnage.Helpers;

namespace MTM_Receiving_Application.Module_Dunnage.Models;

/// <summary>
/// Represents a dunnage type classification.
/// Database Table: dunnage_types
/// </summary>
public partial class Model_DunnageType : ObservableObject
{
    [ObservableProperty]
    public partial int Id { get; set; }

    [ObservableProperty]
    public partial string TypeName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string Icon { get; set; } = "\uDB81\uDF20"; // Default to box icon (Fluent System Icons)

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasImagePath))]
    [NotifyPropertyChangedFor(nameof(ImageSource))]
    public partial string? ImagePath { get; set; }

    [ObservableProperty]
    public partial string CreatedBy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime CreatedDate { get; set; } = DateTime.Now;

    [ObservableProperty]
    public partial string? ModifiedBy { get; set; }

    [ObservableProperty]
    public partial DateTime? ModifiedDate { get; set; }

    // Aliases for ViewModel compatibility (spec 010-dunnage-complete)

    public string DunnageType
    {
        get => TypeName;
        set => TypeName = value;
    }

    public DateTime DateAdded
    {
        get => CreatedDate;
        set => CreatedDate = value;
    }

    public string AddedBy
    {
        get => CreatedBy;
        set => CreatedBy = value;
    }

    public DateTime? LastModified
    {
        get => ModifiedDate;
        set => ModifiedDate = value;
    }

    /// <summary>
    /// Gets the MaterialIconKind enum for displaying the icon
    /// </summary>
    public MaterialIconKind IconKind
    {
        get
        {
            // Try to parse the Icon string as a MaterialIconKind enum
            if (
                !string.IsNullOrEmpty(Icon)
                && Enum.TryParse<MaterialIconKind>(Icon, true, out var kind)
            )
            {
                return kind;
            }
            // Default to PackageVariantClosed if parsing fails
            return MaterialIconKind.PackageVariantClosed;
        }
    }

    public bool HasImagePath => string.IsNullOrWhiteSpace(ImagePath) is false;

    public ImageSource? ImageSource => Helper_DunnageImagePaths.CreateImageSource(ImagePath);
}
