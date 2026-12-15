namespace MTM_Receiving_Application.Module_LabelPrinting.Models;

/// <summary>
/// The layout a blank label prints on when the system is down.
/// </summary>
public enum Enum_BlankLabelType
{
    Receiving = 0,
    ReceivingMini = 1,
    Master = 2,
    Dunnage = 3,
    DunnageMini = 4,
    Volvo = 5,
}
