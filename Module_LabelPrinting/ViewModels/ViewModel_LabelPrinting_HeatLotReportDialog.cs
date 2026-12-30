using System;
using System.Collections.Generic;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Heat / Lot Management Report modal's view model.</summary>
public partial class ViewModel_LabelPrinting_HeatLotReportDialog : ObservableObject
{
    private const int DefaultDateRangeMonths = 3;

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

        var today = DateTime.Today;
        FromDate = new DateTimeOffset(today.AddMonths(-DefaultDateRangeMonths));
        ToDate = new DateTimeOffset(today);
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

    /// <summary>First date to include in the report; defaults to three months ago.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeText))]
    public partial DateTimeOffset? FromDate { get; set; }

    /// <summary>Last date to include in the report; defaults to today.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeText))]
    public partial DateTimeOffset? ToDate { get; set; }

    /// <summary>
    /// The chosen range as it is written on the button that opens the shared date flyout.
    /// </summary>
    public string DateRangeText =>
        (FromDate, ToDate) switch
        {
            ({ } from, { } to) => $"{FormatDay(from)} - {FormatDay(to)}",
            ({ } from, null) => $"From {FormatDay(from)}",
            (null, { } to) => $"To {FormatDay(to)}",
            _ => "Any date",
        };

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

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
            FromDate,
            ToDate
        );
    }

    private static string FormatDay(DateTimeOffset value) =>
        value.Date.ToString("MM/dd/yyyy", CultureInfo.InvariantCulture);

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateHeatLotReport(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
