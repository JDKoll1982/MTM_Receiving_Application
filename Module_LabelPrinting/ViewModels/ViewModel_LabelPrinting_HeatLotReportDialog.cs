using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Heat / Lot Management Report modal's view model.</summary>
public partial class ViewModel_LabelPrinting_HeatLotReportDialog : ObservableObject
{
    /// <summary>Creates the modal view model with the enabled part choices.</summary>
    /// <param name="partOptions">The enabled part numbers, or empty when none loaded.</param>
    public ViewModel_LabelPrinting_HeatLotReportDialog(IReadOnlyList<string>? partOptions = null)
    {
        var options = new List<string> { AllPartsLabel };
        if (partOptions is not null)
        {
            options.AddRange(partOptions);
        }

        PartOptions = options;
        SelectedPartOption = AllPartsLabel;
    }

    /// <summary>The picker option that means every enabled part.</summary>
    public const string AllPartsLabel = "All enabled parts";

    /// <summary>The part picker choices, with "All enabled parts" first.</summary>
    public IReadOnlyList<string> PartOptions { get; }

    /// <summary>Optional search text matched against lot and part numbers.</summary>
    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    /// <summary>The chosen part, or "All enabled parts".</summary>
    [ObservableProperty]
    public partial string SelectedPartOption { get; set; }

    /// <summary>True to limit the report by the From/To dates.</summary>
    [ObservableProperty]
    public partial bool UseDateRange { get; set; }

    /// <summary>First date to include when the date range is on.</summary>
    [ObservableProperty]
    public partial DateTimeOffset FromDate { get; set; } = DateTimeOffset.Now.Date.AddDays(-30);

    /// <summary>Last date to include when the date range is on.</summary>
    [ObservableProperty]
    public partial DateTimeOffset ToDate { get; set; } = DateTimeOffset.Now.Date;

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>Sets the from date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetFromDate(DateTimeOffset value) => FromDate = value;

    /// <summary>Sets the to date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetToDate(DateTimeOffset value) => ToDate = value;

    /// <summary>Builds the input record passed to the document service.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_HeatLotInput BuildInput()
    {
        var partId =
            string.IsNullOrWhiteSpace(SelectedPartOption)
            || string.Equals(SelectedPartOption, AllPartsLabel, StringComparison.Ordinal)
                ? null
                : SelectedPartOption;

        return new Model_PrintLabels_HeatLotInput(
            SearchText,
            partId,
            UseDateRange ? FromDate : null,
            UseDateRange ? ToDate : null
        );
    }

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateHeatLotReport(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
