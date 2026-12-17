using System;
using System.Collections.Generic;
using System.Linq;

namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// One 6 x 4 die location label: a die location and the one to four part/die entries printed on it.
/// The same object feeds the label template, the print preview and the page's table.
/// </summary>
public sealed class Model_DieLocationLabel
{
    /// <summary>Creates a die location label.</summary>
    /// <param name="location">The canonical die location.</param>
    /// <param name="dies">The one to four part/die entries printed on the label.</param>
    public Model_DieLocationLabel(string location, IReadOnlyList<Model_DieLocationEntry> dies)
    {
        Location = location ?? string.Empty;
        Dies = dies ?? Array.Empty<Model_DieLocationEntry>();
    }

    /// <summary>The canonical die location printed in the bottom band.</summary>
    public string Location { get; }

    /// <summary>The one to four part/die entries printed on the label.</summary>
    public IReadOnlyList<Model_DieLocationEntry> Dies { get; }

    /// <summary>How many dies this label carries, from one to four.</summary>
    public int DieCount => Dies.Count;

    /// <summary>True when the label uses the single-die layout.</summary>
    public bool IsSingleDie => DieCount == 1;

    /// <summary>The number of dies as words, for the table and the preview caption.</summary>
    public string DieCountText => DieCount == 1 ? "1 die" : $"{DieCount} dies";

    /// <summary>The part/die pairs in one line for the table's Dies column.</summary>
    public string DiesSummary =>
        string.Join(", ", Dies.Select(static die => $"{die.PartNumber} · {die.DieNumber}"));

    /// <summary>The word the table's Status column shows.</summary>
    public string StatusText => "Ready";

    /// <summary>True when the row is ready to print.</summary>
    public bool IsReady => DieCount > 0;
}
