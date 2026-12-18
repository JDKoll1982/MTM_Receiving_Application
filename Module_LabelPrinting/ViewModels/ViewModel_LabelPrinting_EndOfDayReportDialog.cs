using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The End of Day Report modal's view model: dates, areas, and validation.</summary>
public partial class ViewModel_LabelPrinting_EndOfDayReportDialog : ObservableObject
{
    /// <summary>Creates the modal view model with the default date range and all areas ticked.</summary>
    public ViewModel_LabelPrinting_EndOfDayReportDialog()
    {
        StartDate = DateTimeOffset.Now.Date.AddDays(-7);
        EndDate = DateTimeOffset.Now.Date;
        IncludeReceiving = true;
        IncludeDunnage = true;
        IncludeVolvo = true;
    }

    /// <summary>First day to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset StartDate { get; set; }

    /// <summary>Last day to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset EndDate { get; set; }

    /// <summary>True to include the Receiving area.</summary>
    [ObservableProperty]
    public partial bool IncludeReceiving { get; set; }

    /// <summary>True to include the Non-Inventoried Labels area.</summary>
    [ObservableProperty]
    public partial bool IncludeDunnage { get; set; }

    /// <summary>True to include the Volvo area.</summary>
    [ObservableProperty]
    public partial bool IncludeVolvo { get; set; }

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>Sets the start date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetStartDate(DateTimeOffset value) => StartDate = value;

    /// <summary>Sets the end date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetEndDate(DateTimeOffset value) => EndDate = value;

    /// <summary>Builds the input record passed to the document service.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_EndOfDayReportInput BuildInput() =>
        new(StartDate, EndDate, IncludeReceiving, IncludeDunnage, IncludeVolvo);

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateEndOfDay(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
