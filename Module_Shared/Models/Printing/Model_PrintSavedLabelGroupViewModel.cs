using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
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

        foreach (var row in Rows)
        {
            row.PropertyChanged += OnRowPropertyChanged;
        }
    }

    /// <summary>The identity of the sequence.</summary>
    public string Key { get; }

    /// <summary>The heading shown on the collapsible panel.</summary>
    public string Title { get; }

    /// <summary>The rows in this sequence, in the order they print.</summary>
    public ObservableCollection<Model_PrintSavedLabelRowViewModel> Rows { get; }

    /// <summary>
    /// True when every row in this panel is ticked, false when none is, and null when only some are,
    /// so the read-only panel checkbox shows a dash for a partial selection instead of lying.
    /// </summary>
    public bool? IsSelectionChecked
    {
        get
        {
            if (Rows.Count == 0)
            {
                return false;
            }

            var selected = 0;

            foreach (var row in Rows)
            {
                if (row.IsSelected)
                {
                    selected++;
                }
            }

            return selected == 0 ? false : selected == Rows.Count ? true : null;
        }
    }

    /// <summary>The panel checkbox state in words for a screen reader.</summary>
    public string SelectionStateDescription =>
        IsSelectionChecked switch
        {
            true => "All rows selected",
            null => "Some rows selected",
            _ => "No rows selected",
        };

    /// <summary>Whether this sequence's panel is open.</summary>
    [ObservableProperty]
    public partial bool IsExpanded { get; set; }

    /// <summary>Stops following the rows when the list is rebuilt.</summary>
    public void Detach()
    {
        foreach (var row in Rows)
        {
            row.PropertyChanged -= OnRowPropertyChanged;
        }
    }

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

    private void OnRowPropertyChanged(object? sender, PropertyChangedEventArgs args)
    {
        _ = sender;

        if (args.PropertyName == nameof(Model_PrintSavedLabelRowViewModel.IsSelected))
        {
            OnPropertyChanged(nameof(IsSelectionChecked));
            OnPropertyChanged(nameof(SelectionStateDescription));
        }
    }
}
