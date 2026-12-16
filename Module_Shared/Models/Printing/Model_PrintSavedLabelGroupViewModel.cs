using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One collapsible group of saved label rows: the rows saved together in one receiving sequence.
/// </summary>
public partial class Model_PrintSavedLabelGroupViewModel : ObservableObject
{
    /// <summary>Creates the group for one saved sequence.</summary>
    /// <param name="key">The identity of the sequence.</param>
    /// <param name="title">The heading shown on the collapsible panel.</param>
    /// <param name="isExpanded">True when the panel starts open.</param>
    /// <param name="rows">The rows in the sequence, in the order they print.</param>
    public Model_PrintSavedLabelGroupViewModel(
        string key,
        string title,
        bool isExpanded,
        IEnumerable<Model_PrintSavedLabelRowViewModel> rows
    )
    {
        Key = key;
        Title = title;
        IsExpanded = isExpanded;
        Rows = new ObservableCollection<Model_PrintSavedLabelRowViewModel>(rows);
    }

    /// <summary>The identity of the sequence.</summary>
    public string Key { get; }

    /// <summary>The heading shown on the collapsible panel.</summary>
    public string Title { get; }

    /// <summary>The rows in this sequence, in the order they print.</summary>
    public ObservableCollection<Model_PrintSavedLabelRowViewModel> Rows { get; }

    /// <summary>Whether this sequence's panel is open.</summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    /// <summary>Ticks every row in this sequence only.</summary>
    [RelayCommand]
    private void SelectAll()
    {
        foreach (var row in Rows)
        {
            row.IsSelected = true;
        }
    }

    /// <summary>Clears every tick in this sequence only.</summary>
    [RelayCommand]
    private void SelectNone()
    {
        foreach (var row in Rows)
        {
            row.IsSelected = false;
        }
    }
}
