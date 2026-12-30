using System.Collections.ObjectModel;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One Print Labels category group.
/// </summary>
public sealed class Model_PrintLabelsPanel
{
    /// <summary>Creates the panel from its title and items.</summary>
    /// <param name="title">The panel heading.</param>
    /// <param name="items">The cards shown under the heading.</param>
    public Model_PrintLabelsPanel(string title, ObservableCollection<Model_PrintLabelsItem> items)
    {
        Title = title;
        Items = items;
    }

    /// <summary>The panel heading.</summary>
    public string Title { get; }

    /// <summary>The cards shown under the heading.</summary>
    public ObservableCollection<Model_PrintLabelsItem> Items { get; }
}
