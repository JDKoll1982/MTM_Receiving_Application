using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_ShipRec_Tools.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Non-Inventoried Book modal's view model.</summary>
public partial class ViewModel_LabelPrinting_NonInventoriedBookDialog : ObservableObject
{
    private const string AllTypesFilter = "All Types";

    private readonly IReadOnlyList<Model_Tool_DunnageBook_TypeGroup> _groups;

    /// <summary>Creates the modal view model from the loaded part groups.</summary>
    /// <param name="groups">The part groups with their entries.</param>
    public ViewModel_LabelPrinting_NonInventoriedBookDialog(
        IReadOnlyList<Model_Tool_DunnageBook_TypeGroup>? groups = null
    )
    {
        _groups = groups ?? (Model_Tool_DunnageBook_TypeGroup[])[];
        TypeFilterOptions = new ObservableCollection<string>(
            new[] { AllTypesFilter }.Concat(
                _groups
                    .Select(group => group.TypeName)
                    .Where(name => string.IsNullOrWhiteSpace(name) is false)
                    .Distinct(StringComparer.OrdinalIgnoreCase)
                    .OrderBy(name => name, StringComparer.OrdinalIgnoreCase)
            )
        );
        SelectedTypeFilter = AllTypesFilter;
        CoverTitle = Model_Tool_DunnageBook_Config.DefaultCoverTitle;
        IncludeCoverPage = true;
        IncludeTableOfContents = true;
        ApplyFilters();
    }

    /// <summary>Cover title shown on the generated book.</summary>
    [ObservableProperty]
    public partial string CoverTitle { get; set; }

    /// <summary>True to include a cover page.</summary>
    [ObservableProperty]
    public partial bool IncludeCoverPage { get; set; }

    /// <summary>True to include a table of contents.</summary>
    [ObservableProperty]
    public partial bool IncludeTableOfContents { get; set; }

    /// <summary>The chosen type filter.</summary>
    [ObservableProperty]
    public partial string SelectedTypeFilter { get; set; }

    /// <summary>Search text matched against part numbers.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The type filter choices.</summary>
    [ObservableProperty]
    public partial ObservableCollection<string> TypeFilterOptions { get; set; }

    /// <summary>The entries shown after the type and search filters.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_Tool_DunnageBook_Entry> VisibleEntries { get; set; } =
        [];

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    partial void OnSelectedTypeFilterChanged(string value) => ApplyFilters();

    partial void OnSearchTextChanged(string value) => ApplyFilters();

    /// <summary>Builds the input record passed to the document service.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_BookInput BuildInput() =>
        new(
            CoverTitle,
            IncludeCoverPage,
            IncludeTableOfContents,
            SelectedTypeFilter,
            SearchText,
            _groups
                .SelectMany(group => group.Entries)
                .Where(entry => entry.IsSelected)
                .Select(entry => entry.PartId)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList()
        );

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateNonInventoriedBook(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }

    private void ApplyFilters()
    {
        var typeFilterActive =
            string.IsNullOrWhiteSpace(SelectedTypeFilter) is false
            && string.Equals(SelectedTypeFilter, AllTypesFilter, StringComparison.OrdinalIgnoreCase)
                is false;
        var searchText = SearchText?.Trim() ?? string.Empty;

        var visible = _groups
            .SelectMany(group => group.Entries)
            .Where(entry =>
                (
                    typeFilterActive is false
                    || string.Equals(
                        entry.TypeName,
                        SelectedTypeFilter,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
                && (
                    searchText.Length == 0
                    || entry.PartId.Contains(searchText, StringComparison.OrdinalIgnoreCase)
                )
            )
            .ToList();

        VisibleEntries = new ObservableCollection<Model_Tool_DunnageBook_Entry>(visible);
    }
}
