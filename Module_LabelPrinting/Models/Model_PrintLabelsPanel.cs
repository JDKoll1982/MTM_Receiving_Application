using System.Collections.ObjectModel;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One collapsible Print Labels category panel.
/// </summary>
public sealed class Model_PrintLabelsPanel
{
    /// <summary>Creates the panel from its title and items.</summary>
    /// <param name="title">The panel heading.</param>
    /// <param name="items">The buttons shown when the panel is expanded.</param>
    public Model_PrintLabelsPanel(string title, ObservableCollection<Model_PrintLabelsItem> items)
    {
        Title = title;
        Items = items;
    }

    /// <summary>The panel heading.</summary>
    public string Title { get; }

    /// <summary>The buttons shown when the panel is expanded.</summary>
    public ObservableCollection<Model_PrintLabelsItem> Items { get; }
}
