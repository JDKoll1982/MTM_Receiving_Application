using System;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Stock &amp; Supply Transaction Sheet modal's view model.</summary>
public partial class ViewModel_LabelPrinting_TransactionSheetDialog : ObservableObject
{
    /// <summary>Creates the modal view model with today's receipt dates.</summary>
    public ViewModel_LabelPrinting_TransactionSheetDialog()
    {
        ReceiptStart = DateTimeOffset.Now.Date;
        ReceiptEnd = DateTimeOffset.Now.Date;
    }

    /// <summary>The range start location.</summary>
    [ObservableProperty]
    public partial string RangeStart { get; set; } = string.Empty;

    /// <summary>The range stop location.</summary>
    [ObservableProperty]
    public partial string RangeStop { get; set; } = string.Empty;

    /// <summary>The first receipt date.</summary>
    [ObservableProperty]
    public partial DateTimeOffset ReceiptStart { get; set; }

    /// <summary>The last receipt date.</summary>
    [ObservableProperty]
    public partial DateTimeOffset ReceiptEnd { get; set; }

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>Sets the receipt start date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetReceiptStart(DateTimeOffset value) => ReceiptStart = value;

    /// <summary>Sets the receipt end date from the date picker.</summary>
    /// <param name="value">The picked date.</param>
    public void SetReceiptEnd(DateTimeOffset value) => ReceiptEnd = value;

    /// <summary>Builds the input record passed to the document service.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_TransactionSheetInput BuildInput() =>
        new(RangeStart, RangeStop, ReceiptStart, ReceiptEnd);

    /// <summary>Validates the inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateTransactionSheet(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }
}
