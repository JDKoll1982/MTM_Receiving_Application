using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>
/// One lot in the lot code card window: the card it prints, and how many sheets of it the operator asked
/// for.
/// </summary>
/// <remarks>
/// A sheet holds eight cards of the same lot, so the number the operator sets is sheets rather than cards.
/// The count is held here rather than in the view model so a list bound to these rows needs no index to
/// find the row an edit belongs to.
/// </remarks>
public partial class Model_ReceivingLotCodeCardRow : ObservableObject
{
    /// <summary>The least a lot can print: a lot that needs cards needs at least one sheet of them.</summary>
    public const int MinimumSheets = 1;

    /// <summary>The most a single lot can print, so one slip cannot empty the paper tray.</summary>
    public const int MaximumSheets = 20;

    /// <summary>Creates the row for one lot's card.</summary>
    /// <param name="card">The card the lot prints.</param>
    public Model_ReceivingLotCodeCardRow(Model_LotCodeCardContent card)
    {
        Card = card;
    }

    /// <summary>The card this lot prints, repeated once per sheet.</summary>
    public Model_LotCodeCardContent Card { get; }

    /// <summary>The lot number, which is what the row is grouped and printed by.</summary>
    public string LotNumber => Card.LotNumber;

    /// <summary>The part number, or the parts the lot covers, printed across the top of each card.</summary>
    public string PartId => Card.PartId;

    /// <summary>The marking in words, such as "Blue Circle", or what is missing when the lot has none yet.</summary>
    public string MarkingText => Card.HasLotMark ? Card.LotMarkCaption : "no marking recorded yet";

    /// <summary>
    /// How many sheets of this lot's card to print, held between one and twenty. A double because that is
    /// what a <c>NumberBox</c> hands back, and an empty box arrives as NaN rather than as a number.
    /// </summary>
    [ObservableProperty]
    public partial double Sheets { get; set; } = MinimumSheets;

    partial void OnSheetsChanged(double value)
    {
        if (double.IsNaN(value))
        {
            Sheets = MinimumSheets;
            return;
        }

        var held = System.Math.Clamp(value, MinimumSheets, MaximumSheets);

        if (System.Math.Abs(held - value) > double.Epsilon)
        {
            Sheets = held;
        }
    }

    /// <summary>The sheet count as whole sheets, which is what actually prints.</summary>
    public int WholeSheets => (int)System.Math.Round(Sheets);
}
