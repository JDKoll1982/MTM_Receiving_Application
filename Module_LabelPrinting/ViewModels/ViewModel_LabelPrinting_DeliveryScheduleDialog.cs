using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Delivery Schedule modal's view model, matching the full tool's filter set.</summary>
public partial class ViewModel_LabelPrinting_DeliveryScheduleDialog : ObservableObject
{
    /// <summary>Creates the modal view model with the tool's default filters.</summary>
    public ViewModel_LabelPrinting_DeliveryScheduleDialog()
    {
        FromDate = DateTimeOffset.Now.Date.AddDays(-7);
        ToDate = DateTimeOffset.Now.Date;
        ScopeParts = true;
        ScopeCoils = true;
        ScopeFlat = true;
        ScopeOutside = true;
        ScopeUninventoried = true;
        ShowOpen = true;
        ShowClosed = true;
        ShowOnTime = true;
        ShowLate = true;
        NearFillPctText = "90";
    }

    /// <summary>First date to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset FromDate { get; set; }

    /// <summary>Last date to include.</summary>
    [ObservableProperty]
    public partial DateTimeOffset ToDate { get; set; }

    /// <summary>Part search text.</summary>
    [ObservableProperty]
    public partial string PartSearch { get; set; } = string.Empty;

    /// <summary>PO search text.</summary>
    [ObservableProperty]
    public partial string PoSearch { get; set; } = string.Empty;

    /// <summary>Supplier search text.</summary>
    [ObservableProperty]
    public partial string SupplierSearch { get; set; } = string.Empty;

    /// <summary>Carrier search text.</summary>
    [ObservableProperty]
    public partial string CarrierSearch { get; set; } = string.Empty;

    /// <summary>Quick-search text across PO, part, supplier, and carrier.</summary>
    [ObservableProperty]
    public partial string QuickSearch { get; set; } = string.Empty;

    /// <summary>True to apply every non-empty per-field search term together.</summary>
    [ObservableProperty]
    public partial bool SearchAll { get; set; }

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

    /// <summary>True to show only partial lines below the threshold.</summary>
    [ObservableProperty]
    public partial bool ShowNearFilled { get; set; }

    /// <summary>Near-filled percentage text, 1-99.</summary>
    [ObservableProperty]
    public partial string NearFillPctText { get; set; }

    /// <summary>State: open.</summary>
    [ObservableProperty]
    public partial bool ShowOpen { get; set; }

    /// <summary>State: closed.</summary>
    [ObservableProperty]
    public partial bool ShowClosed { get; set; }

    /// <summary>State: on time.</summary>
    [ObservableProperty]
    public partial bool ShowOnTime { get; set; }

    /// <summary>State: late.</summary>
    [ObservableProperty]
    public partial bool ShowLate { get; set; }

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
    public Model_PrintLabels_DeliveryScheduleInput BuildInput() =>
        new(
            FromDate,
            ToDate,
            PartSearch,
            PoSearch,
            SupplierSearch,
            CarrierSearch,
            QuickSearch,
            SearchAll,
            ScopeParts,
            ScopeCoils,
            ScopeFlat,
            ScopeOutside,
            ScopeUninventoried,
            ShowNearFilled,
            NearFillPctText,
            ShowOpen,
            ShowClosed,
            ShowOnTime,
            ShowLate
        );

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateDeliverySchedule(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
