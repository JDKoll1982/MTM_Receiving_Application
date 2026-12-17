namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

/// <summary>
/// One printable part/die pair returned by the Infor Visual die location range query, with the die's
/// validated warehouse location.
/// </summary>
public class Model_InforVisualDieLocationRow
{
    public string PartNumber { get; set; } = string.Empty;

    public string DieNumber { get; set; } = string.Empty;

    public string DieLocation { get; set; } = string.Empty;

    public string DieDescription { get; set; } = string.Empty;
}
