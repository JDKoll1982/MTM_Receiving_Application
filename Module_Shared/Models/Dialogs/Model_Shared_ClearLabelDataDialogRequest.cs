using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Shared.Models.Dialogs;

/// <summary>
/// Everything the shared Clear Label Data confirmation modal needs to render.
/// </summary>
public sealed class Model_Shared_ClearLabelDataDialogRequest
{
    public string Title { get; init; } = "Clear Label Data";

    public string Message { get; init; } = string.Empty;

    public string ScopeLabel { get; init; } = "Your rows only";

    public string ScopeDetail { get; init; } = string.Empty;

    public string ConfirmText { get; init; } = "Clear Label Data";

    public string CancelText { get; init; } = "Cancel";

    public string ItemsSummary { get; init; } = string.Empty;

    public string? Notice { get; init; }

    public bool IsDangerMode { get; init; }

    public IReadOnlyList<Model_Shared_ClearLabelDataDialogItem> Items { get; init; } =
        (Model_Shared_ClearLabelDataDialogItem[])[];

    public bool HasItems => Items.Count > 0;

    public bool HasNotice => !string.IsNullOrWhiteSpace(Notice);

    public string ResolvedItemsSummary =>
        !string.IsNullOrWhiteSpace(ItemsSummary)
            ? ItemsSummary
            : Items.Count == 1
                ? "1 row will be archived to history"
                : $"{Items.Count} rows will be archived to history";
}
