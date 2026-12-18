using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Receiving Analytics modal's view model.</summary>
public partial class ViewModel_LabelPrinting_ReceivingAnalyticsDialog : ObservableObject
{
    /// <summary>Creates the modal view model with the tool's default dates and scopes.</summary>
    public ViewModel_LabelPrinting_ReceivingAnalyticsDialog()
    {
        FromDate = DateTimeOffset.Now.Date.AddYears(-1);
        ToDate = DateTimeOffset.Now.Date.AddMonths(6);
        ScopeParts = true;
        ScopeCoils = true;
        ScopeFlat = true;
        ScopeOutside = true;
        ScopeUninventoried = true;
    }

    /// <summary>History or Incoming.</summary>
    public IReadOnlyList<string> ViewModeOptions { get; } = (string[])["History", "Incoming"];

    /// <summary>Day, Week, or Month.</summary>
    public IReadOnlyList<string> PeriodOptions { get; } = (string[])["Day", "Week", "Month"];

    /// <summary>First date to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset FromDate { get; set; }

    /// <summary>Last date to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset ToDate { get; set; }

    /// <summary>0 = History, 1 = Incoming.</summary>
    [ObservableProperty]
    public partial int SelectedViewModeIndex { get; set; }

    /// <summary>0 = Day, 1 = Week, 2 = Month.</summary>
    [ObservableProperty]
    public partial int SelectedPeriodIndex { get; set; }

    /// <summary>Scope: parts.</summary>
    [ObservableProperty]
    public partial bool ScopeParts { get; set; }

    /// <summary>Scope: coils.</summary>
    [ObservableProperty]
    public partial bool ScopeCoils { get; set; }

    /// <summary>Scope: flat.</summary>
    [ObservableProperty]
    public partial bool ScopeFlat { get; set; }

    /// <summary>Scope: outside service.</summary>
    [ObservableProperty]
    public partial bool ScopeOutside { get; set; }

    /// <summary>Scope: uninventoried.</summary>
    [ObservableProperty]
    public partial bool ScopeUninventoried { get; set; }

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
    public Model_PrintLabels_ReceivingAnalyticsInput BuildInput()
    {
        var period = PeriodOptions[Math.Clamp(SelectedPeriodIndex, 0, PeriodOptions.Count - 1)];

        return new Model_PrintLabels_ReceivingAnalyticsInput(
            FromDate,
            ToDate,
            SelectedViewModeIndex == 1,
            period,
            ScopeParts,
            ScopeCoils,
            ScopeFlat,
            ScopeOutside,
            ScopeUninventoried
        );
    }

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateReceivingAnalytics(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
