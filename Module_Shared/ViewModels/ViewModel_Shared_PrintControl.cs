using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Services;
using MTM_Receiving_Application.Module_Shared.Settings;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The one print control every surface hosts: the ordinary print, the preview, a label the surface
/// prints itself, and the LABELVIEW fallback a label still has. One flag guards one job at a time, the
/// job that went out is kept for <c>Print again</c>, and the strip is the one result report (FR-011,
/// FR-054, FR-057, FR-058, FR-059, FR-070, FR-071, FR-072).
/// </summary>
public partial class ViewModel_Shared_PrintControl : ObservableObject
{
    /// <summary>The ordinary print, which reaches the preview once the launcher is registered.</summary>
    public const string PrintActionKey = "print";

    /// <summary>Show the document without sending it.</summary>
    public const string PreviewActionKey = "preview";

    /// <summary>Hand the job to LABELVIEW, for a label with no native layout yet.</summary>
    public const string LabelViewFallbackActionKey = "labelview";

    /// <summary>
    /// The printing help topic, opened by key so every host reaches it without its own button (FR-060).
    /// </summary>
    public const string PrintingHelpKey = "Printing.PrintControl";

    private readonly IService_SharedPrintPreviewLauncher? _launcher;
    private readonly Func<Model_PrintPreviewRequest>? _buildRequest;
    private readonly Func<string, Task>? _labelViewFallback;
    private readonly Func<Task<Model_PrintJobResult>>? _printAction;
    private readonly IService_SharedPrintSettings? _settings;
    private readonly Func<string, Task>? _surfaceAction;
    private readonly Module_Core.Contracts.Services.IService_Help? _help;
    private readonly IService_SharedPrintWindowLauncher _windowLauncher;
    private Model_PrintPreviewRequest? _retainedRequest;

    /// <summary>
    /// Creates the control for one surface.
    /// </summary>
    /// <param name="printTypeKey">The print type the surface prints as, which decides paper and controls.</param>
    /// <param name="scopeName">What the surface will print, in the operator's words, for example <c>This receipt</c>.</param>
    /// <param name="scopeCount">How many records that scope holds right now.</param>
    /// <param name="buildRequest">Builds the job when the operator asks for one; the surface owns the document.</param>
    /// <param name="launcher">The one preview; absent until it is registered, and the preview item is absent with it.</param>
    /// <param name="labelViewFallback">Runs the LABELVIEW path for a label that has no native layout yet.</param>
    /// <param name="labelKey">The label this surface prints, when it prints one, so its fallback is offered by name.</param>
    /// <param name="surfaceItems">The actions this surface adds, such as printing its mini label.</param>
    /// <param name="help">The help service, which opens the printing topic by key.</param>
    /// <param name="printAction">
    /// How this surface prints before the launcher is registered; its result feeds the same strip. Once
    /// the launcher is registered the surface passes <paramref name="buildRequest"/> instead, and repeat
    /// and single-label replacement become available.
    /// </param>
    /// <param name="surfaceAction">Runs one of the surface's own menu items, named by its action key.</param>
    /// <param name="primaryLabel">The wording on the button itself, when the surface's own action is the ordinary one.</param>
    /// <param name="settings">
    /// The one setup store, which the strip writes to when the operator takes the printer's own defaults
    /// for a saved setup that no longer applies (FR-062).
    /// </param>
    /// <param name="requesterPage">
    /// The page this surface's print window opens on, when its own page differs from its print type's.
    /// A surface that prints cards says so; everything else follows the print type.
    /// </param>
    /// <param name="windowLauncher">The one print window, replaced in a test so no window is opened.</param>
    public ViewModel_Shared_PrintControl(
        string printTypeKey,
        string scopeName,
        int scopeCount,
        Func<Model_PrintPreviewRequest>? buildRequest = null,
        IService_SharedPrintPreviewLauncher? launcher = null,
        Func<string, Task>? labelViewFallback = null,
        string? labelKey = null,
        IReadOnlyList<Model_PrintControlItem>? surfaceItems = null,
        Module_Core.Contracts.Services.IService_Help? help = null,
        Func<Task<Model_PrintJobResult>>? printAction = null,
        Func<string, Task>? surfaceAction = null,
        string? primaryLabel = null,
        IService_SharedPrintSettings? settings = null,
        Enum_PrintWindowPage? requesterPage = null,
        IService_SharedPrintWindowLauncher? windowLauncher = null
    )
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(printTypeKey);

        PrimaryLabel = string.IsNullOrWhiteSpace(primaryLabel) ? "Print" : primaryLabel.Trim();
        PrintType = PrintTypeCatalog.Get(printTypeKey);
        ScopeName = string.IsNullOrWhiteSpace(scopeName) ? "This job" : scopeName.Trim();
        ScopeCount = Math.Max(0, scopeCount);
        _buildRequest = buildRequest;
        _launcher = launcher;
        _labelViewFallback = labelViewFallback;
        _help = help;
        _printAction = printAction;
        _surfaceAction = surfaceAction;
        _settings = settings;
        _windowLauncher = windowLauncher ?? new Service_SharedPrintWindowLauncher();
        RequesterPage = requesterPage ?? DefaultRequesterPage(PrintType);
        MenuItems = BuildMenu(surfaceItems, labelKey);
    }

    /// <summary>Updates the scope's count as the surface's queue changes.</summary>
    /// <param name="scopeCount">How many records the scope holds now.</param>
    public void UpdateScope(int scopeCount)
    {
        ScopeCount = Math.Max(0, scopeCount);
        OnPropertyChanged(nameof(ScopeCount));
        OnPropertyChanged(nameof(ScopeText));
        OnPropertyChanged(nameof(ScopeVisibility));
    }

    /// <summary>
    /// Offers or withdraws one of the surface's own choices as the job it describes changes.
    /// </summary>
    /// <remarks>
    /// A surface only learns some of what it can print after the job is known — a receipt whose part
    /// needs a lot code grows a card page, and one whose part does not must not show the choice at all.
    /// The choice is kept in the order the surface declared, with the fallbacks last.
    /// </remarks>
    /// <param name="item">The choice to offer, or to withdraw, named by its action key.</param>
    /// <param name="isOffered"><c>true</c> to offer it, <c>false</c> to withdraw it.</param>
    public void SetSurfaceItem(Model_PrintControlItem item, bool isOffered)
    {
        ArgumentNullException.ThrowIfNull(item);

        var existing = MenuItems.FirstOrDefault(candidate =>
            string.Equals(candidate.ActionKey, item.ActionKey, StringComparison.Ordinal)
        );

        if (!isOffered)
        {
            if (existing is not null)
            {
                MenuItems.Remove(existing);
            }

            return;
        }

        if (existing is not null)
        {
            var index = MenuItems.IndexOf(existing);

            if (!Equals(existing, item))
            {
                MenuItems[index] = item;
            }

            return;
        }

        var insertAt = MenuItems.Count;

        for (var index = 0; index < MenuItems.Count; index++)
        {
            if (MenuItems[index].IsFallback)
            {
                insertAt = index;
                break;
            }
        }

        MenuItems.Insert(insertAt, item);
    }

    /// <summary>Opens the printing help topic, the same one the Printing settings page shows.</summary>
    /// <returns>A task that completes when the topic has been asked for.</returns>
    public async Task OpenHelpAsync()
    {
        if (_help is null)
        {
            return;
        }

        await _help.ShowHelpAsync(PrintingHelpKey);
    }

    /// <summary>The print type this surface prints as.</summary>
    public Model_PrintTypeDefinition PrintType { get; }

    /// <summary>
    /// The page this surface's print window opens on. It follows what asked for the print, never the
    /// content of a job: a receipt opens labels, a board opens a document, a card run opens cards.
    /// </summary>
    public Enum_PrintWindowPage RequesterPage { get; }

    /// <summary>The pages this requester's install of the print window offers, its own page first.</summary>
    /// <remarks>
    /// Read when the window opens rather than fixed when the control is built, because a surface can
    /// offer another kind of print later: a receipt that turns out to need lot code cards adds the card
    /// page to the same window.
    /// </remarks>
    public IReadOnlyList<Model_PrintWindowPageDefinition> WindowPages =>
        BuildWindowPages(RequesterPage, MenuItems);

    /// <summary>What the print window calls itself for this surface.</summary>
    public string WindowTitle => $"{PrimaryLabel} · {ScopeName}";

    /// <summary>
    /// Opens the one print window on this surface's page, where the job is chosen, sent, repeated and
    /// explained without any of that borrowing space from the page the operator is working in.
    /// </summary>
    /// <returns>A task that completes when the window has been closed.</returns>
    public Task OpenWindowAsync() => _windowLauncher.ShowAsync(this);

    /// <summary>
    /// Reads the setup this print type will use, so a page can show it back before a job is sent.
    /// </summary>
    /// <returns>The saved setup, or <c>null</c> when the surface was given no setup store.</returns>
    public async Task<Model_PrintSetup?> ReadSetupAsync() =>
        _settings is null ? null : await _settings.GetAsync(PrintType.Key);

    /// <summary>The wording on the button itself.</summary>
    public string PrimaryLabel { get; }

    /// <summary>What the surface prints, in the operator's words.</summary>
    public string ScopeName { get; }

    /// <summary>How many records that scope holds.</summary>
    public int ScopeCount { get; private set; }

    /// <summary>The scope and its count, as the surface shows them beside the action.</summary>
    public string ScopeText => $"{ScopeName} ({ScopeCount})";

    /// <summary>Whether the scope is worth the space it takes beside the button.</summary>
    public Microsoft.UI.Xaml.Visibility ScopeVisibility =>
        string.IsNullOrWhiteSpace(ScopeText)
            ? Microsoft.UI.Xaml.Visibility.Collapsed
            : Microsoft.UI.Xaml.Visibility.Visible;

    /// <summary>The choices the control offers, the primary action first.</summary>
    public ObservableCollection<Model_PrintControlItem> MenuItems { get; }

    /// <summary>
    /// True from the moment a job starts until its outcome is known. The action is disabled while it is
    /// set, so a second activation cannot submit a second job (FR-070).
    /// </summary>
    [ObservableProperty]
    private bool _isPrintActive;

    /// <summary>What the surface shows while a job is active, so the disabled state has a reason.</summary>
    public string BusyText => "A print job is active.";

    /// <summary>The operator's sentence for the last job.</summary>
    [ObservableProperty]
    private string _resultText = string.Empty;

    /// <summary>True once there is a result to show.</summary>
    [ObservableProperty]
    private bool _hasResult;

    /// <summary>True when the last job was sent, so it can be repeated.</summary>
    [ObservableProperty]
    private bool _canPrintAgain;

    /// <summary>The last job's result, kept so its detail can be read after the sentence is shown.</summary>
    private Model_PrintJobResult? _lastResult;

    /// <summary>True while the diagnostic detail behind the strip is open.</summary>
    [ObservableProperty]
    private bool _isDetailsOpen;

    /// <summary>Which page of the retained job the single-label replacement reprints, counted from one.</summary>
    [ObservableProperty]
    private double _singleLabelNumber = 1;

    /// <summary>Whether the control's action can run now.</summary>
    public bool IsActionEnabled => !IsPrintActive;

    /// <summary>Whether the result strip is worth the space it takes.</summary>
    public Microsoft.UI.Xaml.Visibility ResultVisibility =>
        HasResult ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Whether the "a job is active" line is shown.</summary>
    public Microsoft.UI.Xaml.Visibility BusyVisibility =>
        IsPrintActive ? Microsoft.UI.Xaml.Visibility.Visible : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Whether repeating the last job is offered.</summary>
    public Microsoft.UI.Xaml.Visibility PrintAgainVisibility =>
        CanPrintAgain
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>Whether there is a diagnostic detail to show.</summary>
    public bool CanShowDetails => _lastResult is not null;

    /// <summary>Whether the Details button is offered.</summary>
    public Microsoft.UI.Xaml.Visibility DetailsButtonVisibility =>
        CanShowDetails
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>
    /// What the last job said for itself: the failing setting or printer, or the word the spooler
    /// answered with. Shown behind Details so the one sentence stays short (FR-011, FR-072).
    /// </summary>
    public string DetailsText =>
        _lastResult is null
            ? string.Empty
            : string.IsNullOrWhiteSpace(_lastResult.Message)
                ? $"Job {_lastResult.JobId}: {_lastResult.Outcome}."
                : _lastResult.Message;

    /// <summary>Whether the detail is open right now.</summary>
    public Microsoft.UI.Xaml.Visibility DetailsVisibility =>
        IsDetailsOpen
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>
    /// Whether one page of the retained job can be reprinted on its own: only a sent job of more than one
    /// page can lose one tag, and only a damaged tag is worth replacing (FR-057, US9/AC3).
    /// </summary>
    public bool CanReplaceSingleLabel =>
        !IsPrintActive && (_retainedRequest?.Document.Pages?.Count ?? 0) > 1;

    /// <summary>Whether the single-label replacement is offered.</summary>
    public Microsoft.UI.Xaml.Visibility ReplaceSingleLabelVisibility =>
        CanReplaceSingleLabel
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>
    /// Whether the two answers to a setup that no longer applies are offered: reconfigure it, or take
    /// the printer's own defaults. The refusal sentence names both, so both must exist (FR-062).
    /// </summary>
    public Microsoft.UI.Xaml.Visibility ReconfigureVisibility =>
        _lastResult?.RecommendsReconfigure == true
            ? Microsoft.UI.Xaml.Visibility.Visible
            : Microsoft.UI.Xaml.Visibility.Collapsed;

    /// <summary>
    /// Takes the printer's own defaults for this print type, which is the second answer to a saved setup
    /// that no longer applies (FR-062).
    /// </summary>
    /// <returns>A task that completes when the defaults have been kept.</returns>
    public async Task UsePrinterDefaultsAsync()
    {
        if (_settings is null || IsPrintActive)
        {
            return;
        }

        var result = await _settings.ApplyDefaultsAsync(PrintType.Key);

        ResultText = result.IsSuccess
            ? $"'{PrintType.DisplayName}' now uses this machine's printer defaults. Print again to send it."
            : $"The printer defaults could not be kept: {result.ErrorMessage}";
    }

    /// <summary>
    /// Reconfigures the job that was refused: the surface's own action runs again, so the operator
    /// reaches the preview where the printer and its settings can be chosen (FR-062).
    /// </summary>
    /// <returns>A task that completes when the second attempt has finished.</returns>
    public Task ReconfigureAsync() => RunAsync(PrintActionKey);

    partial void OnIsPrintActiveChanged(bool value)
    {
        OnPropertyChanged(nameof(IsActionEnabled));
        OnPropertyChanged(nameof(BusyVisibility));
        OnPropertyChanged(nameof(CanReplaceSingleLabel));
        OnPropertyChanged(nameof(ReplaceSingleLabelVisibility));
    }

    partial void OnHasResultChanged(bool value) => OnPropertyChanged(nameof(ResultVisibility));

    partial void OnCanPrintAgainChanged(bool value) =>
        OnPropertyChanged(nameof(PrintAgainVisibility));

    partial void OnIsDetailsOpenChanged(bool value) => OnPropertyChanged(nameof(DetailsVisibility));

    /// <summary>Opens or closes the diagnostic detail behind the result strip.</summary>
    [RelayCommand]
    private void ToggleDetails() => IsDetailsOpen = !IsDetailsOpen;

    /// <summary>
    /// Runs one menu action. A second call while a job is active does nothing, so one activation is one
    /// job (FR-070).
    /// </summary>
    /// <param name="actionKey">The action to run, as named by <see cref="MenuItems"/>.</param>
    public async Task RunAsync(string actionKey)
    {
        if (IsPrintActive || string.IsNullOrWhiteSpace(actionKey))
        {
            return;
        }

        IsPrintActive = true;

        try
        {
            switch (actionKey)
            {
                case PreviewActionKey:
                    await ShowPreviewAsync();
                    break;

                case LabelViewFallbackActionKey:
                    await RunLabelViewFallbackAsync();
                    break;

                default:
                    await RunSurfaceOrPrintAsync(actionKey);
                    break;
            }
        }
        finally
        {
            IsPrintActive = false;
        }
    }

    /// <summary>
    /// Repeats the job that went out last, with the setup it used. It never rebuilds from the queue, so
    /// a repeat sends exactly what the first job sent (FR-057, FR-058).
    /// </summary>
    public async Task PrintAgainAsync()
    {
        if (IsPrintActive)
        {
            return;
        }

        if (_retainedRequest is null)
        {
            // A surface that prints itself repeats through the delegate it supplied, which re-sends the
            // snapshot that surface kept rather than reading a queue again (FR-057).
            if (RepeatAction is null)
            {
                return;
            }

            IsPrintActive = true;

            try
            {
                ApplyResult(await RepeatAction(), request: null);
            }
            finally
            {
                IsPrintActive = false;
            }

            return;
        }

        IsPrintActive = true;

        try
        {
            await SendAsync(_retainedRequest, isRepeat: true);
        }
        finally
        {
            IsPrintActive = false;
        }
    }

    /// <summary>
    /// Replaces the retained job with exactly one of its pages, for a tag that has to be reprinted on
    /// its own (FR-057).
    /// </summary>
    /// <param name="pageIndex">The page to reprint, counted from zero in the order it was sent.</param>
    public async Task PrintSingleLabelAsync(int pageIndex)
    {
        if (_retainedRequest?.Document.Pages is not { Count: > 0 } pages || IsPrintActive)
        {
            return;
        }

        if (pageIndex < 0 || pageIndex >= pages.Count)
        {
            return;
        }

        var single = new Model_PrintDocument(
            _retainedRequest.Document.Kind,
            _retainedRequest.Document.Title,
            _retainedRequest.Document.PrintTypeKey,
            Pages: [pages[pageIndex]]
        );

        IsPrintActive = true;

        try
        {
            await SendAsync(
                _retainedRequest with { Document = single, RetainedJob = single },
                isRepeat: true
            );
        }
        finally
        {
            IsPrintActive = false;
        }
    }

    /// <summary>
    /// Reprints one page of the retained job, the number the operator typed in the strip (FR-057).
    /// </summary>
    [RelayCommand]
    private Task ReplaceSingleLabelAsync() =>
        PrintSingleLabelAsync((int)Math.Clamp(Math.Round(SingleLabelNumber), 1, int.MaxValue) - 1);

    private async Task RunSurfaceOrPrintAsync(string actionKey)
    {
        if (string.Equals(actionKey, PrintActionKey, StringComparison.Ordinal))
        {
            await PrintAsync();
            return;
        }

        if (_surfaceAction is not null)
        {
            await _surfaceAction(actionKey);
        }
    }

    private async Task PrintAsync()
    {
        // Until the launcher is registered the surface prints through its own path; the strip still
        // reports the job, so there is one place an operator reads the outcome.
        if (_printAction is not null)
        {
            ApplyResult(await _printAction(), request: null);
            return;
        }

        if (_launcher is null || _buildRequest is null)
        {
            return;
        }

        await SendAsync(_buildRequest(), isRepeat: false);
    }

    private async Task ShowPreviewAsync()
    {
        if (_launcher is null)
        {
            return;
        }

        // A surface that prints through its own path already opens the one preview there — the report
        // surfaces do — so its preview action is its print action: the same pages, and nothing leaves the
        // machine until Print is pressed (FR-001, FR-002).
        if (_buildRequest is null)
        {
            if (_printAction is not null)
            {
                ApplyResult(await _printAction(), request: null);
            }

            return;
        }

        await SendAsync(_buildRequest(), isRepeat: false);
    }

    private async Task RunLabelViewFallbackAsync()
    {
        if (_labelViewFallback is null)
        {
            return;
        }

        await _labelViewFallback(LabelViewFallbackActionKey);
    }

    private async Task SendAsync(Model_PrintPreviewRequest request, bool isRepeat)
    {
        if (_launcher is null)
        {
            return;
        }

        Model_PrintJobResult result;

        try
        {
            result = await _launcher.ShowAsync(request);
        }
        catch (Exception exception)
        {
            result = new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                PrintTypeKey = request.PrintTypeKey,
                PrinterName = string.Empty,
                Message = exception.Message,
            };
        }

        ApplyResult(result, isRepeat ? null : request);
    }

    /// <summary>
    /// How this host repeats the job it last sent, for a surface whose print path is its own rather than
    /// the shared preview. The host must repeat the snapshot it kept, never re-read a queue, so a repeat
    /// sends exactly what the first job sent (FR-057, FR-058).
    /// </summary>
    public Func<Task<Model_PrintJobResult>>? RepeatAction { get; set; }

    /// <summary>
    /// Reports a job the surface sent itself, so the one strip carries every surface's outcome, and the
    /// request it used, so a repeat re-sends that document rather than rebuilding it (FR-059, FR-057).
    /// </summary>
    /// <param name="result">The job's result.</param>
    /// <param name="request">The job, when the surface has it; <c>null</c> when it printed some other way.</param>
    public void ShowResult(Model_PrintJobResult result, Model_PrintPreviewRequest? request = null) =>
        ApplyResult(result, request);

    /// <summary>
    /// Sends the request the surface built and reports it in the strip, so a report surface's print is one
    /// line and the request it sent is the one a repeat sends (FR-057, FR-059). The surface's own status
    /// sentence is its own business and stays where it is.
    /// </summary>
    /// <param name="request">The job the surface built.</param>
    /// <returns>The job's result, for the surface's own reporting.</returns>
    public async Task<Model_PrintJobResult> SendAndReportAsync(Model_PrintPreviewRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (_launcher is null)
        {
            var refused = new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Refused,
                PrintTypeKey = request.PrintTypeKey,
                Message = "The print preview is not available on this page.",
            };

            ApplyResult(refused, request: null);

            return refused;
        }

        Model_PrintJobResult result;

        try
        {
            result = await _launcher.ShowAsync(request);
        }
        catch (Exception exception)
        {
            result = new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Enum_PrintJobOutcome.Failed,
                PrintTypeKey = request.PrintTypeKey,
                Message = exception.Message,
            };
        }

        ApplyResult(result, request);

        return result;
    }

    /// <summary>
    /// The strip a surface hosts for its own print path: it reports what that path sent, and its
    /// <c>Print again</c> re-sends the retained request through the one preview (FR-057, FR-059).
    /// </summary>
    /// <param name="printTypeKey">The print type the surface prints as.</param>
    /// <param name="scopeName">What the surface prints, in the operator's words.</param>
    /// <param name="launcher">The one preview, which a repeat re-sends the retained job through.</param>
    /// <param name="settings">The one setup store, for <c>Use printer defaults</c>.</param>
    /// <param name="help">The help service, which opens the printing topic by key.</param>
    /// <param name="printAction">
    /// How the surface prints, so the control's own action runs the surface's print instead of being inert.
    /// </param>
    /// <param name="requesterPage">The page this surface's print window opens on, when it differs from its print type's.</param>
    /// <param name="windowLauncher">The one print window, replaced in a test so no window is opened.</param>
    /// <returns>The control, ready to host.</returns>
    public static ViewModel_Shared_PrintControl ForSurface(
        string printTypeKey,
        string scopeName,
        IService_SharedPrintPreviewLauncher? launcher,
        IService_SharedPrintSettings? settings = null,
        Module_Core.Contracts.Services.IService_Help? help = null,
        Func<Task<Model_PrintJobResult>>? printAction = null,
        Enum_PrintWindowPage? requesterPage = null,
        IService_SharedPrintWindowLauncher? windowLauncher = null
    ) =>
        new(
            printTypeKey,
            scopeName,
            scopeCount: 0,
            buildRequest: null,
            launcher: launcher,
            labelViewFallback: null,
            labelKey: null,
            surfaceItems: null,
            help: help,
            printAction: printAction,
            surfaceAction: null,
            primaryLabel: null,
            settings: settings,
            requesterPage: requesterPage,
            windowLauncher: windowLauncher
        );

    /// <summary>
    /// The last job's result, for a surface whose own print method reports through this control: it hands
    /// the same object back to the control so one job produces one result (FR-059).
    /// </summary>
    public Model_PrintJobResult? Result => _lastResult;

    private void ApplyResult(Model_PrintJobResult result, Model_PrintPreviewRequest? request)
    {
        _lastResult = result;

        ResultText = Helper_SharedPrintResultText.Describe(result);
        HasResult = true;

        // A job that went out is repeatable, and so is one the printer refused or failed: the operator is
        // the one who decides whether to try again, and the strip is where they decide it (FR-057, FR-071).
        if (result.Outcome is Enum_PrintJobOutcome.Sent or Enum_PrintJobOutcome.Failed && request is not null)
        {
            _retainedRequest = request;
        }

        CanPrintAgain =
            result.Outcome is Enum_PrintJobOutcome.Sent or Enum_PrintJobOutcome.Failed
            && (_retainedRequest is not null || RepeatAction is not null);

        // A new job's detail starts closed and replaces the previous one's.
        IsDetailsOpen = false;

        OnPropertyChanged(nameof(CanShowDetails));
        OnPropertyChanged(nameof(DetailsButtonVisibility));
        OnPropertyChanged(nameof(DetailsText));
        OnPropertyChanged(nameof(CanReplaceSingleLabel));
        OnPropertyChanged(nameof(ReplaceSingleLabelVisibility));
        OnPropertyChanged(nameof(ReconfigureVisibility));
    }

    /// <summary>
    /// The page a surface's print window opens on, taken from its print type so a surface only names a
    /// page when its own kind differs from the type it prints as.
    /// </summary>
    private static Enum_PrintWindowPage DefaultRequesterPage(Model_PrintTypeDefinition printType) =>
        printType.Key switch
        {
            PrintTypeCatalog.MiniLabelsKey => Enum_PrintWindowPage.MiniLabels,
            _ =>
                printType.Shape == Enum_PrintTypeShape.Label
                    ? Enum_PrintWindowPage.Labels
                    : Enum_PrintWindowPage.Document,
        };

    /// <summary>
    /// The pages a requester's window offers: the page it prints from, one page per other kind of print
    /// the surface offered, then the setup that job will use. Nothing else is offered, so a label run
    /// never opens on a report page.
    /// </summary>
    private static IReadOnlyList<Model_PrintWindowPageDefinition> BuildWindowPages(
        Enum_PrintWindowPage requesterPage,
        IReadOnlyCollection<Model_PrintControlItem> items
    )
    {
        var pages = new List<Model_PrintWindowPageDefinition>
        {
            new(requesterPage, Model_PrintWindowPageDefinition.TitleFor(requesterPage)),
        };

        foreach (var item in items)
        {
            if (
                item.OpensPage is { } page
                && page != requesterPage
                && pages.TrueForAll(known => known.Kind != page)
            )
            {
                pages.Add(new(page, Model_PrintWindowPageDefinition.TitleFor(page)));
            }
        }

        pages.Add(
            new(
                Enum_PrintWindowPage.Settings,
                Model_PrintWindowPageDefinition.TitleFor(Enum_PrintWindowPage.Settings)
            )
        );

        return pages;
    }

    private ObservableCollection<Model_PrintControlItem> BuildMenu(
        IReadOnlyList<Model_PrintControlItem>? surfaceItems,
        string? labelKey
    )
    {
        var items = new List<Model_PrintControlItem>
        {
            new(PrimaryLabel, PrintActionKey, IsPrimaryAction: true),
        };

        if (_launcher is not null)
        {
            items.Add(new("Preview", PreviewActionKey, IsPrimaryAction: false));
        }

        if (surfaceItems is not null)
        {
            items.AddRange(surfaceItems);
        }

        if (
            !string.IsNullOrWhiteSpace(labelKey)
            && LabelCatalog.TryGet(labelKey, out var label)
            && label.OffersLabelViewFallback
        )
        {
            items.Add(
                new(
                    $"Print from LABELVIEW: {label.LabelName}",
                    LabelViewFallbackActionKey,
                    IsPrimaryAction: false,
                    IsFallback: true
                )
            );
        }

        return new ObservableCollection<Model_PrintControlItem>(items);
    }
}
