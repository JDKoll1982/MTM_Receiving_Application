using System.Collections.Generic;

namespace MTM_Receiving_Application.Module_Reprint.Settings;

/// <summary>
/// Settings keys used by the Reprint Labels pages. The Search By column choice for each module
/// is persisted per user in <c>settings_personal</c> via the settings-core facade.
/// </summary>
public static class ReprintSettingsKeys
{
    public const string Category = "Reprint";

    public static class UserPreferences
    {
        public const string ReceivingSearchBy = "UserPreferences.ReceivingSearchBy";
        public const string DunnageSearchBy = "UserPreferences.DunnageSearchBy";
        public const string VolvoSearchBy = "UserPreferences.VolvoSearchBy";
        public const string ReceivingColumns = "UserPreferences.ReceivingColumns";
        public const string DunnageColumns = "UserPreferences.DunnageColumns";
        public const string VolvoColumns = "UserPreferences.VolvoColumns";
    }

    /// <summary>
    /// Operator-facing text for the batch handoff, the recency presets and the queue summary.
    /// </summary>
    public static class UiText
    {
        public const string CurrentBatch = "Reprint.UiText.CurrentBatch";
        public const string BatchBannerId = "Reprint.UiText.BatchBannerId";
        public const string BatchBannerDetail = "Reprint.UiText.BatchBannerDetail";
        public const string BatchBannerReconciliation = "Reprint.UiText.BatchBannerReconciliation";
        public const string ClearBatchFilter = "Reprint.UiText.ClearBatchFilter";
        public const string RecentlyModified24h = "Reprint.UiText.RecentlyModified24h";
        public const string RecentlyModified7d = "Reprint.UiText.RecentlyModified7d";
        public const string PrintBatch = "Reprint.UiText.PrintBatch";
        public const string QueueAnyway = "Reprint.UiText.QueueAnyway";
        public const string SummaryQueued = "Reprint.UiText.Summary.Queued";
        public const string SummaryAlreadyQueued = "Reprint.UiText.Summary.AlreadyQueued";
        public const string SummaryFailed = "Reprint.UiText.Summary.Failed";
        public const string RetryFailed = "Reprint.UiText.RetryFailed";
        public const string ConfirmationTitle = "Reprint.UiText.ConfirmationTitle";
        public const string ConfirmationQueueCount = "Reprint.UiText.Confirmation.QueueCount";
        public const string ConfirmationTransfer = "Reprint.UiText.Confirmation.Transfer";
        public const string ConfirmationLocations = "Reprint.UiText.Confirmation.Locations";
        public const string ConfirmationSelectedTotal = "Reprint.UiText.Confirmation.SelectedTotal";
        public const string ConfirmationExpectedTotal = "Reprint.UiText.Confirmation.ExpectedTotal";
        public const string ConfirmationVariance = "Reprint.UiText.Confirmation.Variance";
        public const string ConfirmationDoesNotBalance = "Reprint.UiText.Confirmation.DoesNotBalance";
        public const string ConfirmationQueueLabels = "Reprint.UiText.Confirmation.QueueLabels";
        public const string ConfirmationCancel = "Reprint.UiText.Confirmation.Cancel";
        public const string SummaryTitle = "Reprint.UiText.Summary.Title";
        public const string SummaryDialogQueued = "Reprint.UiText.Summary.DialogQueued";
        public const string SummaryDialogAlreadyQueued = "Reprint.UiText.Summary.DialogAlreadyQueued";
        public const string SummaryDialogFailed = "Reprint.UiText.Summary.DialogFailed";
        public const string SummaryModeSelection = "Reprint.UiText.Summary.ModeSelection";
        public const string SummaryStartOver = "Reprint.UiText.Summary.StartOver";
        public const string SummaryClose = "Reprint.UiText.Summary.Close";
        public const string QueuedDetail = "Reprint.UiText.QueuedDetail";
        public const string QueuedDetailInThisBatch = "Reprint.UiText.QueuedDetail.ThisBatch";
        public const string QueuedDetailInEarlierRun = "Reprint.UiText.QueuedDetail.EarlierRun";
        public const string QueuedUnknown = "Reprint.UiText.QueuedUnknown";
        public const string Queueing = "Reprint.UiText.Queueing";
        public const string LabelViewNotConfigured = "Reprint.UiText.LabelViewNotConfigured";
        public const string LabelFileNotConfigured = "Reprint.UiText.LabelFileNotConfigured";
        public const string LabelOpenFailed = "Reprint.UiText.LabelOpenFailed";
        public const string ColumnLocation = "Reprint.UiText.Column.Location";
        public const string ColumnHeatLot = "Reprint.UiText.Column.HeatLot";
        public const string DoesNotBalance = "Reprint.UiText.DoesNotBalance";
        public const string NoHistoryRowYet = "Reprint.UiText.NoHistoryRowYet";
        public const string BatchFilterActive = "Reprint.UiText.BatchFilterActive";
    }

    /// <summary>
    /// Default text for <see cref="UiText"/>, used when the setting is absent or unreadable so a
    /// missing row never leaves a caption blank.
    /// </summary>
    public static IReadOnlyDictionary<string, string> StringDefaults { get; } =
        new Dictionary<string, string>
        {
            [UiText.CurrentBatch] = "Current batch ({0})",
            [UiText.BatchBannerId] = "Batch {0}",
            [UiText.BatchBannerDetail] = "{0} \u2192 {1} \u00b7 {2} \u00b7 {3} skids",
            [UiText.BatchBannerReconciliation] =
                "Selected {0} \u00b7 Expected {1} \u00b7 Variance {2}",
            [UiText.ClearBatchFilter] = "Clear batch filter",
            [UiText.RecentlyModified24h] = "Recently modified \u00b7 24h",
            [UiText.RecentlyModified7d] = "Recently modified \u00b7 7d",
            [UiText.PrintBatch] = "Print Batch ({0})",
            [UiText.QueueAnyway] = "Queue anyway",
            [UiText.SummaryQueued] = "{0} queued",
            [UiText.SummaryAlreadyQueued] = "{0} already queued",
            [UiText.SummaryFailed] = "{0} failed",
            [UiText.RetryFailed] = "Retry failed rows",
            [UiText.ConfirmationTitle] = "Queue {0} labels?",
            [UiText.ConfirmationQueueCount] = "{0} label(s) will be queued.",
            [UiText.ConfirmationTransfer] = "{0} \u2192 {1}",
            [UiText.ConfirmationLocations] = "Locations: {0}",
            [UiText.ConfirmationSelectedTotal] = "Selected total: {0}",
            [UiText.ConfirmationExpectedTotal] = "Expected total: {0}",
            [UiText.ConfirmationVariance] = "Variance: {0}",
            [UiText.ConfirmationDoesNotBalance] = "This batch does not balance.",
            [UiText.ConfirmationQueueLabels] = "Queue labels",
            [UiText.ConfirmationCancel] = "Cancel",
            [UiText.SummaryTitle] = "Reprint Summary",
            [UiText.SummaryDialogQueued] = "{0} label(s) queued for reprint.",
            [UiText.SummaryDialogAlreadyQueued] = "{0} already queued.",
            [UiText.SummaryDialogFailed] = "{0} failed.",
            [UiText.SummaryModeSelection] = "Mode Selection",
            [UiText.SummaryStartOver] = "Start Over",
            [UiText.SummaryClose] = "Close",
            [UiText.QueuedDetail] = "Queued by {0} on {1}",
            [UiText.QueuedDetailInThisBatch] = "Queued by {0} on {1} \u00b7 this batch",
            [UiText.QueuedDetailInEarlierRun] = "Queued by {0} on {1} \u00b7 earlier run",
            [UiText.QueuedUnknown] = "unknown",
            [UiText.Queueing] = "Queueing {0} label(s)\u2026",
            [UiText.LabelViewNotConfigured] =
                "The labels were queued, but LabelView is not configured. Open the LabelView settings to choose it.",
            [UiText.LabelFileNotConfigured] =
                "The labels were queued, but the receiving label file is missing. Open the LabelView settings to choose it.",
            [UiText.LabelOpenFailed] = "The labels were queued, but the label could not be opened.",
            [UiText.ColumnLocation] = "Location",
            [UiText.ColumnHeatLot] = "Heat / Lot",
            [UiText.DoesNotBalance] = "does not balance",
            [UiText.NoHistoryRowYet] =
                "This batch has no history row yet. Showing the rows written in the last 24 hours.",
            [UiText.BatchFilterActive] = "Showing the current batch",
        };
}
