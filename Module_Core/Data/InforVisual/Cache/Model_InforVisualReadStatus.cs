namespace MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache;

/// <summary>
/// The reachability state of Infor Visual as established by the independent connectivity probe.
/// </summary>
public enum Model_InforVisualReadStatus
{
    Unknown = 0,
    Live = 1,
    Cached = 2,
}
