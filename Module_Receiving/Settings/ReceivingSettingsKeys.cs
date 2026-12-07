namespace MTM_Receiving_Application.Module_Receiving.Settings;

/// <summary>
/// Central key definitions for all Module_Receiving settings and UI text.
/// </summary>
public static class ReceivingSettingsKeys
{
    public static class Labels
    {
        public const string ReceivingLabelPath = "Receiving.Labels.ReceivingLabelPath";
        public const string MiniReceivingLabelPath = "Receiving.Labels.MiniReceivingLabelPath";
        public const string MasterReceivingLabelPath = "Receiving.Labels.MasterReceivingLabelPath";
    }

    public static class UserLabels
    {
        public const string Category = "Receiving.UserLabels";
        public const string ReceivingLabelPath = "ReceivingLabelPath";
        public const string MiniReceivingLabelPath = "MiniReceivingLabelPath";
        public const string MasterLabelPath = "MasterLabelPath";
    }

    public static class UiText
    {
        public const string WorkflowHelp = "Receiving.UiText.Workflow.Help";
        public const string WorkflowBack = "Receiving.UiText.Workflow.Back";
        public const string WorkflowNext = "Receiving.UiText.Workflow.Next";
        public const string WorkflowResetLabelData = "Receiving.UiText.Workflow.ResetXls";

        public const string ShellGuided = "Receiving.UiText.Shell.Guided";
        public const string ShellManual = "Receiving.UiText.Shell.Manual";
        public const string ShellEdit = "Receiving.UiText.Shell.Edit";
        public const string ShellOverlay = "Receiving.UiText.Shell.Overlay";
        public const string ShellGuidedDefaultTooltip = "Receiving.UiText.Shell.GuidedDefaultTooltip";
        public const string ShellManualDefaultTooltip = "Receiving.UiText.Shell.ManualDefaultTooltip";
        public const string ShellEditDefaultTooltip = "Receiving.UiText.Shell.EditDefaultTooltip";
        public const string ShellDefault = "Receiving.UiText.Shell.Default";
        public const string ShellByReceiver = "Receiving.UiText.Shell.ByReceiver";
        public const string ShellByReceiverDefaultTooltip =
            "Receiving.UiText.Shell.ByReceiverDefaultTooltip";

        public const string CompletionSuccessTitle = "Receiving.UiText.Completion.SuccessTitle";
        public const string CompletionFailureTitle = "Receiving.UiText.Completion.FailureTitle";
        public const string CompletionLoadsSavedSuffix =
            "Receiving.UiText.Completion.LoadsSavedSuffix";
        public const string CompletionSaveDetailsTitle =
            "Receiving.UiText.Completion.SaveDetailsTitle";
        public const string CompletionLabelQueueLabel = "Receiving.UiText.Completion.LocalXlsLabel";
        public const string CompletionArchiveQueueLabel =
            "Receiving.UiText.Completion.NetworkXlsLabel";
        public const string CompletionLabelDataLabel = "Receiving.UiText.Completion.XlsFileLabel";
        public const string CompletionDatabaseLabel = "Receiving.UiText.Completion.DatabaseLabel";
        public const string CompletionSaved = "Receiving.UiText.Completion.Saved";
        public const string CompletionFailed = "Receiving.UiText.Completion.Failed";
        public const string CompletionStartNewEntry = "Receiving.UiText.Completion.StartNewEntry";

        public const string ManualEntryAddRow = "Receiving.UiText.ManualEntry.AddRow";
        public const string ManualEntryAddMultiple = "Receiving.UiText.ManualEntry.AddMultiple";
        public const string ManualEntryRemoveRow = "Receiving.UiText.ManualEntry.RemoveRow";
        public const string ManualEntryAutoFill = "Receiving.UiText.ManualEntry.AutoFill";
        public const string ManualEntrySaveAndFinish = "Receiving.UiText.ManualEntry.SaveAndFinish";

        public const string ManualEntryColumnLoadNumber =
            "Receiving.UiText.ManualEntry.Column.LoadNumber";
        public const string ManualEntryColumnPoNumber =
            "Receiving.UiText.ManualEntry.Column.PoNumber";
        public const string ManualEntryColumnPartId = "Receiving.UiText.ManualEntry.Column.PartId";
        public const string ManualEntryColumnWeightQty =
            "Receiving.UiText.ManualEntry.Column.WeightQty";
        public const string ManualEntryColumnHeatLot =
            "Receiving.UiText.ManualEntry.Column.HeatLot";
        public const string ManualEntryColumnPkgType =
            "Receiving.UiText.ManualEntry.Column.PkgType";
        public const string ManualEntryColumnPkgsPerLoad =
            "Receiving.UiText.ManualEntry.Column.PkgsPerLoad";
        public const string ManualEntryColumnWtPerPkg =
            "Receiving.UiText.ManualEntry.Column.WtPerPkg";

        public const string EditModeLoadDataFrom = "Receiving.UiText.EditMode.LoadDataFrom";
        public const string EditModeCurrentMemory = "Receiving.UiText.EditMode.CurrentMemory";
        public const string EditModeCurrentLabels = "Receiving.UiText.EditMode.CurrentLabels";
        public const string EditModeHistory = "Receiving.UiText.EditMode.History";
        public const string EditModeFilterDate = "Receiving.UiText.EditMode.FilterDate";
        public const string EditModeTo = "Receiving.UiText.EditMode.To";
        public const string EditModeLastWeek = "Receiving.UiText.EditMode.LastWeek";
        public const string EditModeToday = "Receiving.UiText.EditMode.Today";
        public const string EditModeThisWeek = "Receiving.UiText.EditMode.ThisWeek";
        public const string EditModeShowAll = "Receiving.UiText.EditMode.ShowAll";
        public const string EditModePage = "Receiving.UiText.EditMode.Page";
        public const string EditModeOf = "Receiving.UiText.EditMode.Of";
        public const string EditModeGo = "Receiving.UiText.EditMode.Go";
        public const string EditModeSaveAndFinish = "Receiving.UiText.EditMode.SaveAndFinish";
        public const string EditModeRemoveRow = "Receiving.UiText.EditMode.RemoveRow";

        public const string EditModeColumnLoadNumber =
            "Receiving.UiText.EditMode.Column.LoadNumber";
        public const string EditModeColumnPartId = "Receiving.UiText.EditMode.Column.PartId";
        public const string EditModeColumnWeightQty = "Receiving.UiText.EditMode.Column.WeightQty";
        public const string EditModeColumnHeatLot = "Receiving.UiText.EditMode.Column.HeatLot";
        public const string EditModeColumnPkgType = "Receiving.UiText.EditMode.Column.PkgType";
        public const string EditModeColumnPkgsPerLoad =
            "Receiving.UiText.EditMode.Column.PkgsPerLoad";
        public const string EditModeColumnWtPerPkg = "Receiving.UiText.EditMode.Column.WtPerPkg";

        // Column visibility, search, sort, and page-size preferences (persisted per user)
        public const string EditModeColumnVisibility = "Receiving.UiText.EditMode.ColumnVisibility";
        public const string EditModeSearchByColumn = "Receiving.UiText.EditMode.SearchByColumn";
        public const string EditModeSortColumn = "Receiving.UiText.EditMode.SortColumn";
        public const string EditModeSortAscending = "Receiving.UiText.EditMode.SortAscending";
        public const string EditModePageSize = "Receiving.UiText.EditMode.PageSize";

        // Select Part page: sort key, sort direction, and filters (persisted per user)
        public const string PartSelectionSortColumn = "Receiving.UiText.PartSelection.SortColumn";
        public const string PartSelectionSortAscending =
            "Receiving.UiText.PartSelection.SortAscending";
        public const string PartSelectionOnHandOnly = "Receiving.UiText.PartSelection.OnHandOnly";
        public const string PartSelectionQualityHoldOnly =
            "Receiving.UiText.PartSelection.QualityHoldOnly";
        public const string PartSelectionLocation = "Receiving.UiText.PartSelection.Location";

        public const string PoEntryPurchaseOrderNumber =
            "Receiving.UiText.PoEntry.PurchaseOrderNumber";
        public const string PoEntryStatusLabel = "Receiving.UiText.PoEntry.StatusLabel";
        public const string PoEntryLoadPo = "Receiving.UiText.PoEntry.LoadPo";
        public const string PoEntrySwitchToNonPo = "Receiving.UiText.PoEntry.SwitchToNonPo";
        public const string PoEntryPartIdentifier = "Receiving.UiText.PoEntry.PartIdentifier";
        public const string PoEntryPackageTypeAuto = "Receiving.UiText.PoEntry.PackageTypeAuto";
        public const string PoEntryLookupPart = "Receiving.UiText.PoEntry.LookupPart";
        public const string PoEntrySwitchToPo = "Receiving.UiText.PoEntry.SwitchToPo";
        public const string PoEntryAvailableParts = "Receiving.UiText.PoEntry.AvailableParts";

        public const string PoEntryColumnPartId = "Receiving.UiText.PoEntry.Column.PartId";
        public const string PoEntryColumnDescription =
            "Receiving.UiText.PoEntry.Column.Description";
        public const string PoEntryColumnRemainingQty =
            "Receiving.UiText.PoEntry.Column.RemainingQty";
        public const string PoEntryColumnQtyOrdered = "Receiving.UiText.PoEntry.Column.QtyOrdered";
        public const string PoEntryColumnLineNumber = "Receiving.UiText.PoEntry.Column.LineNumber";
        public const string PoEntryColumnOnHand = "Receiving.UiText.PoEntry.Column.OnHand";
        public const string PoEntryColumnLocation = "Receiving.UiText.PoEntry.Column.Location";

        public const string LoadEntryHeader = "Receiving.UiText.LoadEntry.Header";
        public const string LoadEntryInstruction = "Receiving.UiText.LoadEntry.Instruction";

        public const string WeightQuantityHeader = "Receiving.UiText.WeightQuantity.Header";
        public const string WeightQuantityPlaceholder =
            "Receiving.UiText.WeightQuantity.Placeholder";

        public const string HeatLotHeader = "Receiving.UiText.HeatLot.Header";
        public const string HeatLotAutoFill = "Receiving.UiText.HeatLot.AutoFill";
        public const string HeatLotAutoFillTooltip = "Receiving.UiText.HeatLot.AutoFillTooltip";
        public const string HeatLotLoadPrefix = "Receiving.UiText.HeatLot.LoadPrefix";
        public const string HeatLotFieldHeader = "Receiving.UiText.HeatLot.FieldHeader";
        public const string HeatLotFieldPlaceholder = "Receiving.UiText.HeatLot.FieldPlaceholder";
        public const string HeatLotPresetFillers = "Receiving.UiText.HeatLot.PresetFillers";

        public const string PackageTypeHeader = "Receiving.UiText.PackageType.Header";
        public const string PackageTypeComboHeader = "Receiving.UiText.PackageType.ComboHeader";
        public const string PackageTypeCustomHeader = "Receiving.UiText.PackageType.CustomHeader";
        public const string PackageTypeAutoFill = "Receiving.UiText.PackageType.AutoFill";
        public const string PackageTypeAutoFillTooltip =
            "Receiving.UiText.PackageType.AutoFillTooltip";
        public const string PackageTypeSaveAsDefault = "Receiving.UiText.PackageType.SaveAsDefault";
        public const string PackageTypeLoadNumberPrefix =
            "Receiving.UiText.PackageType.LoadNumberPrefix";
        public const string PackageTypePackagesPerLoad =
            "Receiving.UiText.PackageType.PackagesPerLoad";
        public const string PackageTypeWeightPerPackage =
            "Receiving.UiText.PackageType.WeightPerPackage";

        public const string ReviewEntryLabel = "Receiving.UiText.Review.EntryLabel";
        public const string ReviewOfLabel = "Receiving.UiText.Review.OfLabel";
        public const string ReviewLoadNumber = "Receiving.UiText.Review.LoadNumber";
        public const string ReviewPurchaseOrderNumber =
            "Receiving.UiText.Review.PurchaseOrderNumber";
        public const string ReviewPartId = "Receiving.UiText.Review.PartId";
        public const string ReviewRemainingQuantity = "Receiving.UiText.Review.RemainingQuantity";
        public const string ReviewWeightQuantity = "Receiving.UiText.Review.WeightQuantity";
        public const string ReviewHeatLotNumber = "Receiving.UiText.Review.HeatLotNumber";
        public const string ReviewPackagesPerLoad = "Receiving.UiText.Review.PackagesPerLoad";
        public const string ReviewPackageType = "Receiving.UiText.Review.PackageType";
        public const string ReviewPreviousLabel = "Receiving.UiText.Review.PreviousLabel";
        public const string ReviewNextLabel = "Receiving.UiText.Review.NextLabel";
        public const string ReviewTableViewLabel = "Receiving.UiText.Review.TableViewLabel";
        public const string ReviewSingleViewLabel = "Receiving.UiText.Review.SingleViewLabel";
        public const string ReviewSaveToDatabase = "Receiving.UiText.Review.SaveToDatabase";

        public const string ReviewColumnLoadNumber = "Receiving.UiText.Review.Column.LoadNumber";
        public const string ReviewColumnPoNumber = "Receiving.UiText.Review.Column.PoNumber";
        public const string ReviewColumnPartId = "Receiving.UiText.Review.Column.PartId";
        public const string ReviewColumnRemainingQty =
            "Receiving.UiText.Review.Column.RemainingQty";
        public const string ReviewColumnWeightQty = "Receiving.UiText.Review.Column.WeightQty";
        public const string ReviewColumnHeatLot = "Receiving.UiText.Review.Column.HeatLot";
        public const string ReviewColumnPkgs = "Receiving.UiText.Review.Column.Pkgs";
        public const string ReviewColumnPkgType = "Receiving.UiText.Review.Column.PkgType";
    }

    public static class ReceiverSelection
    {
        public const string ScreenTitle = "Receiving.UiText.ReceiverSelection.ScreenTitle";
        public const string SearchPlaceholder =
            "Receiving.UiText.ReceiverSelection.SearchPlaceholder";
        public const string RowsPerPage = "Receiving.UiText.ReceiverSelection.RowsPerPage";
        public const string RowsPerPage25 = "Receiving.UiText.ReceiverSelection.RowsPerPage.25";
        public const string RowsPerPage50 = "Receiving.UiText.ReceiverSelection.RowsPerPage.50";
        public const string RowsPerPage100 = "Receiving.UiText.ReceiverSelection.RowsPerPage.100";
        public const string RowsPerPage200 = "Receiving.UiText.ReceiverSelection.RowsPerPage.200";
        public const string DefaultPageSize =
            "Receiving.UiText.ReceiverSelection.DefaultPageSize";
        public const string Refresh = "Receiving.UiText.ReceiverSelection.Refresh";
        public const string PreviousPage = "Receiving.UiText.ReceiverSelection.PreviousPage";
        public const string NextPage = "Receiving.UiText.ReceiverSelection.NextPage";
        public const string PageIndicator = "Receiving.UiText.ReceiverSelection.PageIndicator";
        public const string EmptyMessage = "Receiving.UiText.ReceiverSelection.EmptyMessage";
        public const string FailureMessage = "Receiving.UiText.ReceiverSelection.FailureMessage";
        public const string Retry = "Receiving.UiText.ReceiverSelection.Retry";
        public const string QtyRemainingOnLineLabel =
            "Receiving.UiText.ReceiverSelection.QtyRemainingOnLine";

        public const string ColumnReceiverNumber =
            "Receiving.UiText.ReceiverSelection.Column.ReceiverNumber";
        public const string ColumnPoNumber =
            "Receiving.UiText.ReceiverSelection.Column.PoNumber";
        public const string ColumnLineNumber =
            "Receiving.UiText.ReceiverSelection.Column.LineNumber";
        public const string ColumnPartNumber =
            "Receiving.UiText.ReceiverSelection.Column.PartNumber";
        public const string ColumnVendor =
            "Receiving.UiText.ReceiverSelection.Column.Vendor";
        public const string ColumnLocationReceivedTo =
            "Receiving.UiText.ReceiverSelection.Column.LocationReceivedTo";
        public const string ColumnQtyReceived =
            "Receiving.UiText.ReceiverSelection.Column.QtyReceived";
        public const string ColumnQtyOrdered =
            "Receiving.UiText.ReceiverSelection.Column.QtyOrdered";
        public const string ColumnQtyRemaining =
            "Receiving.UiText.ReceiverSelection.Column.QtyRemaining";
    }

    /// <summary>
    /// The batch surfaces: the Edit Mode selection bar, the reconciliation strip, the batch window,
    /// the Print Batch confirmation and the batch report.
    /// </summary>
    public static class BatchEdit
    {
        /// <summary>
        /// How far the selection may sit from the expected total before the operator has to
        /// acknowledge it, in the selected skids' weight or quantity unit.
        /// </summary>
        public const string ReconciliationTolerance =
            "Receiving.BatchEdit.ReconciliationTolerance";

        public static class UiText
        {
            // Selection bar
            public const string Button = "Receiving.UiText.BatchEdit.Button";
            public const string PrintReport = "Receiving.UiText.BatchEdit.PrintReport";
            public const string ReprintLabels = "Receiving.UiText.BatchEdit.ReprintLabels";
            public const string Remove = "Receiving.UiText.BatchEdit.Remove";
            public const string Clear = "Receiving.UiText.BatchEdit.Clear";
            public const string SelectionSummary = "Receiving.UiText.BatchEdit.SelectionSummary";
            public const string SelectionPartsCount =
                "Receiving.UiText.BatchEdit.SelectionPartsCount";
            public const string SelectionLocationsCount =
                "Receiving.UiText.BatchEdit.SelectionLocationsCount";

            // Select all matching
            public const string SelectAllMatchingTitle =
                "Receiving.UiText.BatchEdit.SelectAllMatchingTitle";
            public const string SelectAllMatching = "Receiving.UiText.BatchEdit.SelectAllMatching";
            public const string SelectAllMatchingNothing =
                "Receiving.UiText.BatchEdit.SelectAllMatchingNothing";

            // Reconciliation strip
            public const string ExpectedTotal = "Receiving.UiText.BatchEdit.ExpectedTotal";
            public const string SelectedTotal = "Receiving.UiText.BatchEdit.SelectedTotal";
            public const string Variance = "Receiving.UiText.BatchEdit.Variance";
            public const string Balanced = "Receiving.UiText.BatchEdit.Balanced";
            public const string WithinTolerance = "Receiving.UiText.BatchEdit.WithinTolerance";
            public const string Over = "Receiving.UiText.BatchEdit.Over";
            public const string Short = "Receiving.UiText.BatchEdit.Short";
            public const string NotChecked = "Receiving.UiText.BatchEdit.NotChecked";
            public const string DoesNotBalance = "Receiving.UiText.BatchEdit.DoesNotBalance";
            public const string OutsideToleranceWarning =
                "Receiving.UiText.BatchEdit.OutsideToleranceWarning";
            public const string Acknowledgement =
                "Receiving.UiText.BatchEdit.Acknowledgement";

            // Batch window
            public const string Title = "Receiving.UiText.BatchEdit.Title";
            public const string SourceLine = "Receiving.UiText.BatchEdit.SourceLine";
            public const string MixedValues = "Receiving.UiText.BatchEdit.MixedValues";
            public const string BlankValue = "Receiving.UiText.BatchEdit.BlankValue";
            public const string NothingEntered = "Receiving.UiText.BatchEdit.NothingEntered";
            public const string ApplyToSkids = "Receiving.UiText.BatchEdit.ApplyToSkids";
            public const string Retry = "Receiving.UiText.BatchEdit.Retry";
            public const string Cancel = "Receiving.UiText.BatchEdit.Cancel";
            public const string Preview = "Receiving.UiText.BatchEdit.Preview";
            public const string ChangedOnly = "Receiving.UiText.BatchEdit.ChangedOnly";
            public const string FindingsPane = "Receiving.UiText.BatchEdit.FindingsPane";
            public const string NoFindings = "Receiving.UiText.BatchEdit.NoFindings";
            public const string FieldPartId = "Receiving.UiText.BatchEdit.Field.PartId";
            public const string FieldHeatLot = "Receiving.UiText.BatchEdit.Field.HeatLot";
            public const string FieldLocation = "Receiving.UiText.BatchEdit.Field.Location";
            public const string FieldWeightQuantity =
                "Receiving.UiText.BatchEdit.Field.WeightQuantity";
            public const string FieldPackagesPerLoad =
                "Receiving.UiText.BatchEdit.Field.PackagesPerLoad";
            public const string FieldPackageType = "Receiving.UiText.BatchEdit.Field.PackageType";
            public const string FieldPoNumber = "Receiving.UiText.BatchEdit.Field.PoNumber";
            public const string FieldUserSetVariable =
                "Receiving.UiText.BatchEdit.Field.UserSetVariable";
            public const string FieldCustomerVariable =
                "Receiving.UiText.BatchEdit.Field.CustomerVariable";
            public const string OperationSet = "Receiving.UiText.BatchEdit.Operation.Set";
            public const string OperationAdd = "Receiving.UiText.BatchEdit.Operation.Add";
            public const string OperationSubtract = "Receiving.UiText.BatchEdit.Operation.Subtract";
            public const string OperationScaleBy = "Receiving.UiText.BatchEdit.Operation.ScaleBy";
            public const string OperationDistribute =
                "Receiving.UiText.BatchEdit.Operation.Distribute";

            // Source modes
            public const string SourceModeMemory = "Receiving.UiText.BatchEdit.SourceMode.Memory";
            public const string SourceModeCurrentLabels =
                "Receiving.UiText.BatchEdit.SourceMode.CurrentLabels";
            public const string SourceModeHistory =
                "Receiving.UiText.BatchEdit.SourceMode.History";

            // Findings
            public const string FindingPartNoExactMatch =
                "Receiving.UiText.BatchEdit.Finding.PartNoExactMatch";
            public const string FindingPartApproximate =
                "Receiving.UiText.BatchEdit.Finding.PartApproximate";
            public const string FindingPartRestricted =
                "Receiving.UiText.BatchEdit.Finding.PartRestricted";
            public const string FindingLocationNoExactMatch =
                "Receiving.UiText.BatchEdit.Finding.LocationNoExactMatch";
            public const string FindingNegativeQuantity =
                "Receiving.UiText.BatchEdit.Finding.NegativeQuantity";
            public const string FindingDistributeRemainder =
                "Receiving.UiText.BatchEdit.Finding.DistributeRemainder";
            public const string FindingHeatLotBlank =
                "Receiving.UiText.BatchEdit.Finding.HeatLotBlank";
            public const string FindingNoSelectedSkid =
                "Receiving.UiText.BatchEdit.Finding.NoSelectedSkid";
            public const string FindingLookupUnavailable =
                "Receiving.UiText.BatchEdit.Finding.LookupUnavailable";
            public const string FindingOwnedByAnotherUser =
                "Receiving.UiText.BatchEdit.Finding.OwnedByAnotherUser";
            public const string FindingAffectedSkids =
                "Receiving.UiText.BatchEdit.Finding.AffectedSkids";
            public const string FindingNumberRequired =
                "Receiving.UiText.BatchEdit.Finding.NumberRequired";
            public const string ShortSaveStatus = "Receiving.UiText.BatchEdit.ShortSaveStatus";
            public const string AppliedInMemory = "Receiving.UiText.BatchEdit.AppliedInMemory";
            public const string SelectPageAccessible =
                "Receiving.UiText.BatchEdit.Accessibility.SelectPage";
            public const string FieldsToChangeAccessible =
                "Receiving.UiText.BatchEdit.Accessibility.FieldsToChange";

            // Batch report
            public const string ReportTitle = "Receiving.UiText.BatchEdit.Report.Title";
            public const string ReportHeaderSection =
                "Receiving.UiText.BatchEdit.Report.HeaderSection";
            public const string ReportTransferSection =
                "Receiving.UiText.BatchEdit.Report.TransferSection";
            public const string ReportChangesSection =
                "Receiving.UiText.BatchEdit.Report.ChangesSection";
            public const string ReportReconciliationSection =
                "Receiving.UiText.BatchEdit.Report.ReconciliationSection";
            public const string ReportSignatureLine =
                "Receiving.UiText.BatchEdit.Report.SignatureLine";
            public const string ReportNotChecked =
                "Receiving.UiText.BatchEdit.Report.NotChecked";
            public const string ReportPrint = "Receiving.UiText.BatchEdit.Report.Print";
            public const string ReportSaveAsPdf = "Receiving.UiText.BatchEdit.Report.SaveAsPdf";
            public const string ReportRetry = "Receiving.UiText.BatchEdit.Report.Retry";
            public const string ReportClose = "Receiving.UiText.BatchEdit.Report.Close";
            public const string ReportBuildFailed =
                "Receiving.UiText.BatchEdit.Report.BuildFailed";
            public const string ReportSavedAsPdf = "Receiving.UiText.BatchEdit.Report.SavedAsPdf";
            public const string ReportNoSkids = "Receiving.UiText.BatchEdit.Report.NoSkids";
            public const string ReportPrintFailed =
                "Receiving.UiText.BatchEdit.Report.PrintFailed";
            public const string ReportPdfFailed = "Receiving.UiText.BatchEdit.Report.PdfFailed";
            public const string ReportColumnBatch =
                "Receiving.UiText.BatchEdit.Report.Column.Batch";
            public const string ReportColumnTime = "Receiving.UiText.BatchEdit.Report.Column.Time";
            public const string ReportColumnOperator =
                "Receiving.UiText.BatchEdit.Report.Column.Operator";
            public const string ReportColumnSource =
                "Receiving.UiText.BatchEdit.Report.Column.Source";
            public const string ReportColumnQty = "Receiving.UiText.BatchEdit.Report.Column.Qty";
            public const string ReportRowFromPart =
                "Receiving.UiText.BatchEdit.Report.Row.FromPart";
            public const string ReportRowToPart = "Receiving.UiText.BatchEdit.Report.Row.ToPart";
            public const string ReportRowPurchaseOrders =
                "Receiving.UiText.BatchEdit.Report.Row.PurchaseOrders";
        }
    }

    public static class Workflow
    {
        public const string StepTitleManualEntry = "Receiving.Workflow.StepTitle.ManualEntry";
        public const string StepTitleEditMode = "Receiving.Workflow.StepTitle.EditMode";
        public const string StepTitlePoEntry = "Receiving.Workflow.StepTitle.PoEntry";
        public const string StepTitlePartSelection = "Receiving.Workflow.StepTitle.PartSelection";
        public const string StepTitleLoadEntry = "Receiving.Workflow.StepTitle.LoadEntry";
        public const string StepTitleWeightQuantity = "Receiving.Workflow.StepTitle.WeightQuantity";
        public const string StepTitleHeatLot = "Receiving.Workflow.StepTitle.HeatLot";
        public const string StepTitlePackageType = "Receiving.Workflow.StepTitle.PackageType";
        public const string StepTitleReviewAndSave = "Receiving.Workflow.StepTitle.ReviewAndSave";
        public const string StepTitleSaving = "Receiving.Workflow.StepTitle.Saving";
        public const string StepTitleComplete = "Receiving.Workflow.StepTitle.Complete";
        public const string StepTitleReceiverSelection =
            "Receiving.Workflow.StepTitle.ReceiverSelection";

        public const string SaveProgressInitializing =
            "Receiving.Workflow.SaveProgress.Initializing";
        public const string SaveProgressSavingLabelData =
            "Receiving.Workflow.SaveProgress.SavingXls";

        public const string ResetLabelDataDialogTitle = "Receiving.Workflow.Dialog.ResetXls.Title";
        public const string ResetLabelDataDialogContent =
            "Receiving.Workflow.Dialog.ResetXls.Content";
        public const string ResetLabelDataDialogDelete =
            "Receiving.Workflow.Dialog.ResetXls.Delete";
        public const string ResetLabelDataDialogCancel =
            "Receiving.Workflow.Dialog.ResetXls.Cancel";

        public const string DbSaveFailedDialogTitle =
            "Receiving.Workflow.Dialog.DbSaveFailed.Title";
        public const string DbSaveFailedDialogDeleteAnyway =
            "Receiving.Workflow.Dialog.DbSaveFailed.DeleteAnyway";
        public const string DbSaveFailedDialogCancel =
            "Receiving.Workflow.Dialog.DbSaveFailed.Cancel";

        public const string StatusLabelDataClearedSuccess =
            "Receiving.Workflow.Status.XlsDeletedSuccess";
        public const string StatusLabelDataClearedFailed =
            "Receiving.Workflow.Status.XlsDeletedFailed";
    }

    public static class Dialogs
    {
        public const string ConfirmModeSelectionTitle =
            "Receiving.Dialogs.ConfirmModeSelection.Title";
        public const string ConfirmModeSelectionContent =
            "Receiving.Dialogs.ConfirmModeSelection.Content";
        public const string ConfirmModeSelectionContinue =
            "Receiving.Dialogs.ConfirmModeSelection.Continue";
        public const string ConfirmModeSelectionCancel =
            "Receiving.Dialogs.ConfirmModeSelection.Cancel";

        public const string ReceiverQtyMismatchTitle =
            "Receiving.Dialogs.ReceiverQtyMismatch.Title";

        /// <summary>
        /// Content template taking the total entered and the quantity the receiver recorded, in that order.
        /// </summary>
        public const string ReceiverQtyMismatchContent =
            "Receiving.Dialogs.ReceiverQtyMismatch.Content";

        public const string ReceiverQtyMismatchChangeValues =
            "Receiving.Dialogs.ReceiverQtyMismatch.ChangeValues";

        public const string ReceiverQtyMismatchContinue =
            "Receiving.Dialogs.ReceiverQtyMismatch.Continue";


        public const string ManualEntryAddMultipleTitle =
            "Receiving.Dialogs.ManualEntry.AddMultiple.Title";
        public const string ManualEntryAddMultipleAdd =
            "Receiving.Dialogs.ManualEntry.AddMultiple.Add";
        public const string ManualEntryAddMultipleCancel =
            "Receiving.Dialogs.ManualEntry.AddMultiple.Cancel";

    }

    public static class Messages
    {
        public const string ErrorUnableToDisplayDialog =
            "Receiving.Messages.Error.UnableToDisplayDialog";
        public const string ErrorPoRequired = "Receiving.Messages.Error.PoRequired";
        public const string ErrorPartIdRequired = "Receiving.Messages.Error.PartIdRequired";
        public const string ErrorPoNotFound = "Receiving.Messages.Error.PoNotFound";
        public const string ErrorPoHasNoParts = "Receiving.Messages.Error.PoHasNoParts";
        public const string ErrorPartNotFound = "Receiving.Messages.Error.PartNotFound";

        public const string InfoPoLoadedWithParts = "Receiving.Messages.Info.PoLoadedWithParts";
        public const string InfoPoSinglePartAutoSelected =
            "Receiving.Messages.Info.PoSinglePartAutoSelected";
        public const string InfoPartFound = "Receiving.Messages.Info.PartFound";
        public const string InfoNonPoPartReady = "Receiving.Messages.Info.NonPoPartReady";

        public const string WarningSameDayReceiving = "Receiving.Messages.Warning.SameDayReceiving";
        public const string WarningExceedsOrdered = "Receiving.Messages.Warning.ExceedsOrdered";
        public const string InfoNonPoItem = "Receiving.Messages.Info.NonPoItem";
    }

    public static class Accessibility
    {
        public const string PoEntryPONumber = "Receiving.Accessibility.PoEntry.PONumber";
        public const string PoEntryLoadPo = "Receiving.Accessibility.PoEntry.LoadPo";
        public const string PoEntryPartId = "Receiving.Accessibility.PoEntry.PartId";
        public const string PoEntryLookupPart = "Receiving.Accessibility.PoEntry.LookupPart";
        public const string PoEntryPartsList = "Receiving.Accessibility.PoEntry.PartsList";

        public const string LoadEntryNumberOfLoads =
            "Receiving.Accessibility.LoadEntry.NumberOfLoads";
        public const string WeightQuantityInput = "Receiving.Accessibility.WeightQuantity.Input";
        public const string HeatLotNumber = "Receiving.Accessibility.HeatLot.Number";
        public const string PackageTypeCombo = "Receiving.Accessibility.PackageType.Combo";
        public const string PackageTypeCustomName =
            "Receiving.Accessibility.PackageType.CustomName";
        public const string PackageTypePackagesPerLoad =
            "Receiving.Accessibility.PackageType.PackagesPerLoad";

        public const string ReviewPreviousEntry = "Receiving.Accessibility.Review.PreviousEntry";
        public const string ReviewNextEntry = "Receiving.Accessibility.Review.NextEntry";
        public const string ReviewSwitchToTable = "Receiving.Accessibility.Review.SwitchToTable";
        public const string ReviewSwitchToSingle = "Receiving.Accessibility.Review.SwitchToSingle";
        public const string ReviewEntriesTable = "Receiving.Accessibility.Review.EntriesTable";
        public const string ReviewSaveToDatabase = "Receiving.Accessibility.Review.SaveToDatabase";
        public const string ReceiverSelectionSearch =
            "Receiving.Accessibility.ReceiverSelection.Search";
        public const string ReceiverSelectionRowsPerPage =
            "Receiving.Accessibility.ReceiverSelection.RowsPerPage";
        public const string ReceiverSelectionList =
            "Receiving.Accessibility.ReceiverSelection.List";
    }

    public static class Validation
    {
        public const string RequirePoNumber = "Receiving.Validation.RequirePoNumber";
        public const string RequireQuantity = "Receiving.Validation.RequireQuantity";
        public const string RequireHeatLot = "Receiving.Validation.RequireHeatLot";
        public const string AllowNegativeQuantity = "Receiving.Validation.AllowNegativeQuantity";
        public const string ValidatePoExists = "Receiving.Validation.ValidatePoExists";
        public const string ValidatePartExists = "Receiving.Validation.ValidatePartExists";
        public const string WarnOnQuantityExceedsPo =
            "Receiving.Validation.WarnOnQuantityExceedsPo";
        public const string WarnOnSameDayReceiving = "Receiving.Validation.WarnOnSameDayReceiving";
        public const string MinLoadCount = "Receiving.Validation.MinLoadCount";
        public const string MaxLoadCount = "Receiving.Validation.MaxLoadCount";
        public const string MinQuantity = "Receiving.Validation.MinQuantity";
        public const string MaxQuantity = "Receiving.Validation.MaxQuantity";
    }

    public static class BusinessRules
    {
        public const string DefaultModeOnStartup = "Receiving.BusinessRules.DefaultModeOnStartup";
        public const string ConfirmModeChange = "Receiving.BusinessRules.ConfirmModeChange";
        public const string ShowReviewTableByDefault =
            "Receiving.BusinessRules.ShowReviewTableByDefault";
    }

    public static class UserPreferences
    {
        public const string VendorVariableMappingsJson =
            "Receiving.UserPreferences.VendorVariableMappingsJson";
    }

    public static class Shortcuts
    {
        public const string ClearLabelData = "Receiving.Shortcuts.ClearLabelData";
        public const string NextStep = "Receiving.Shortcuts.NextStep";
        public const string BackStep = "Receiving.Shortcuts.BackStep";
        public const string Help = "Receiving.Shortcuts.Help";
        public const string IsToggleSimpleNavigationEnabled =
            "Receiving.Shortcuts.IsToggleSimpleNavigationEnabled";
    }

    public static class Defaults
    {
        public const string DefaultLocation = "Receiving.Defaults.DefaultLocation";
        public const string XlsSaveLocation = "Receiving.Defaults.XlsSaveLocation";
    }

    public static class Integrations
    {
        public const string ErpSyncEnabled = "Receiving.Integrations.ErpSyncEnabled";
        public const string AutoPullPoDataEnabled = "Receiving.Integrations.AutoPullPoDataEnabled";
        public const string AutoPullPartDataEnabled =
            "Receiving.Integrations.AutoPullPartDataEnabled";
        public const string SyncToInforVisual = "Receiving.Integrations.SyncToInforVisual";
        public const string ErpConnectionTimeout = "Receiving.Integrations.ErpConnectionTimeout";
        public const string RetryFailedSyncs = "Receiving.Integrations.RetryFailedSyncs";
        public const string MaxSyncRetries = "Receiving.Integrations.MaxSyncRetries";
    }

    public static class PartNumberPadding
    {
        public const string Enabled = "Receiving.PartNumberPadding.Enabled";
        public const string RulesJson = "Receiving.PartNumberPadding.RulesJson";
    }

    /// <summary>
    /// Label Overlay mode. Each output keeps its own printer setup and its own list filter, so the two
    /// never overwrite one another and neither has to be re-entered on every open.
    /// </summary>
    public static class LabelOverlay
    {
        /// <summary>The printer setup used when overlaying pre-printed tags, stored as JSON.</summary>
        public const string OverlayPrintProfile = "Receiving.LabelOverlay.Overlay.PrintProfile";

        /// <summary>The printer setup used when printing the cut-out card sheet, stored as JSON.</summary>
        public const string CardSheetPrintProfile = "Receiving.LabelOverlay.CardSheet.PrintProfile";

        /// <summary>The date range, sort and columns the overlay tag list opens with, stored as JSON.</summary>
        public const string OverlayListFilter = "Receiving.LabelOverlay.Overlay.ListFilter";

        /// <summary>The date range, sort and columns the cut-out lot list opens with, stored as JSON.</summary>
        public const string CardSheetListFilter = "Receiving.LabelOverlay.CardSheet.ListFilter";

        /// <summary>The part the cut-out tab was last working on, so it reopens on the same stock.</summary>
        public const string CardSheetPartId = "Receiving.LabelOverlay.CardSheet.PartId";
    }
}
