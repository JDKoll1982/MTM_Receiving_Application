using System;
using System.Globalization;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_Dunnage.Models;

/// <summary>
/// One line the mini part label window can print: a queued or archived non-inventoried load, with the
/// number of cut labels its quantity makes and the sheets those labels fill.
/// </summary>
public partial class Model_DunnageMiniPartLabelRow : ObservableObject
{
    /// <summary>Wraps one load so it can be listed, searched and ticked.</summary>
    /// <param name="load">The load the row describes.</param>
    /// <exception cref="ArgumentNullException">The load is missing.</exception>
    public Model_DunnageMiniPartLabelRow(Model_DunnageLoad load)
    {
        ArgumentNullException.ThrowIfNull(load);

        Load = load;
        PartId = load.PartId?.Trim() ?? string.Empty;
        TypeName = string.IsNullOrWhiteSpace(load.TypeName)
            ? load.DunnageType?.Trim() ?? string.Empty
            : load.TypeName.Trim();
        Quantity = load.Quantity;
        CutLabels = Model_MiniPartLabelContent.CountCutLabels(load.Quantity);
        Sheets = (CutLabels + Model_MiniPartLabelContent.CutLabelsPerSheet - 1)
            / Model_MiniPartLabelContent.CutLabelsPerSheet;
        ReceivedDate = load.ReceivedDate;
        Location = load.Location?.Trim() ?? string.Empty;
        PoNumber = load.PoNumber?.Trim() ?? string.Empty;
        LabelNumber = load.LabelNumber?.Trim() ?? string.Empty;
        OperatorText = string.IsNullOrWhiteSpace(load.CreatedBy)
            ? (load.EmployeeNumber ?? 0).ToString(CultureInfo.InvariantCulture)
            : load.CreatedBy.Trim();
    }

    /// <summary>The load the row describes.</summary>
    public Model_DunnageLoad Load { get; }

    /// <summary>The part id printed on every cut label the row produces.</summary>
    public string PartId { get; }

    /// <summary>The load's dunnage type, which the search box matches.</summary>
    public string TypeName { get; }

    /// <summary>The load's quantity as stored.</summary>
    public decimal Quantity { get; }

    /// <summary>How many cut labels the row's quantity makes.</summary>
    public int CutLabels { get; }

    /// <summary>How many 6 x 4 sheets the row's cut labels fill when printed alone.</summary>
    public int Sheets { get; }

    /// <summary>How many cut labels the row prints, as text.</summary>
    public string QuantityText => CutLabels.ToString(CultureInfo.InvariantCulture);

    /// <summary>How many sheets the row fills when printed alone, as text.</summary>
    public string SheetsText => Sheets.ToString(CultureInfo.InvariantCulture);

    /// <summary>When the load was received.</summary>
    public DateTime ReceivedDate { get; }

    /// <summary>The load's received date as the table shows it.</summary>
    public string ReceivedDateText =>
        ReceivedDate == default
            ? string.Empty
            : ReceivedDate.ToString("M/d/yyyy", CultureInfo.InvariantCulture);

    /// <summary>The location the load sits in.</summary>
    public string Location { get; }

    /// <summary>The purchase order the load came in on.</summary>
    public string PoNumber { get; }

    /// <summary>The label number the load was given.</summary>
    public string LabelNumber { get; }

    /// <summary>The operator who saved the load.</summary>
    public string OperatorText { get; }

    /// <summary>Whether this line prints.</summary>
    [ObservableProperty]
    public partial bool IsSelected { get; set; } = true;
}
