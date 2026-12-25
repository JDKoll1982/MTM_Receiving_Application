using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Helpers;
using MTM_Receiving_Application.Module_Reporting.Models;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using Windows.ApplicationModel.DataTransfer;

namespace MTM_Receiving_Application.Module_Reporting.ViewModels;

public partial class ViewModel_Reporting_Main
    : ViewModel_Shared_Base,
        IViewModel_HeaderStepBarProvider
{
    private const string CustomDateRangePreset = "Custom";
    private const string YesterdayDateRangePreset = "Yesterday";
    private const string TodayDateRangePreset = "Today";
    private const string ThisWeekDateRangePreset = "This Week";

    /// <summary>The module key the reporting shell uses for the receiving selection.</summary>
    private const string ReceivingModuleName = "Receiving";

    private static readonly string[] s_headerStepLabels =
    [
        "Select Date",
        "Choose Areas",
        "Generate Report",
    ];

    private bool _isSyncingSelectAll;

    private readonly IService_Reporting _reportingService;
    private readonly IService_ReportingClipboard _reportingClipboard;
    private readonly IService_ReportingRecipientSettings _recipientSettings;
    private readonly IService_ReportingSettings _reportingSettings;
    private readonly IService_ReportingOutput _reportingOutput;
    private readonly IService_SharedPrintPreviewLauncher _printPreviewLauncher;

    /// <summary>The one result strip: it reports this page's prints and sends the last one again on request.</summary>
    public ViewModel_Shared_PrintControl PrintControl { get; }

    private bool _isSynchronizingModuleSelections;
    private bool _isApplyingDateRangePreset;
    private bool _suppressDateRangeReset;
    private bool _isApplyingSavedPreviewSettings;
    private bool _isPersistingPreviewSettings;
    private bool _hasPendingPreviewSettingsPersist;
    private string? _lastPersistedPreviewSettingsJson;
    private Dictionary<string, Model_ReportingPreviewModuleSettings> _savedModuleSettings = new(
        StringComparer.OrdinalIgnoreCase
    );

    public event EventHandler? PreviewRequested;

    /// <summary>
    /// Supplies the window a print is parented to, set by the view so the preview belongs to it.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeButtonText))]
    public partial DateTimeOffset? StartDate { get; set; } = DateTimeOffset.Now.AddDays(-7);

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(DateRangeButtonText))]
    public partial DateTimeOffset? EndDate { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial string SelectedDateRangePreset { get; set; } = CustomDateRangePreset;

    [ObservableProperty]
    public partial bool IsReceivingChecked { get; set; }

    [ObservableProperty]
    public partial bool IsDunnageChecked { get; set; }

    [ObservableProperty]
    public partial bool IsVolvoChecked { get; set; }

    [ObservableProperty]
    public partial bool IsAllSelected { get; set; }

    [ObservableProperty]
    public partial bool IsReceivingEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsDunnageEnabled { get; set; } = true;

    [ObservableProperty]
    public partial bool IsVolvoEnabled { get; set; } = true;

    [ObservableProperty]
    public partial int ReceivingCount { get; set; }

    [ObservableProperty]
    public partial int DunnageCount { get; set; }

    [ObservableProperty]
    public partial int VolvoCount { get; set; }

    [ObservableProperty]
    public partial ObservableCollection<Model_ReportSection> PreviewSections { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<Model_ReportSummaryTable> PreviewSummaryTables { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<Model_ReportingPreviewModuleCard> PreviewModuleCards { get; set; } = [];

    [ObservableProperty]
    public partial ObservableCollection<Model_ReportingPreviewModuleCard> IncludedPreviewModuleCards { get; set; } = [];

    [ObservableProperty]
    public partial Enum_ReportingPreviewRowDisplayMode SelectedRowDisplayMode { get; set; } = Enum_ReportingPreviewRowDisplayMode.RawRows;

    [ObservableProperty]
    public partial bool IsOptionsOpen { get; set; }

    [ObservableProperty]
    public partial bool IsRowDisplayModeSettingsExpanded { get; set; }

    [ObservableProperty]
    public partial string SelectedOptionsModuleName { get; set; } = ReceivingModuleName;

    [ObservableProperty]
    public partial Model_ReportingPreviewModuleCard? ReceivingPreviewModuleCard { get; set; }

    [ObservableProperty]
    public partial Model_ReportingPreviewModuleCard? DunnagePreviewModuleCard { get; set; }

    [ObservableProperty]
    public partial Model_ReportingPreviewModuleCard? VolvoPreviewModuleCard { get; set; }

    [ObservableProperty]
    public partial string PreviewSummaryTitle { get; set; } = string.Empty;

    [ObservableProperty]
    public partial double PreviewCardWidth { get; set; } = 1320d;

    [ObservableProperty]
    public partial double PreviewTableViewportWidth { get; set; } = 1260d;

    [ObservableProperty]
    public partial bool HasIncludedPreviewModuleCards { get; set; }

    [ObservableProperty]
    public partial string ToRecipients { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CcRecipients { get; set; } = string.Empty;

    public IReadOnlyList<string> DateRangePresetOptions { get; } =
    (string[])[
        CustomDateRangePreset,
        YesterdayDateRangePreset,
        TodayDateRangePreset,
        ThisWeekDateRangePreset,
    ];

    public IReadOnlyList<Model_ReportingPreviewRowDisplayModeOption> RowDisplayModeOptions { get; } =
    (Model_ReportingPreviewRowDisplayModeOption[])[
        new() { Value = Enum_ReportingPreviewRowDisplayMode.RawRows, Label = "Every row as recorded" },
        new()
        {
            Value = Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange,
            Label = "One row per part number (all dates)",
        },
        new()
        {
            Value =
                Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange,
            Label = "One row per part number and lot (all dates)",
        },
        new()
        {
            Value = Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay,
            Label = "One row per part number (each day)",
        },
        new()
        {
            Value = Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay,
            Label = "One row per part number and lot (each day)",
        },
    ];

    public bool HasReceivingPreviewModuleCard => ReceivingPreviewModuleCard is not null;

    public bool HasDunnagePreviewModuleCard => DunnagePreviewModuleCard is not null;

    public bool HasVolvoPreviewModuleCard => VolvoPreviewModuleCard is not null;

    public bool HasReceivingIncludedPreviewModuleCard =>
        ReceivingPreviewModuleCard?.IsIncluded == true;

    public bool HasDunnageIncludedPreviewModuleCard => DunnagePreviewModuleCard?.IsIncluded == true;

    public bool HasVolvoIncludedPreviewModuleCard => VolvoPreviewModuleCard?.IsIncluded == true;

    public Model_ReportingPreviewRowDisplayModeOption? SelectedRowDisplayModeOption
    {
        get =>
            RowDisplayModeOptions.FirstOrDefault(option => option.Value == SelectedRowDisplayMode);
        set
        {
            if (value is null)
            {
                return;
            }

            SelectedRowDisplayMode = value.Value;
        }
    }

    public string SelectedRowDisplayModeExplanation =>
        SelectedRowDisplayMode switch
        {
            Enum_ReportingPreviewRowDisplayMode.RawRows =>
                "Shows every row exactly as it was recorded.",
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange =>
                "Adds the rows together for each part number over all the dates you picked.",
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange =>
                "Adds the rows together for each part number and lot over all the dates you picked.",
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay =>
                "Adds the rows together for each part number, one day at a time.",
            Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay =>
                "Adds the rows together for each part number and lot, one day at a time.",
            _ => string.Empty,
        };

    public bool IsRawRowsMode
    {
        get => SelectedRowDisplayMode == Enum_ReportingPreviewRowDisplayMode.RawRows;
        set
        {
            if (value)
            {
                SelectedRowDisplayMode = Enum_ReportingPreviewRowDisplayMode.RawRows;
            }
        }
    }

    public bool IsUniquePartNumbersEntireDateRangeMode
    {
        get =>
            SelectedRowDisplayMode
            == Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange;
        set
        {
            if (value)
            {
                SelectedRowDisplayMode =
                    Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersEntireDateRange;
            }
        }
    }

    public bool IsUniquePartNumbersAndLotNumbersEntireDateRangeMode
    {
        get =>
            SelectedRowDisplayMode
            == Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange;
        set
        {
            if (value)
            {
                SelectedRowDisplayMode =
                    Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersEntireDateRange;
            }
        }
    }

    public bool IsUniquePartNumbersPerDayMode
    {
        get =>
            SelectedRowDisplayMode == Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay;
        set
        {
            if (value)
            {
                SelectedRowDisplayMode =
                    Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersPerDay;
            }
        }
    }

    public bool IsUniquePartNumbersAndLotNumbersPerDayMode
    {
        get =>
            SelectedRowDisplayMode
            == Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay;
        set
        {
            if (value)
            {
                SelectedRowDisplayMode =
                    Enum_ReportingPreviewRowDisplayMode.UniquePartNumbersAndLotNumbersPerDay;
            }
        }
    }

    public ViewModel_Reporting_Main(
        IService_Reporting reportingService,
        IService_ReportingClipboard reportingClipboard,
        IService_ReportingRecipientSettings recipientSettings,
        IService_ReportingSettings reportingSettings,
        IService_ReportingOutput reportingOutput,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SharedPrintPreviewLauncher printPreviewLauncher
    )
        : base(errorHandler, logger, notificationService)
    {
        _reportingService =
            reportingService ?? throw new ArgumentNullException(nameof(reportingService));
        _reportingClipboard =
            reportingClipboard ?? throw new ArgumentNullException(nameof(reportingClipboard));
        _recipientSettings =
            recipientSettings ?? throw new ArgumentNullException(nameof(recipientSettings));
        _reportingSettings =
            reportingSettings ?? throw new ArgumentNullException(nameof(reportingSettings));
        _reportingOutput =
            reportingOutput ?? throw new ArgumentNullException(nameof(reportingOutput));
        _printPreviewLauncher =
            printPreviewLauncher ?? throw new ArgumentNullException(nameof(printPreviewLauncher));

        // The strip reports what this page prints, and its Print again re-sends the retained job.
        PrintControl = ViewModel_Shared_PrintControl.ForSurface(
            PrintTypeCatalog.NormalPrintPaperKey,
            "This report",
            _printPreviewLauncher,
            printAction: PrintFromControlAsync,
            primaryLabel: "Save PDF and Print"
        );

        Title = "End of Day Reports";
        ResetAvailabilityState();

        _ = LoadPreviewSettingsAsync();
    }

    [RelayCommand]
    private async Task CheckAvailabilityAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            ShowStatus("Checking what was recorded on these dates...", InfoBarSeverity.Informational);

            var result = await _reportingService.CheckAvailabilityAsync(
                (StartDate ?? DateTimeOffset.Now.AddDays(-7)).DateTime,
                (EndDate ?? DateTimeOffset.Now).DateTime
            );

            if (result.IsSuccess && result.Data != null)
            {
                ReceivingCount = result.Data.GetValueOrDefault(ReceivingModuleName, 0);
                DunnageCount = result.Data.GetValueOrDefault("Dunnage", 0);
                VolvoCount = result.Data.GetValueOrDefault("Volvo", 0);

                IsReceivingEnabled = ReceivingCount > 0;
                IsDunnageEnabled = DunnageCount > 0;
                IsVolvoEnabled = VolvoCount > 0;

                if (!IsReceivingEnabled)
                {
                    IsReceivingChecked = false;
                }

                if (!IsDunnageEnabled)
                {
                    IsDunnageChecked = false;
                }

                if (!IsVolvoEnabled)
                {
                    IsVolvoChecked = false;
                }

                var totalCount = ReceivingCount + DunnageCount + VolvoCount;
                ShowStatus(
                    totalCount == 0
                        ? "Nothing was recorded on these dates"
                        : $"Found {totalCount} records",
                    totalCount == 0 ? InfoBarSeverity.Warning : InfoBarSeverity.Success
                );
            }
            else
            {
                ClearPreviewState();
                ResetAvailabilityState();
                ShowStatus(
                    result.ErrorMessage ?? "Could not check these dates",
                    InfoBarSeverity.Error
                );
            }
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error checking availability: {ex.Message}", ex);
            ClearPreviewState();
            ResetAvailabilityState();
            ShowStatus("Could not check these dates", InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    [RelayCommand(CanExecute = nameof(CanGenerateReports))]
    private async Task GenerateReportsAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var selectedModules = GetSelectedModules().ToList();
        if (selectedModules.Count == 0)
        {
            ShowStatus(
                "Tick at least one area before creating the report.",
                InfoBarSeverity.Warning
            );
            return;
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            ShowStatus("Building the report...", InfoBarSeverity.Informational);

            var sections = new List<Model_ReportSection>();

            foreach (var module in selectedModules)
            {
                var result = await module.FetchDataAsync();
                if (!result.IsSuccess)
                {
                    ClearPreviewState();
                    ShowStatus(
                        result.ErrorMessage ?? $"Could not load {module.ModuleName}",
                        InfoBarSeverity.Error
                    );
                    return;
                }

                sections.Add(
                    new Model_ReportSection
                    {
                        ModuleName = module.ModuleName,
                        Title = $"{module.ModuleName} Activity for {GetDateRangeText()}",
                        Description = module.Description,
                        Rows = new ObservableCollection<Model_ReportRow>(result.Data ?? []),
                    }
                );
            }

            var summaryTablesResult = await _reportingService.BuildSummaryTablesAsync(sections);
            if (!summaryTablesResult.IsSuccess || summaryTablesResult.Data is null)
            {
                ClearPreviewState();
                ShowStatus(
                    summaryTablesResult.ErrorMessage ?? "Could not add up the totals",
                    InfoBarSeverity.Error
                );
                return;
            }

            BuildPreviewState(sections, summaryTablesResult.Data);
            await RefreshRecipientCacheAsync();

            if (PreviewSections.Count == 0)
            {
                ShowStatus(
                    "Nothing was recorded for the areas and dates you picked.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            ShowStatus(
                $"Showing {PreviewSections.Count} area(s)",
                InfoBarSeverity.Success
            );
            PreviewRequested?.Invoke(this, EventArgs.Empty);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error generating reports: {ex.Message}", ex);
            ClearPreviewState();
            ShowStatus("Could not build the report", InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    /// <summary>
    /// The title the copied report carries. It names the day the report covers without the
    /// "Preview" the on-screen header uses, because the paste is the report itself and the
    /// word read as part of the report's own heading once it landed in an email or a document.
    /// </summary>
    public string ReportDocumentTitle => $"End of Day Report for {GetDateRangeText()}";

    /// <summary>True when there is a report to print.</summary>
    public bool CanPrintReport => PreviewSections.Count > 0 && !IsBusy;

    /// <summary>
    /// Saves the report PDF into its configured folder, then prints that saved PDF through the
    /// machine's PDF handler so the paper matches the file the operator keeps.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanPrintReport))]
    private async Task PrintReportAsync()
    {
        var result = await SaveAndPrintReportPdfAsync();
        PrintControl.ShowResult(result);
    }

    private async Task<Model_PrintJobResult> SaveAndPrintReportPdfAsync()
    {
        if (PreviewSections.Count == 0 && IncludedPreviewModuleCards.Count == 0)
        {
            const string noReport = "Build the report before printing it.";
            ShowStatus(noReport, InfoBarSeverity.Warning);
            return CreatePrintJobResult(Enum_PrintJobOutcome.Refused, noReport);
        }

        if (IsBusy)
        {
            return CreatePrintJobResult(
                Enum_PrintJobOutcome.Refused,
                "The report is already working. Wait for it to finish."
            );
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            ShowStatus("Saving the PDF and sending it to print...", InfoBarSeverity.Informational);

            var pdfResult = await WriteReportPdfFileAsync();
            if (!pdfResult.IsSuccess || string.IsNullOrWhiteSpace(pdfResult.Data))
            {
                var saveError = pdfResult.ErrorMessage ?? "Could not save the PDF.";
                ShowStatus(saveError, InfoBarSeverity.Error);
                return CreatePrintJobResult(Enum_PrintJobOutcome.Failed, saveError);
            }

            var printResult = await _reportingOutput.PrintSavedFileAsync(pdfResult.Data);
            if (!printResult.IsSuccess)
            {
                var printError =
                    printResult.ErrorMessage
                    ?? $"The PDF was saved to {pdfResult.Data}, but it could not be sent to the printer.";
                ShowStatus(printError, InfoBarSeverity.Warning);
                return CreatePrintJobResult(Enum_PrintJobOutcome.Failed, printError);
            }

            var sentMessage = $"PDF saved to {pdfResult.Data} and sent to print.";
            ShowStatus(sentMessage, InfoBarSeverity.Success);
            _logger.LogInfo(sentMessage);
            return CreatePrintJobResult(Enum_PrintJobOutcome.Sent, sentMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error saving and printing the report PDF: {ex.Message}", ex);
            ShowStatus("Could not print the report", InfoBarSeverity.Error);
            return CreatePrintJobResult(
                Enum_PrintJobOutcome.Failed,
                "Could not print the report"
            );
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    private static Model_PrintJobResult CreatePrintJobResult(
        Enum_PrintJobOutcome outcome,
        string message
    ) =>
        new()
        {
            JobId = Guid.NewGuid().ToString("N"),
            Outcome = outcome,
            PrintTypeKey = PrintTypeCatalog.NormalPrintPaperKey,
            Message = message,
            SentAt = outcome == Enum_PrintJobOutcome.Sent ? DateTimeOffset.Now : null,
        };

    private async Task<Model_Dao_Result<string>> WriteReportPdfFileAsync()
    {
        var folderPath = await _reportingSettings.GetPdfSaveFolderAsync();
        return await _reportingOutput.WriteReportPdfAsync(
            IncludedPreviewModuleCards.ToList(),
            ReportDocumentTitle,
            folderPath,
            ReportPdfSuggestedFileName,
            DateTime.Now,
            Environment.UserName
        );
    }

    /// <summary>The days the report covers, shown on the button that opens the date flyout.</summary>
    public string DateRangeButtonText => GetDateRangeText();

    /// <summary>The shell header draws these steps while the report is being set up.</summary>
    public IReadOnlyList<string> HeaderStepBarSteps => s_headerStepLabels;

    /// <inheritdoc />
    public bool IsHeaderStepBarVisible => true;

    /// <summary>
    /// Choosing the areas is step two: the dates have been picked, the report has not been made.
    /// </summary>
    public int HeaderStepBarIndex => PreviewSections.Count > 0 ? 2 : 1;

    /// <summary>Records the current ticks will put in the report.</summary>
    public int TotalSelectedRecords =>
        (IsReceivingChecked && IsReceivingEnabled ? ReceivingCount : 0)
        + (IsDunnageChecked && IsDunnageEnabled ? DunnageCount : 0)
        + (IsVolvoChecked && IsVolvoEnabled ? VolvoCount : 0);

    /// <summary>How many areas are ticked and have records.</summary>
    public int SelectedAreaCount =>
        (IsReceivingChecked && IsReceivingEnabled ? 1 : 0)
        + (IsDunnageChecked && IsDunnageEnabled ? 1 : 0)
        + (IsVolvoChecked && IsVolvoEnabled ? 1 : 0);

    /// <summary>The live total shown under the area cards.</summary>
    public string TotalSelectedSummary =>
        $"Total Selected: {TotalSelectedRecords} records across {SelectedAreaCount} "
        + (SelectedAreaCount == 1 ? "area" : "areas");

    /// <summary>The card whose sort and column settings the options dialog edits.</summary>
    public Model_ReportingPreviewModuleCard? SelectedOptionsModuleCard =>
        SelectedOptionsModuleName switch
        {
            "Dunnage" => DunnagePreviewModuleCard,
            "Volvo" => VolvoPreviewModuleCard,
            _ => ReceivingPreviewModuleCard,
        };

    public bool IsOptionsReceivingSelected
    {
        get => SelectedOptionsModuleName == ReceivingModuleName;
        set
        {
            if (value)
            {
                SelectedOptionsModuleName = ReceivingModuleName;
            }
        }
    }

    public bool IsOptionsDunnageSelected
    {
        get => SelectedOptionsModuleName == "Dunnage";
        set
        {
            if (value)
            {
                SelectedOptionsModuleName = "Dunnage";
            }
        }
    }

    public bool IsOptionsVolvoSelected
    {
        get => SelectedOptionsModuleName == "Volvo";
        set
        {
            if (value)
            {
                SelectedOptionsModuleName = "Volvo";
            }
        }
    }

    partial void OnSelectedOptionsModuleNameChanged(string value)
    {
        _ = value;
        OnPropertyChanged(nameof(SelectedOptionsModuleCard));
        OnPropertyChanged(nameof(IsOptionsReceivingSelected));
        OnPropertyChanged(nameof(IsOptionsDunnageSelected));
        OnPropertyChanged(nameof(IsOptionsVolvoSelected));
    }

    partial void OnReceivingPreviewModuleCardChanged(Model_ReportingPreviewModuleCard? value)
    {
        _ = value;
        OnPropertyChanged(nameof(SelectedOptionsModuleCard));
    }

    partial void OnDunnagePreviewModuleCardChanged(Model_ReportingPreviewModuleCard? value)
    {
        _ = value;
        OnPropertyChanged(nameof(SelectedOptionsModuleCard));
    }

    partial void OnVolvoPreviewModuleCardChanged(Model_ReportingPreviewModuleCard? value)
    {
        _ = value;
        OnPropertyChanged(nameof(SelectedOptionsModuleCard));
    }

    private bool CanGenerateReports() => !IsBusy && GetSelectedModules().Any();

    [RelayCommand(CanExecute = nameof(CanCopyEmail))]
    private async Task CopyEmailFormatAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            ShowStatus("Copying the report text...", InfoBarSeverity.Informational);

            var formatResult = await _reportingService.FormatForEmailAsync(
                IncludedPreviewModuleCards.ToList(),
                ReportDocumentTitle
            );

            if (!formatResult.IsSuccess || formatResult.Data == null)
            {
                ShowStatus(formatResult.ErrorMessage ?? "Could not put the report together", InfoBarSeverity.Error);
                return;
            }

            var clipboardResult = _reportingClipboard.CreateClipboardPackage(formatResult.Data);
            if (!clipboardResult.IsSuccess || clipboardResult.Data == null)
            {
                ShowStatus(
                    clipboardResult.ErrorMessage ?? "Could not copy the report text",
                    InfoBarSeverity.Error
                );
                return;
            }

            Clipboard.SetContent(clipboardResult.Data);
            ShowStatus("Report text copied", InfoBarSeverity.Success);
            _logger.LogInfo("Formatted report copied to clipboard");
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error copying email format: {ex.Message}", ex);
            ShowStatus("Could not copy the report text", InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    private bool CanCopyEmail() => IncludedPreviewModuleCards.Count > 0 && !IsBusy;

    /// <summary>
    /// Suggested file name for the PDF copy of the report.
    /// </summary>
    public string ReportPdfSuggestedFileName =>
        Helper_ReportingPdfFileName.BuildFileName(ReportDocumentTitle);

    /// <summary>
    /// Writes the included report modules to the configured output folder as a PDF, then opens
    /// that folder with the new file selected so the operator can see where it landed.
    /// </summary>
    public async Task<Model_Dao_Result<string>> SaveReportPdfAsync()
    {
        if (IsBusy)
        {
            return Model_Dao_Result_Factory.Failure<string>("The report is already working. Wait for it to finish.");
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            ShowStatus("Saving the PDF...", InfoBarSeverity.Informational);

            var pdfResult = await WriteReportPdfFileAsync();

            if (!pdfResult.IsSuccess || string.IsNullOrWhiteSpace(pdfResult.Data))
            {
                ShowStatus(
                    pdfResult.ErrorMessage ?? "Could not save the PDF.",
                    InfoBarSeverity.Error
                );
                return pdfResult;
            }

            ShowStatus($"PDF saved to {pdfResult.Data}", InfoBarSeverity.Success);
            _logger.LogInfo($"Report PDF saved to {pdfResult.Data}");

            await RevealSavedReportAsync(pdfResult.Data);
            return pdfResult;
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error saving report PDF: {ex.Message}", ex);
            ShowStatus("Could not save the PDF", InfoBarSeverity.Error);

            return Model_Dao_Result_Factory.Failure<string>(
                $"Could not save the PDF: {ex.Message}",
                ex
            );
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    /// <summary>
    /// Opens the folder that holds the saved report. A failure here does not undo the save, so it
    /// only downgrades the status message instead of reporting the whole action as failed.
    /// </summary>
    private async Task RevealSavedReportAsync(string filePath)
    {
        var revealResult = await _reportingOutput.RevealSavedFileAsync(filePath);
        if (!revealResult.IsSuccess)
        {
            ShowStatus(
                $"{revealResult.ErrorMessage} The report is in this folder: {filePath}.",
                InfoBarSeverity.Warning
            );
        }
    }

    /// <summary>
    /// Reports a PDF save failure raised outside the ViewModel, such as by the file picker.
    /// </summary>
    public async Task ReportPdfSaveFailureAsync(Exception exception)
    {
        ArgumentNullException.ThrowIfNull(exception);

        await _logger.LogErrorAsync(
            $"Error preparing the report PDF save: {exception.Message}",
            exception,
            nameof(ViewModel_Reporting_Main)
        );
        ShowStatus($"Could not save the PDF: {exception.Message}", InfoBarSeverity.Error);
    }

    [RelayCommand(CanExecute = nameof(CanCopyToRecipients))]
    private async Task CopyToRecipientsAsync()
    {
        await CopyRecipientsAsync(ToRecipients, "To", "The To addresses were copied");
    }

    [RelayCommand(CanExecute = nameof(CanCopyCcRecipients))]
    private async Task CopyCcRecipientsAsync()
    {
        await CopyRecipientsAsync(CcRecipients, "CC", "The CC addresses were copied");
    }

    [RelayCommand]
    private void OpenOptions()
    {
        IsOptionsOpen = true;
    }

    private async Task CopyRecipientsAsync(
        string recipients,
        string recipientType,
        string successMessage
    )
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            NotifyActionCommands();
            if (string.IsNullOrWhiteSpace(recipients))
            {
                ShowStatus(
                    $"No {recipientType} addresses are set up.",
                    InfoBarSeverity.Warning
                );
                return;
            }

            var dataPackage = new DataPackage();
            dataPackage.SetText(recipients);
            Clipboard.SetContent(dataPackage);
            ShowStatus(successMessage, InfoBarSeverity.Success);
            _logger.LogInfo(successMessage);
        }
        catch (Exception ex)
        {
            _logger.LogError($"Error copying {recipientType} recipients: {ex.Message}", ex);
            ShowStatus($"Could not copy the {recipientType} addresses", InfoBarSeverity.Error);
        }
        finally
        {
            IsBusy = false;
            NotifyActionCommands();
        }
    }

    [RelayCommand]
    private void CloseOptions()
    {
        IsOptionsOpen = false;
    }

    /// <summary>Switches every changeable column on, or off when they are all already on.</summary>
    [RelayCommand]
    private void ToggleAllOptionsColumns()
    {
        var card = SelectedOptionsModuleCard;
        if (card is null)
        {
            return;
        }

        card.SetAllColumnsIncluded(!card.HasAllColumnsIncluded);
    }

    /// <summary>
    /// Puts the options dialog back to its starting state: every row as recorded, the original
    /// row order, and every column that may change switched back on.
    /// </summary>
    [RelayCommand]
    private void ResetOptionsToDefaults()
    {
        SelectedRowDisplayMode = Enum_ReportingPreviewRowDisplayMode.RawRows;
        SelectedOptionsModuleCard?.ResetOptionsToDefaults();
    }

    private IEnumerable<SelectedModuleRequest> GetSelectedModules()
    {
        if (IsReceivingChecked && IsReceivingEnabled)
        {
            yield return new SelectedModuleRequest(
                ReceivingModuleName,
                "Every receiving row for the dates you picked.",
                () =>
                    _reportingService.GetReceivingHistoryAsync(
                        (StartDate ?? DateTimeOffset.Now.AddDays(-7)).DateTime,
                        (EndDate ?? DateTimeOffset.Now).DateTime
                    )
            );
        }

        if (IsDunnageChecked && IsDunnageEnabled)
        {
            yield return new SelectedModuleRequest(
                "Dunnage",
                "Every non-inventoried label for the dates you picked.",
                () =>
                    _reportingService.GetDunnageHistoryAsync(
                        (StartDate ?? DateTimeOffset.Now.AddDays(-7)).DateTime,
                        (EndDate ?? DateTimeOffset.Now).DateTime
                    )
            );
        }

        if (IsVolvoChecked && IsVolvoEnabled)
        {
            yield return new SelectedModuleRequest(
                "Volvo",
                "Every Volvo shipment for the dates you picked.",
                () =>
                    _reportingService.GetVolvoHistoryAsync(
                        (StartDate ?? DateTimeOffset.Now.AddDays(-7)).DateTime,
                        (EndDate ?? DateTimeOffset.Now).DateTime
                    )
            );
        }
    }

    private void BuildPreviewState(
        IEnumerable<Model_ReportSection> sections,
        IEnumerable<Model_ReportSummaryTable> summaryTables
    )
    {
        ClearPreviewCardSubscriptions();
        ReceivingPreviewModuleCard = null;
        DunnagePreviewModuleCard = null;
        VolvoPreviewModuleCard = null;

        var sectionList = sections.Where(section => section.Rows.Count > 0).ToList();
        var summaryTableList = summaryTables.ToList();
        var previewModuleCards = new List<Model_ReportingPreviewModuleCard>();
        var summaryLookup = summaryTableList.ToDictionary(
            table => table.ModuleName,
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var section in sectionList)
        {
            var summaryTable = summaryLookup.TryGetValue(
                section.ModuleName,
                out var matchedSummaryTable
            )
                ? matchedSummaryTable
                : new Model_ReportSummaryTable
                {
                    ModuleName = section.ModuleName,
                    Title = $"{section.ModuleName} Summary",
                };
            var previewModuleCard = CreatePreviewModuleCard(section, summaryTable);
            previewModuleCards.Add(previewModuleCard);
            SetModulePreviewCard(previewModuleCard);
        }

        PreviewSections = new ObservableCollection<Model_ReportSection>(sectionList);
        PreviewSummaryTables = new ObservableCollection<Model_ReportSummaryTable>(summaryTableList);
        PreviewModuleCards = new ObservableCollection<Model_ReportingPreviewModuleCard>(
            previewModuleCards
        );

        RefreshIncludedPreviewModuleCards();

        UpdatePreviewLayout();
        PreviewSummaryTitle = $"Report for {GetDateRangeText()}";
        CopyEmailFormatCommand.NotifyCanExecuteChanged();
    }

    private Model_ReportingPreviewModuleCard CreatePreviewModuleCard(
        Model_ReportSection section,
        Model_ReportSummaryTable summaryTable
    )
    {
        var (accentBackgroundBrush, accentForegroundBrush) = GetModulePreviewBrushes(
            section.ModuleName
        );
        var previewModuleCard = new Model_ReportingPreviewModuleCard
        {
            ModuleName = section.ModuleName,
            CardTitle = $"{section.ModuleName} Report for {GetDateRangeText()}",
            Description = section.Description,
            AccentBackgroundBrush = accentBackgroundBrush,
            AccentForegroundBrush = accentForegroundBrush,
            SummaryTable = summaryTable,
            DetailSection = section,
            IsIncluded = GetModuleCheckedState(section.ModuleName),
            RowDisplayMode = SelectedRowDisplayMode,
        };

        previewModuleCard.InitializeColumns(CreateDetailColumnOptions(section));
        ApplySavedModulePreferences(previewModuleCard);
        previewModuleCard.PropertyChanged += OnPreviewModuleCardPropertyChanged;
        return previewModuleCard;
    }

    private void ApplySavedModulePreferences(Model_ReportingPreviewModuleCard previewModuleCard)
    {
        if (
            !_savedModuleSettings.TryGetValue(previewModuleCard.ModuleName, out var savedSettings)
            || savedSettings is null
        )
        {
            return;
        }

        _isApplyingSavedPreviewSettings = true;
        try
        {
            // Module inclusion is an explicit per-run choice made with the entry page
            // checkboxes; restoring it from saved settings would override that choice.

            if (savedSettings.IncludedColumnKeys is { Count: > 0 })
            {
                var includedKeys = new HashSet<string>(
                    savedSettings.IncludedColumnKeys,
                    StringComparer.Ordinal
                );

                foreach (var column in previewModuleCard.AvailableColumns)
                {
                    if (!column.CanChangeInOptions)
                    {
                        continue;
                    }

                    column.IsIncluded = includedKeys.Contains(column.Key);
                }

                previewModuleCard.RefreshPreviewRows();
            }

            if (
                !string.IsNullOrWhiteSpace(savedSettings.SelectedSortOptionKey)
                && previewModuleCard.SortOptions.Any(option =>
                    string.Equals(
                        option.Key,
                        savedSettings.SelectedSortOptionKey,
                        StringComparison.Ordinal
                    )
                )
            )
            {
                previewModuleCard.SelectedSortOptionKey = savedSettings.SelectedSortOptionKey;
            }

            previewModuleCard.SelectedSortDirection = savedSettings.SelectedSortDirection;
        }
        finally
        {
            _isApplyingSavedPreviewSettings = false;
        }
    }

    private void UpdatePreviewLayout()
    {
        var widestTableWidth = PreviewModuleCards
            .Select(card =>
                Math.Max(card.SummaryTable.TableWidth, Math.Max(card.DetailTableWidth, 720d))
            )
            .DefaultIfEmpty(1260d)
            .Max();

        PreviewCardWidth = Math.Clamp(widestTableWidth + 84d, 1320d, 2200d);
        PreviewTableViewportWidth = Math.Max(PreviewCardWidth - 48d, 1240d);
    }

    private static List<Model_ReportingPreviewColumnOption> CreateDetailColumnOptions(
        Model_ReportSection section
    )
    {
        var candidateColumns = new List<Model_ReportingPreviewColumnOption>();
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.DisplayPo), "PO / Line", 180d));
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.PONumber), "PO Number", 140d));
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.POLineNumber), "PO Line #", 110d));
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.DisplayPartOrDunnage),
                "Part / Non-Inventoried Labels",
                220d,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.PartNumber), "Part Number", 170d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.PartDescription), "Part Description", 240d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DunnageType), "Non-Inventoried Type", 180d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.SpecsCombined), "Specs Combined", 260d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayQuantity), "Quantity", 110d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.Quantity), "Raw Quantity", 120d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.WeightLbs), "Weight Lbs", 110d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.HeatLotNumber), "Heat/Lot", 140d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.CreatedDate), "Created Date", 120d)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayCreatedAt), "Created At", 170d)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayTransactionDate), "Transaction Date", 140d)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.EmployeeNumber), "Employee", 120d)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.CreatedByUsername), "Created By", 160d)
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.UserId), "User ID", 170d));
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.ShipmentNumber), "Shipment #", 120d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.ReceiverNumber), "Receiver #", 120d)
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.Status), "Status", 130d));
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.PartCount), "Part Count", 110d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayLocation), "Location", 170d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.VendorName), "Vendor", 220d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayNotes), "Notes", 240d, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.LoadNumber), "Load #", 100d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.LabelNumber), "Label #", 100d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.DisplayLoadsOrSkids),
                "Loads / Skids",
                130d,
                false,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayUnitsPerSkid), "Units Per Skid", 170d, true)
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.PackagesPerLoad),
                "Packages/Load",
                130d,
                false,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.PackageTypeName), "Package Type", 140d, true)
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.WeightPerPackage),
                "Weight/Package",
                140d,
                false,
                true
            )
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.PoStatus), "PO Status", 130d));
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.DisplayPoDueDate), "PO Due Date", 140d)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.QtyOrdered), "Qty Ordered", 130d, false, true)
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.UnitOfMeasure), "UOM", 90d));
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.RemainingQuantity),
                "Remaining Qty",
                140d,
                false,
                true
            )
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.IsNonPOItem), "Non-PO", 90d));
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.IsQualityHoldRequired),
                "Quality Hold Required",
                170d
            )
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.IsQualityHoldAcknowledged),
                "Quality Hold Ack",
                150d
            )
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.QualityHoldRestrictionType),
                "Quality Hold Type",
                180d,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.PartSkidTotal),
                "Part Skid Total",
                140d,
                false,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.CoilsOnSkid), "Coils/Skid", 110d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.QuantityPerSkid), "Qty/Skid", 110d, false, true)
        );
        candidateColumns.Add(
            CreateColumn(
                nameof(Model_ReportRow.ReceivedSkidCount),
                "Received Skids",
                130d,
                false,
                true
            )
        );
        candidateColumns.Add(
            CreateColumn(nameof(Model_ReportRow.SourceModule), "Source Module", 130d)
        );
        candidateColumns.Add(CreateColumn(nameof(Model_ReportRow.Id), "ID", 150d));

        var sectionRows = section.Rows.ToList();
        var removedKeys = GetRemovedPreviewColumnKeys(section.ModuleName);

        var availableColumns = candidateColumns
            .Where(column => SectionHasDataForColumn(sectionRows, column.Key))
            .Where(column => !removedKeys.Contains(column.Key))
            .ToList();

        foreach (var availableColumn in availableColumns)
        {
            availableColumn.IsIncluded = true;
        }

        return availableColumns;
    }

    private static HashSet<string> GetRemovedPreviewColumnKeys(string moduleName)
    {
        return moduleName switch
        {
            ReceivingModuleName => new HashSet<string>(StringComparer.Ordinal)
            {
                nameof(Model_ReportRow.DisplayPo),
                nameof(Model_ReportRow.POLineNumber),
                nameof(Model_ReportRow.DisplayPartOrDunnage),
                nameof(Model_ReportRow.DisplayCreatedAt),
                nameof(Model_ReportRow.DisplayTransactionDate),
                nameof(Model_ReportRow.PartDescription),
                nameof(Model_ReportRow.Quantity),
                nameof(Model_ReportRow.WeightLbs),
                nameof(Model_ReportRow.CreatedByUsername),
                nameof(Model_ReportRow.UserId),
                nameof(Model_ReportRow.VendorName),
                nameof(Model_ReportRow.LoadNumber),
                nameof(Model_ReportRow.LabelNumber),
                nameof(Model_ReportRow.DisplayUnitsPerSkid),
                nameof(Model_ReportRow.PackagesPerLoad),
                nameof(Model_ReportRow.PackageTypeName),
                nameof(Model_ReportRow.WeightPerPackage),
                nameof(Model_ReportRow.PoStatus),
                nameof(Model_ReportRow.DisplayPoDueDate),
                nameof(Model_ReportRow.QtyOrdered),
                nameof(Model_ReportRow.UnitOfMeasure),
                nameof(Model_ReportRow.RemainingQuantity),
                nameof(Model_ReportRow.IsNonPOItem),
                nameof(Model_ReportRow.IsQualityHoldRequired),
                nameof(Model_ReportRow.IsQualityHoldAcknowledged),
                nameof(Model_ReportRow.PartSkidTotal),
                nameof(Model_ReportRow.SourceModule),
                nameof(Model_ReportRow.Id),
            },
            "Dunnage" => new HashSet<string>(StringComparer.Ordinal)
            {
                nameof(Model_ReportRow.DisplayPartOrDunnage),
                nameof(Model_ReportRow.Quantity),
                nameof(Model_ReportRow.DisplayCreatedAt),
                nameof(Model_ReportRow.CreatedByUsername),
                nameof(Model_ReportRow.IsNonPOItem),
                nameof(Model_ReportRow.IsQualityHoldRequired),
                nameof(Model_ReportRow.IsQualityHoldAcknowledged),
                nameof(Model_ReportRow.SourceModule),
                nameof(Model_ReportRow.Id),
            },
            "Volvo" => new HashSet<string>(StringComparer.Ordinal)
            {
                nameof(Model_ReportRow.DisplayPo),
                nameof(Model_ReportRow.DisplayPartOrDunnage),
                nameof(Model_ReportRow.Quantity),
                nameof(Model_ReportRow.DisplayCreatedAt),
                nameof(Model_ReportRow.ShipmentNumber),
                nameof(Model_ReportRow.DisplayUnitsPerSkid),
                nameof(Model_ReportRow.IsNonPOItem),
                nameof(Model_ReportRow.IsQualityHoldRequired),
                nameof(Model_ReportRow.IsQualityHoldAcknowledged),
                nameof(Model_ReportRow.QuantityPerSkid),
                nameof(Model_ReportRow.SourceModule),
                nameof(Model_ReportRow.Id),
            },
            _ => new HashSet<string>(StringComparer.Ordinal),
        };
    }

    private static bool SectionHasDataForColumn(IEnumerable<Model_ReportRow> rows, string columnKey)
    {
        return rows.Any(row => !string.IsNullOrWhiteSpace(row.GetColumnValue(columnKey)));
    }

    private static Model_ReportingPreviewColumnOption CreateColumn(
        string key,
        string header,
        double width,
        bool wrapText = false,
        bool isNumeric = false
    )
    {
        return new Model_ReportingPreviewColumnOption
        {
            Key = key,
            Header = header,
            Width = width,
            WrapText = wrapText,
            IsNumeric = isNumeric,
            IsIncluded = false,
        };
    }

    private string GetDateRangeText()
    {
        var start = StartDate ?? DateTimeOffset.Now.AddDays(-7);
        var end = EndDate ?? DateTimeOffset.Now;
        return start.Date == end.Date ? $"{start:M/d/yyyy}" : $"{start:M/d/yyyy} - {end:M/d/yyyy}";
    }

    private void OnPreviewModuleCardPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (
            _isApplyingSavedPreviewSettings
            || sender is not Model_ReportingPreviewModuleCard previewModuleCard
        )
        {
            return;
        }

        if (
            e.PropertyName
            is nameof(Model_ReportingPreviewModuleCard.IsIncluded)
                or nameof(Model_ReportingPreviewModuleCard.SelectedSortOptionKey)
                or nameof(Model_ReportingPreviewModuleCard.SelectedSortDirection)
                or nameof(Model_ReportingPreviewModuleCard.DetailTableWidth)
        )
        {
            _ = PersistPreviewSettingsAsync();
        }

        if (e.PropertyName == nameof(Model_ReportingPreviewModuleCard.IsIncluded))
        {
            SyncMainModuleSelection(previewModuleCard.ModuleName, previewModuleCard.IsIncluded);

            RefreshIncludedPreviewModuleCards();
        }

        if (e.PropertyName == nameof(Model_ReportingPreviewModuleCard.DetailTableWidth))
        {
            UpdatePreviewLayout();
            CopyEmailFormatCommand.NotifyCanExecuteChanged();
        }
    }

    private void RefreshIncludedPreviewModuleCards()
    {
        IncludedPreviewModuleCards = new ObservableCollection<Model_ReportingPreviewModuleCard>(
            PreviewModuleCards.Where(card => card.IsIncluded)
        );

        HasIncludedPreviewModuleCards = IncludedPreviewModuleCards.Count > 0;
        NotifyModulePreviewCardStateChanged();
        CopyEmailFormatCommand.NotifyCanExecuteChanged();
    }

    private void SetModulePreviewCard(Model_ReportingPreviewModuleCard previewModuleCard)
    {
        switch (previewModuleCard.ModuleName)
        {
            case ReceivingModuleName:
                ReceivingPreviewModuleCard = previewModuleCard;
                break;
            case "Dunnage":
                DunnagePreviewModuleCard = previewModuleCard;
                break;
            case "Volvo":
                VolvoPreviewModuleCard = previewModuleCard;
                break;
        }

        NotifyModulePreviewCardStateChanged();
    }

    private void ApplySelectedRowDisplayModeToPreviewCards()
    {
        foreach (var previewModuleCard in PreviewModuleCards)
        {
            previewModuleCard.RowDisplayMode = SelectedRowDisplayMode;
        }
    }

    private void NotifyModulePreviewCardStateChanged()
    {
        OnPropertyChanged(nameof(HasReceivingPreviewModuleCard));
        OnPropertyChanged(nameof(HasDunnagePreviewModuleCard));
        OnPropertyChanged(nameof(HasVolvoPreviewModuleCard));
        OnPropertyChanged(nameof(HasReceivingIncludedPreviewModuleCard));
        OnPropertyChanged(nameof(HasDunnageIncludedPreviewModuleCard));
        OnPropertyChanged(nameof(HasVolvoIncludedPreviewModuleCard));
    }

    private void ClearPreviewCardSubscriptions()
    {
        foreach (var previewModuleCard in PreviewModuleCards)
        {
            previewModuleCard.PropertyChanged -= OnPreviewModuleCardPropertyChanged;
            previewModuleCard.DetachColumnHandlers();
        }
    }

    private static (
        SolidColorBrush AccentBackgroundBrush,
        SolidColorBrush AccentForegroundBrush
    ) GetModulePreviewBrushes(string moduleName)
    {
        return moduleName switch
        {
            ReceivingModuleName => (
                new SolidColorBrush(ColorHelper.FromArgb(255, 11, 97, 87)),
                new SolidColorBrush(Colors.White)
            ),
            "Dunnage" => (
                new SolidColorBrush(ColorHelper.FromArgb(255, 138, 94, 0)),
                new SolidColorBrush(Colors.White)
            ),
            "Volvo" => (
                new SolidColorBrush(ColorHelper.FromArgb(255, 30, 79, 122)),
                new SolidColorBrush(Colors.White)
            ),
            _ => (
                new SolidColorBrush(ColorHelper.FromArgb(255, 74, 85, 104)),
                new SolidColorBrush(Colors.White)
            ),
        };
    }

    private bool GetModuleCheckedState(string moduleName)
    {
        return moduleName switch
        {
            ReceivingModuleName => IsReceivingChecked,
            "Dunnage" => IsDunnageChecked,
            "Volvo" => IsVolvoChecked,
            _ => true,
        };
    }

    private void SyncMainModuleSelection(string moduleName, bool isIncluded)
    {
        if (_isSynchronizingModuleSelections)
        {
            return;
        }

        _isSynchronizingModuleSelections = true;

        try
        {
            switch (moduleName)
            {
                case ReceivingModuleName:
                    IsReceivingChecked = isIncluded;
                    break;
                case "Dunnage":
                    IsDunnageChecked = isIncluded;
                    break;
                case "Volvo":
                    IsVolvoChecked = isIncluded;
                    break;
            }
        }
        finally
        {
            _isSynchronizingModuleSelections = false;
        }
    }

    private void SyncPreviewModuleSelection(string moduleName, bool isIncluded)
    {
        if (_isSynchronizingModuleSelections)
        {
            return;
        }

        var previewModuleCard = PreviewModuleCards.FirstOrDefault(card =>
            card.ModuleName.Equals(moduleName, StringComparison.OrdinalIgnoreCase)
        );
        if (previewModuleCard is null || previewModuleCard.IsIncluded == isIncluded)
        {
            return;
        }

        _isSynchronizingModuleSelections = true;

        try
        {
            previewModuleCard.IsIncluded = isIncluded;
        }
        finally
        {
            _isSynchronizingModuleSelections = false;
        }

        RefreshIncludedPreviewModuleCards();
    }

    private void ResetAvailabilityState()
    {
        ReceivingCount = 0;
        DunnageCount = 0;
        VolvoCount = 0;
        IsReceivingEnabled = false;
        IsDunnageEnabled = false;
        IsVolvoEnabled = false;
        IsReceivingChecked = false;
        IsDunnageChecked = false;
        IsVolvoChecked = false;
        ToRecipients = string.Empty;
        CcRecipients = string.Empty;
        NotifyActionCommands();
    }

    private void ClearPreviewState()
    {
        ClearPreviewCardSubscriptions();
        PreviewSections = [];
        PreviewSummaryTables = [];
        PreviewModuleCards = [];
        IncludedPreviewModuleCards = [];
        ReceivingPreviewModuleCard = null;
        DunnagePreviewModuleCard = null;
        VolvoPreviewModuleCard = null;
        PreviewSummaryTitle = string.Empty;
        PreviewCardWidth = 1320d;
        PreviewTableViewportWidth = 1260d;
        HasIncludedPreviewModuleCards = false;
        IsOptionsOpen = false;
        ToRecipients = string.Empty;
        CcRecipients = string.Empty;
        NotifyModulePreviewCardStateChanged();
        NotifyActionCommands();
    }

    private void ResetForDateRangeChange()
    {
        // Clear the preview first so the availability reset cannot push stale card
        // selections (and persist them as excluded modules) before the cards go away.
        ClearPreviewState();
        ResetAvailabilityState();
        ShowStatus(
            "Dates changed. Check these dates again to refresh the totals.",
            InfoBarSeverity.Informational
        );
    }

    private void ApplyDateRangePreset(string preset)
    {
        var today = DateTimeOffset.Now.Date;
        var startDate = preset switch
        {
            YesterdayDateRangePreset => today.AddDays(-1),
            TodayDateRangePreset => today,
            ThisWeekDateRangePreset => GetStartOfWeek(today),
            _ => StartDate?.Date ?? DateTime.Today.AddDays(-7),
        };

        var endDate = preset == YesterdayDateRangePreset ? today.AddDays(-1) : today;

        _isApplyingDateRangePreset = true;
        _suppressDateRangeReset = true;

        try
        {
            StartDate = startDate;
            EndDate = endDate;
        }
        finally
        {
            _suppressDateRangeReset = false;
            _isApplyingDateRangePreset = false;
        }

        ResetForDateRangeChange();
    }

    private static DateTimeOffset GetStartOfWeek(DateTimeOffset value)
    {
        var currentDate = value.Date;
        var firstDayOfWeek = CultureInfo.CurrentCulture.DateTimeFormat.FirstDayOfWeek;
        var delta = ((int)currentDate.DayOfWeek - (int)firstDayOfWeek + 7) % 7;
        return currentDate.AddDays(-delta);
    }

    private void NotifyActionCommands()
    {
        GenerateReportsCommand.NotifyCanExecuteChanged();
        CopyEmailFormatCommand.NotifyCanExecuteChanged();
        CopyToRecipientsCommand.NotifyCanExecuteChanged();
        CopyCcRecipientsCommand.NotifyCanExecuteChanged();
    }

    partial void OnToRecipientsChanged(string value)
    {
        CopyToRecipientsCommand.NotifyCanExecuteChanged();
    }

    partial void OnCcRecipientsChanged(string value)
    {
        CopyCcRecipientsCommand.NotifyCanExecuteChanged();
    }

    private bool CanCopyToRecipients() =>
        CanCopyEmail() && !string.IsNullOrWhiteSpace(ToRecipients);

    private bool CanCopyCcRecipients() =>
        CanCopyEmail() && !string.IsNullOrWhiteSpace(CcRecipients);

    private async Task RefreshRecipientCacheAsync()
    {
        try
        {
            var toResult = await _recipientSettings.GetFormattedRecipientsAsync("To");
            var ccResult = await _recipientSettings.GetFormattedRecipientsAsync("CC");

            ToRecipients = toResult.IsSuccess
                ? toResult.Data?.Trim() ?? string.Empty
                : string.Empty;
            CcRecipients = ccResult.IsSuccess
                ? ccResult.Data?.Trim() ?? string.Empty
                : string.Empty;
        }
        catch (Exception ex)
        {
            ToRecipients = string.Empty;
            CcRecipients = string.Empty;
            _logger.LogError($"Error loading cached email recipients: {ex.Message}", ex);
        }
    }

    partial void OnStartDateChanged(DateTimeOffset? value)
    {
        if (value is null)
        {
            return;
        }

        if (!_isApplyingDateRangePreset && SelectedDateRangePreset != CustomDateRangePreset)
        {
            SelectedDateRangePreset = CustomDateRangePreset;
        }

        if (_suppressDateRangeReset)
        {
            return;
        }

        ResetForDateRangeChange();
    }

    partial void OnEndDateChanged(DateTimeOffset? value)
    {
        if (value is null)
        {
            return;
        }

        if (!_isApplyingDateRangePreset && SelectedDateRangePreset != CustomDateRangePreset)
        {
            SelectedDateRangePreset = CustomDateRangePreset;
        }

        if (_suppressDateRangeReset)
        {
            return;
        }

        ResetForDateRangeChange();
    }

    partial void OnSelectedDateRangePresetChanged(string value)
    {
        if (_isApplyingDateRangePreset || value == CustomDateRangePreset)
        {
            return;
        }

        ApplyDateRangePreset(value);
    }

    partial void OnIsReceivingEnabledChanged(bool value)
    {
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnIsDunnageEnabledChanged(bool value)
    {
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnIsVolvoEnabledChanged(bool value)
    {
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnIsReceivingCheckedChanged(bool value)
    {
        SyncPreviewModuleSelection(ReceivingModuleName, value);
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnIsDunnageCheckedChanged(bool value)
    {
        SyncPreviewModuleSelection("Dunnage", value);
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnIsVolvoCheckedChanged(bool value)
    {
        SyncPreviewModuleSelection("Volvo", value);
        GenerateReportsCommand.NotifyCanExecuteChanged();
        SyncSelectAllFromAreas();
    }

    partial void OnReceivingCountChanged(int value) => NotifySelectionSummaryChanged();

    partial void OnDunnageCountChanged(int value) => NotifySelectionSummaryChanged();

    partial void OnVolvoCountChanged(int value) => NotifySelectionSummaryChanged();

    partial void OnPreviewSectionsChanged(ObservableCollection<Model_ReportSection> value)
    {
        _ = value;
        OnPropertyChanged(nameof(HeaderStepBarIndex));
    }

    /// <summary>Ticks or unticks every area that has records, from the toolbar toggle.</summary>
    partial void OnIsAllSelectedChanged(bool value)
    {
        if (_isSyncingSelectAll)
        {
            return;
        }

        if (!IsReceivingEnabled && !IsDunnageEnabled && !IsVolvoEnabled)
        {
            _isSyncingSelectAll = true;
            IsAllSelected = false;
            _isSyncingSelectAll = false;
            return;
        }

        _isSyncingSelectAll = true;

        if (IsReceivingEnabled)
        {
            IsReceivingChecked = value;
        }

        if (IsDunnageEnabled)
        {
            IsDunnageChecked = value;
        }

        if (IsVolvoEnabled)
        {
            IsVolvoChecked = value;
        }

        _isSyncingSelectAll = false;
        NotifySelectionSummaryChanged();
    }

    private void SyncSelectAllFromAreas()
    {
        if (!_isSyncingSelectAll)
        {
            var allSelected =
                (!IsReceivingEnabled || IsReceivingChecked)
                && (!IsDunnageEnabled || IsDunnageChecked)
                && (!IsVolvoEnabled || IsVolvoChecked);

            _isSyncingSelectAll = true;
            IsAllSelected = allSelected;
            _isSyncingSelectAll = false;
        }

        NotifySelectionSummaryChanged();
    }

    private void NotifySelectionSummaryChanged()
    {
        OnPropertyChanged(nameof(TotalSelectedRecords));
        OnPropertyChanged(nameof(SelectedAreaCount));
        OnPropertyChanged(nameof(TotalSelectedSummary));
    }

    partial void OnSelectedRowDisplayModeChanged(Enum_ReportingPreviewRowDisplayMode value)
    {
        ApplySelectedRowDisplayModeToPreviewCards();
        OnPropertyChanged(nameof(SelectedRowDisplayModeOption));
        OnPropertyChanged(nameof(SelectedRowDisplayModeExplanation));
        OnPropertyChanged(nameof(IsRawRowsMode));
        OnPropertyChanged(nameof(IsUniquePartNumbersEntireDateRangeMode));
        OnPropertyChanged(nameof(IsUniquePartNumbersAndLotNumbersEntireDateRangeMode));
        OnPropertyChanged(nameof(IsUniquePartNumbersPerDayMode));
        OnPropertyChanged(nameof(IsUniquePartNumbersAndLotNumbersPerDayMode));

        if (!_isApplyingSavedPreviewSettings)
        {
            _ = PersistPreviewSettingsAsync();
        }
    }

    private async Task LoadPreviewSettingsAsync()
    {
        try
        {
            var settings = await _reportingSettings.GetPreviewSettingsAsync();

            _savedModuleSettings =
                settings.ModuleSettings
                ?? new Dictionary<string, Model_ReportingPreviewModuleSettings>(
                    StringComparer.OrdinalIgnoreCase
                );

            _isApplyingSavedPreviewSettings = true;
            SelectedRowDisplayMode = settings.RowDisplayMode;
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to load reporting preview settings: {ex.Message}");
        }
        finally
        {
            _isApplyingSavedPreviewSettings = false;
        }
    }

    private async Task PersistPreviewSettingsAsync()
    {
        // A single options change raises several card and display-mode events; coalesce them into
        // one write per distinct settings snapshot so the database gets one audit row per change.
        if (_isPersistingPreviewSettings)
        {
            _hasPendingPreviewSettingsPersist = true;
            return;
        }

        _isPersistingPreviewSettings = true;
        try
        {
            do
            {
                _hasPendingPreviewSettingsPersist = false;

                var settings = BuildCurrentPreviewSettings();
                var signature = JsonSerializer.Serialize(settings);
                if (
                    string.Equals(
                        signature,
                        _lastPersistedPreviewSettingsJson,
                        StringComparison.Ordinal
                    )
                )
                {
                    continue;
                }

                var saveResult = await _reportingSettings.SavePreviewSettingsAsync(settings);
                if (saveResult.IsSuccess)
                {
                    _lastPersistedPreviewSettingsJson = signature;
                }
                else
                {
                    _logger.LogWarning(
                        $"Failed to save reporting preview settings: {saveResult.ErrorMessage}"
                    );
                }
            } while (_hasPendingPreviewSettingsPersist);
        }
        catch (Exception ex)
        {
            _logger.LogWarning($"Failed to save reporting preview settings: {ex.Message}");
        }
        finally
        {
            _isPersistingPreviewSettings = false;
        }
    }

    private Model_ReportingPreviewSettings BuildCurrentPreviewSettings()
    {
        var moduleSettings = new Dictionary<string, Model_ReportingPreviewModuleSettings>(
            _savedModuleSettings,
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var previewModuleCard in PreviewModuleCards)
        {
            moduleSettings[previewModuleCard.ModuleName] = new Model_ReportingPreviewModuleSettings
            {
                IsIncluded = previewModuleCard.IsIncluded,
                SelectedSortOptionKey = previewModuleCard.SelectedSortOptionKey,
                SelectedSortDirection = previewModuleCard.SelectedSortDirection,
                IncludedColumnKeys = previewModuleCard
                    .AvailableColumns.Where(column => column.IsIncluded)
                    .Select(column => column.Key)
                    .ToList(),
            };
        }

        _savedModuleSettings = moduleSettings;

        return new Model_ReportingPreviewSettings
        {
            RowDisplayMode = SelectedRowDisplayMode,
            ModuleSettings = moduleSettings,
        };
    }

    private sealed record SelectedModuleRequest(
        string ModuleName,
        string Description,
        Func<Task<Model_Dao_Result<List<Model_ReportRow>>>> FetchDataAsync
    );

    /// <summary>
    /// Prints from the strip: the surface's own print action, so the one control is where an operator prints
    /// from and the strip is where the outcome is read.
    /// </summary>
    /// <returns>The job's result.</returns>
    private Task<Model_PrintJobResult> PrintFromControlAsync() => SaveAndPrintReportPdfAsync();
}