using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Stock &amp; Supply Report (Part Dossier) modal's view model.</summary>
public partial class ViewModel_LabelPrinting_PartDossierDialog : ObservableObject
{
    /// <summary>Creates the modal view model with location mode and the 30-day highlight window.</summary>
    public ViewModel_LabelPrinting_PartDossierDialog()
    {
        SelectedHighlightOption = "30";
    }

    /// <summary>The search mode choices.</summary>
    public IReadOnlyList<string> SearchModeOptions { get; } =
        (string[])["Location", "Part Number", "Location Range"];

    /// <summary>The highlight window choices.</summary>
    public IReadOnlyList<string> HighlightOptions { get; } =
        (string[])["30", "60", "90", "All"];

    /// <summary>0 = Location, 1 = Part, 2 = Location Range.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsSingleSearchMode))]
    [NotifyPropertyChangedFor(nameof(IsRangeMode))]
    public partial int SearchModeIndex { get; set; }

    /// <summary>The search term used in Location and Part mode.</summary>
    [ObservableProperty]
    public partial string SearchTerm { get; set; } = string.Empty;

    /// <summary>The start location for range mode.</summary>
    [ObservableProperty]
    public partial string RangeStart { get; set; } = string.Empty;

    /// <summary>The stop location for range mode.</summary>
    [ObservableProperty]
    public partial string RangeStop { get; set; } = string.Empty;

    /// <summary>The selected highlight window.</summary>
    [ObservableProperty]
    public partial string SelectedHighlightOption { get; set; }

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the single search box should be shown.</summary>
    public bool IsSingleSearchMode => SearchModeIndex != 2;

    /// <summary>True when the range start/stop boxes should be shown.</summary>
    public bool IsRangeMode => SearchModeIndex == 2;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>Builds the input record passed to the document service.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_PartDossierInput BuildInput() =>
        new(
            SearchModeIndex switch
            {
                1 => Enum_PrintLabels_PartDossierSearchMode.Part,
                2 => Enum_PrintLabels_PartDossierSearchMode.LocationRange,
                _ => Enum_PrintLabels_PartDossierSearchMode.Location,
            },
            SearchTerm,
            RangeStart,
            RangeStop,
            SelectedHighlightOption
        );

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidatePartDossier(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
