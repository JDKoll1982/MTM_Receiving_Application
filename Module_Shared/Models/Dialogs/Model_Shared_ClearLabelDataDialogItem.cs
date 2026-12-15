namespace MTM_Receiving_Application.Module_Shared.Models.Dialogs;

/// <summary>
/// One queued row shown in the Clear Label Data confirmation modal.
/// </summary>
public sealed class Model_Shared_ClearLabelDataDialogItem
{
    public string Title { get; init; } = string.Empty;

    public string Subtitle { get; init; } = string.Empty;

    public string Detail { get; init; } = string.Empty;

    public string Owner { get; init; } = string.Empty;
}
