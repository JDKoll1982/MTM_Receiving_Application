using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// One selectable line of the print control: a saved label row and whether the operator ticked it.
/// </summary>
public partial class Model_PrintSavedLabelRowViewModel : ObservableObject
{
    /// <summary>Creates the line for one saved row.</summary>
    /// <param name="row">The row the line stands for.</param>
    public Model_PrintSavedLabelRowViewModel(Model_PrintSavedLabelRow row)
    {
        Row = row;
    }

    /// <summary>The row this line stands for.</summary>
    public Model_PrintSavedLabelRow Row { get; }

    /// <summary>The label or load number the row prints.</summary>
    public string LabelNumber => Row.LabelNumber;

    /// <summary>The part the row prints.</summary>
    public string PartId => Row.PartId;

    /// <summary>The vendor the row's purchase order names.</summary>
    public string VendorName => Row.VendorName;

    /// <summary>The quantity as the list shows it.</summary>
    public string QuantityText => Row.QuantityText;

    /// <summary>Where the load was put away.</summary>
    public string Location => Row.Location;

    /// <summary>The purchase order, when the row has one.</summary>
    public string PoNumber => Row.PoNumber;

    /// <summary>The heat or lot the row prints, when it has one.</summary>
    public string HeatLotNumber => Row.HeatLotNumber;

    /// <summary>The package summary the list shows, when the module supplied package data.</summary>
    public string PackageSummaryText => Row.PackageSummaryText;

    /// <summary>The day the row belongs to, as the list shows it.</summary>
    public string WorkDateText => Row.WorkDateText;

    /// <summary>The operator who saved the row.</summary>
    public string OperatorText => Row.OperatorEmployeeNumber.ToString(
        System.Globalization.CultureInfo.InvariantCulture
    );

    /// <summary>The operator who saved the row, which the current-user filter compares.</summary>
    public int OperatorEmployeeNumber => Row.OperatorEmployeeNumber;

    /// <summary>Whether the operator ticked this row for printing.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; }
}
