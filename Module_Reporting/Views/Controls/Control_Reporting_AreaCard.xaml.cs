using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace MTM_Receiving_Application.Module_Reporting.Views.Controls;

/// <summary>
/// A report area drawn as a selectable card: icon and name, a selection badge, and the record
/// count the area holds for the chosen dates. The whole card is the toggle.
/// </summary>
public sealed partial class Control_Reporting_AreaCard : UserControl
{
    public static readonly DependencyProperty GlyphProperty = DependencyProperty.Register(
        nameof(Glyph),
        typeof(string),
        typeof(Control_Reporting_AreaCard),
        new PropertyMetadata(string.Empty)
    );

    public static readonly DependencyProperty TitleProperty = DependencyProperty.Register(
        nameof(Title),
        typeof(string),
        typeof(Control_Reporting_AreaCard),
        new PropertyMetadata(string.Empty)
    );

    public static readonly DependencyProperty CountProperty = DependencyProperty.Register(
        nameof(Count),
        typeof(int),
        typeof(Control_Reporting_AreaCard),
        new PropertyMetadata(0)
    );

    public static readonly DependencyProperty IsSelectedProperty = DependencyProperty.Register(
        nameof(IsSelected),
        typeof(bool),
        typeof(Control_Reporting_AreaCard),
        new PropertyMetadata(false)
    );

    public Control_Reporting_AreaCard()
    {
        InitializeComponent();
    }

    /// <summary>The Segoe Fluent glyph shown beside the area name.</summary>
    public string Glyph
    {
        get => (string)GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    /// <summary>The area name shown on the card.</summary>
    public string Title
    {
        get => (string)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    /// <summary>How many records the area holds for the chosen dates.</summary>
    public int Count
    {
        get => (int)GetValue(CountProperty);
        set => SetValue(CountProperty, value);
    }

    /// <summary>True while the area is ticked for the report.</summary>
    public bool IsSelected
    {
        get => (bool)GetValue(IsSelectedProperty);
        set => SetValue(IsSelectedProperty, value);
    }
}
