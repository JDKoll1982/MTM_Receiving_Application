namespace MTM_Receiving_Application.Module_Shared.Models.Printing;

/// <summary>
/// The compact job summary shown before a job is sent: count, printer, Favorite Setting and what that
/// favorite configures, rendered as one line.
/// </summary>
public sealed class Model_PrintJobSummary
{
    /// <summary>The count of pages or labels in the job.</summary>
    public int Count { get; set; }

    /// <summary>The printer the job is going to.</summary>
    public string PrinterName { get; set; } = string.Empty;

    /// <summary>The printer Favorite Setting the job uses.</summary>
    public string FavoriteSettingName { get; set; } =
        Model_PrinterFavoriteSetting.DefaultSettingName;

    /// <summary>The favorite's description, such as its tray, paper type and orientation.</summary>
    public string FavoriteSummary { get; set; } = string.Empty;
}