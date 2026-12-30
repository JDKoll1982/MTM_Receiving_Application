using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One button inside a Print Labels panel.
/// </summary>
public partial class Model_PrintLabelsItem : ObservableObject
{
    /// <summary>Creates an item with its stable key and visible title.</summary>
    /// <param name="key">The stable key the page uses to route the press.</param>
    /// <param name="title">The button text.</param>
    /// <param name="description">A short helper line, or empty.</param>
    public Model_PrintLabelsItem(string key, string title, string description = "")
    {
        Key = key;
        Title = title;
        Description = description;
    }

    /// <summary>The stable key the page uses to route the press.</summary>
    public string Key { get; }

    /// <summary>The button text.</summary>
    public string Title { get; }

    /// <summary>A short helper line, or empty.</summary>
    public string Description { get; }

    /// <summary>The packaged artwork for the card's illustration.</summary>
    public string ArtworkUri => $"ms-appx:///Assets/Icons/PrintLabels/{Key}.png";

    /// <summary>True when the button can be pressed.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ContentOpacity))]
    public partial bool IsEnabled { get; set; } = true;

    /// <summary>Why the button is disabled, or null when it is enabled.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasDisabledReason))]
    public partial string? DisabledReason { get; set; }

    /// <summary>True when a disabled tooltip has text to show.</summary>
    public bool HasDisabledReason => !string.IsNullOrWhiteSpace(DisabledReason);

    /// <summary>Opacities the card illustration and text while the button is disabled.</summary>
    public double ContentOpacity => IsEnabled ? 1.0 : 0.45;
}
