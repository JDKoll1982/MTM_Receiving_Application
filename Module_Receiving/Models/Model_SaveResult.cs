using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Receiving.Models;
public class Model_SaveResult
{
    public bool Success { get; set; }
    public int LoadsSaved { get; set; }
    public bool LabelQueueSuccess { get; set; }
    public bool ArchiveQueueSuccess { get; set; }
    public bool DatabaseSuccess { get; set; }
    public string? LabelQueuePath { get; set; }
    public string? ArchiveQueuePath { get; set; }
    public List<string> Errors { get; set; } = new();
    public List<string> Warnings { get; set; } = new();

    // Legacy property support if needed, or just remove if unused
    public string ErrorMessage { get; set; } = string.Empty;
    public int RecordsSaved
    {
        get => LoadsSaved;
        set => LoadsSaved = value;
    }
    public bool IsSuccess
    {
        get => Success;
        set => Success = value;
    }
    public Model_LabelDataSaveResult? LabelDataSaveResult { get; set; }

    /// <summary>The per-load receipt save outcome, or null when the save did not reach the queue.</summary>
    public Model_ReceivingReceiptSaveResult? ReceiptSaveResult { get; set; }

    public bool LabelDataSuccess => LabelQueueSuccess;
    public string LabelDataErrorMessage { get; set; } = string.Empty;
    public string DatabaseErrorMessage { get; set; } = string.Empty;

    public bool IsFullSuccess => LabelQueueSuccess && ArchiveQueueSuccess && DatabaseSuccess;
    public bool IsPartialSuccess => (LabelQueueSuccess || DatabaseSuccess) && !IsFullSuccess;
}
