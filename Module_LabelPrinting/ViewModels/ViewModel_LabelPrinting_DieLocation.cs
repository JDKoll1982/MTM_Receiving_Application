using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>
/// The MTM Die Location Label tab: Infor Visual part entry, Show by Range over die locations, a table
/// of the labels that will print and the selected label's thumbnail.
/// </summary>
public partial class ViewModel_LabelPrinting_DieLocation : ViewModel_Shared_Base
{
    private const float ThumbnailDotsPerInch = 120f;

    private const int SuggestionDelayMilliseconds = 200;

    private readonly IService_LabelDieLocation _dieService;
    private readonly IService_LabelPrinting _labelPrinting;
    private readonly List<Model_DieLocationPartEntry> _entries = new();
    private int _suggestionVersion;
    private int _thumbnailVersion;

    /// <summary>Creates the die location label tab's view model.</summary>
    /// <param name="dieService">Resolves Infor Visual parts, dies and die locations.</param>
    /// <param name="labelPrinting">Opens the print preview and draws the thumbnail.</param>
    /// <param name="errorHandler">The shared error handler.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="notificationService">The shared notification service.</param>
    public ViewModel_LabelPrinting_DieLocation(
        IService_LabelDieLocation dieService,
        IService_LabelPrinting labelPrinting,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _dieService = dieService ?? throw new ArgumentNullException(nameof(dieService));
        _labelPrinting = labelPrinting ?? throw new ArgumentNullException(nameof(labelPrinting));
    }

    /// <summary>Supplies the shell window handle the preview is centred on.</summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The part number or pasted list in the Part Number(s) box.</summary>
    [ObservableProperty]
    public partial string PartNumberText { get; set; } = string.Empty;

    /// <summary>The Infor Visual autosuggest matches for the text in the Part Number(s) box.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_FuzzySearchResult> Suggestions { get; set; } =
        new();

    /// <summary>The range's start location as typed.</summary>
    [ObservableProperty]
    public partial string StartLocation { get; set; } = string.Empty;

    /// <summary>The range's stop location as typed.</summary>
    [ObservableProperty]
    public partial string StopLocation { get; set; } = string.Empty;

    /// <summary>The validation message for the start location, or empty.</summary>
    [ObservableProperty]
    public partial string StartLocationError { get; set; } = string.Empty;

    /// <summary>True when the start location has a validation message.</summary>
    public bool HasStartLocationError => !string.IsNullOrEmpty(StartLocationError);

    /// <summary>The validation message for the stop location, or empty.</summary>
    [ObservableProperty]
    public partial string StopLocationError { get; set; } = string.Empty;

    /// <summary>True when the stop location has a validation message.</summary>
    public bool HasStopLocationError => !string.IsNullOrEmpty(StopLocationError);

    /// <summary>Every die location label the tab will print, grouped and split into four-die labels.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_DieLocationLabel> Rows { get; set; } = new();

    /// <summary>The label whose preview is shown.</summary>
    [ObservableProperty]
    public partial Model_DieLocationLabel? SelectedRow { get; set; }

    /// <summary>The selected label's thumbnail, or <c>null</c> while it is being drawn.</summary>
    [ObservableProperty]
    public partial ImageSource? SelectedThumbnail { get; set; }

    /// <summary>A message explaining the last refusal or skipped entry, or empty.</summary>
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>True when the message area has something to say.</summary>
    public bool HasMessage => !string.IsNullOrEmpty(Message);

    /// <summary>The count sentence above the table.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    /// <summary>True when a label thumbnail is ready.</summary>
    public bool HasSelectedThumbnail => SelectedThumbnail is not null;

    /// <summary>True when the thumbnail area shows its placeholder instead of an image.</summary>
    public bool ShowThumbnailPlaceholder => SelectedThumbnail is null;

    /// <summary>True when the table has no labels yet.</summary>
    public bool HasNoRows => Rows.Count == 0;

    /// <summary>The selected label's location and die count, shown above the preview.</summary>
    public string SelectedPreviewCaption =>
        SelectedRow is null ? string.Empty : $"{SelectedRow.Location} — {SelectedRow.DieCountText}";

    /// <summary>True when every label is ready and no check is running.</summary>
    public bool CanPreview => !IsBusy && Rows.Count > 0 && Rows.All(static row => row.IsReady);

    /// <summary>
    /// Loads Infor Visual autosuggest matches for the text the operator typed.
    /// </summary>
    /// <param name="text">The text currently in the Part Number(s) box.</param>
    public async Task UpdateSuggestionsAsync(string text)
    {
        var version = ++_suggestionVersion;
        var term = text?.Trim() ?? string.Empty;

        if (term.Length == 0)
        {
            Suggestions = new ObservableCollection<Model_FuzzySearchResult>();
            return;
        }

        try
        {
            await Task.Delay(SuggestionDelayMilliseconds);

            if (version != _suggestionVersion)
            {
                return;
            }

            var result = await _dieService.SearchPartsAsync(term);

            if (version != _suggestionVersion)
            {
                return;
            }

            Suggestions =
                result.IsSuccess && result.Data is not null
                    ? new ObservableCollection<Model_FuzzySearchResult>(result.Data)
                    : new ObservableCollection<Model_FuzzySearchResult>();
        }
        catch (Exception exception)
        {
            if (version == _suggestionVersion)
            {
                Suggestions = new ObservableCollection<Model_FuzzySearchResult>();
                _logger.LogWarning(
                    $"The die location label part suggestions could not be loaded: {exception.Message}"
                );
            }
        }
    }

    /// <summary>Puts a picked Infor Visual part into the Part Number(s) box.</summary>
    /// <param name="suggestion">The suggestion the operator picked.</param>
    public void ApplySuggestion(Model_FuzzySearchResult suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        PartNumberText = string.IsNullOrWhiteSpace(suggestion.Label)
            ? suggestion.Key
            : suggestion.Label;
        Message = string.Empty;
    }

    /// <summary>Normalises the Start Location box the way the rack label does.</summary>
    public void NormalizeStartLocation()
    {
        var normalized = Helper_RackLabelLocation.Normalize(StartLocation);

        if (!string.Equals(normalized, StartLocation, StringComparison.Ordinal))
        {
            StartLocation = normalized;
        }

        ValidateRangeFormats();
    }

    /// <summary>Normalises the Stop Location box the way the rack label does.</summary>
    public void NormalizeStopLocation()
    {
        var normalized = Helper_RackLabelLocation.Normalize(StopLocation);

        if (!string.Equals(normalized, StopLocation, StringComparison.Ordinal))
        {
            StopLocation = normalized;
        }

        ValidateRangeFormats();
    }

    /// <summary>
    /// Adds every part number in the Part Number(s) box to the print queue after validating each one's
    /// die association in Infor Visual.
    /// </summary>
    [RelayCommand]
    public async Task AddPartsAsync()
    {
        if (IsBusy)
        {
            return;
        }

        Message = string.Empty;
        var tokens = ParsePartNumbers(PartNumberText);

        if (tokens.Count == 0)
        {
            Message = "Enter a part number or paste several separated by commas or new lines.";
            return;
        }

        var notices = new List<string>();
        var added = new List<Model_DieLocationPartEntry>();
        SetBusy(true);

        try
        {
            foreach (var token in tokens)
            {
                if (ContainsPart(token))
                {
                    notices.Add($"'{token}' is already in the list.");
                    continue;
                }

                var resolved = await _dieService.ResolvePartAsync(token);

                if (!resolved.IsSuccess || resolved.Data is null)
                {
                    notices.Add(
                        resolved.ErrorMessage
                            ?? $"Part '{token}' could not be validated for printing."
                    );
                    continue;
                }

                var entry = resolved.Data;

                if (ContainsPart(entry.PartNumber))
                {
                    notices.Add($"'{entry.PartNumber}' is already in the list.");
                    continue;
                }

                _entries.Add(entry);
                added.Add(entry);
            }

            if (added.Count > 0)
            {
                RebuildRows(added[0]);
            }

            if (notices.Count > 0)
            {
                Message = string.Join(" ", notices);
            }
        }
        catch (Exception exception)
        {
            Message = $"The part numbers could not be checked: {exception.Message}";
            _logger.LogError(
                $"The die location label parts could not be checked: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_DieLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>
    /// Validates the start and stop locations with the rack label's range rules and adds every
    /// printable die found at a location inside that range.
    /// </summary>
    [RelayCommand]
    public async Task ShowByRangeAsync()
    {
        if (IsBusy)
        {
            return;
        }

        Message = string.Empty;

        if (!ValidateRangeFormats())
        {
            return;
        }

        var start = Helper_RackLabelLocation.Normalize(StartLocation);
        var stop = Helper_RackLabelLocation.Normalize(StopLocation);

        if (start.Length == 0 || stop.Length == 0)
        {
            Message = "Enter both a Start Location and a Stop Location.";
            return;
        }

        var plan = Helper_RackLabelLocation.TryBuildRange(start, stop, out var error);

        if (plan is null)
        {
            Message = error ?? "Enter a valid Start Location and Stop Location.";
            return;
        }

        StartLocation = plan.StartLocation;
        StopLocation = plan.StopLocation;
        SetBusy(true);

        try
        {
            var result = await _dieService.GetDiesInRangeAsync(
                plan.StartLocation,
                plan.StopLocation
            );

            if (!result.IsSuccess || result.Data is null)
            {
                Message =
                    result.ErrorMessage
                    ?? $"Die locations could not be read for {plan.StartLocation} to {plan.StopLocation}.";
                return;
            }

            var added = new List<Model_DieLocationPartEntry>();

            foreach (var entry in result.Data)
            {
                if (ContainsPart(entry.PartNumber))
                {
                    continue;
                }

                _entries.Add(entry);
                added.Add(entry);
            }

            if (result.Data.Count == 0)
            {
                Message =
                    $"No printable die locations were found between {plan.StartLocation} and {plan.StopLocation}.";
                return;
            }

            if (added.Count == 0)
            {
                Message = "Every die in that range is already in the list.";
                return;
            }

            RebuildRows(added[0]);
        }
        catch (Exception exception)
        {
            Message = $"The die locations could not be read: {exception.Message}";
            _logger.LogError(
                $"The die location label range could not be read: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_DieLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Opens the print preview for the current die location labels.</summary>
    [RelayCommand]
    public async Task PreviewAsync()
    {
        if (!CanPreview)
        {
            return;
        }

        Message = string.Empty;
        var labels = Rows.ToList();
        var ownerHandle = GetWindowHandle?.Invoke() ?? IntPtr.Zero;
        SetBusy(true);

        try
        {
            var result = await _labelPrinting.PreviewDieLocationLabelsAsync(labels, ownerHandle);

            if (result.Outcome is Enum_PrintJobOutcome.Refused or Enum_PrintJobOutcome.Failed)
            {
                Message =
                    result.Message ?? "The die location labels could not be prepared for printing.";
            }
        }
        catch (Exception exception)
        {
            Message = $"The die location labels could not be prepared: {exception.Message}";
            _logger.LogError(
                $"The die location labels could not be previewed: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_DieLocation)
            );
            _errorHandler.HandleException(
                exception,
                Enum_ErrorSeverity.Medium,
                nameof(PreviewAsync),
                nameof(ViewModel_LabelPrinting_DieLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Clears every field, message, label and preview.</summary>
    [RelayCommand]
    public void Clear()
    {
        _suggestionVersion++;
        PartNumberText = string.Empty;
        StartLocation = string.Empty;
        StopLocation = string.Empty;
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;
        Suggestions = new ObservableCollection<Model_FuzzySearchResult>();
        ClearList();
    }

    /// <summary>Clears every queued die label and the preview, leaving the typed inputs as they are.</summary>
    [RelayCommand]
    public void ClearList()
    {
        _entries.Clear();
        Message = string.Empty;
        Rows = new ObservableCollection<Model_DieLocationLabel>();
        SelectedRow = null;
        SelectedThumbnail = null;
        SummaryText = string.Empty;
    }

    partial void OnMessageChanged(string value) => OnPropertyChanged(nameof(HasMessage));

    partial void OnStartLocationErrorChanged(string value) =>
        OnPropertyChanged(nameof(HasStartLocationError));

    partial void OnStopLocationErrorChanged(string value) =>
        OnPropertyChanged(nameof(HasStopLocationError));

    partial void OnRowsChanged(ObservableCollection<Model_DieLocationLabel> value)
    {
        OnPropertyChanged(nameof(HasNoRows));
        NotifyPreviewState();
    }

    partial void OnSelectedRowChanged(Model_DieLocationLabel? value)
    {
        OnPropertyChanged(nameof(SelectedPreviewCaption));
        _ = UpdateThumbnailAsync(value);
    }

    partial void OnSelectedThumbnailChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(HasSelectedThumbnail));
        OnPropertyChanged(nameof(ShowThumbnailPlaceholder));
    }

    private bool ValidateRangeFormats()
    {
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;

        var start = Helper_RackLabelLocation.Normalize(StartLocation);
        var stop = Helper_RackLabelLocation.Normalize(StopLocation);

        if (!string.Equals(start, StartLocation, StringComparison.Ordinal))
        {
            StartLocation = start;
        }

        if (!string.Equals(stop, StopLocation, StringComparison.Ordinal))
        {
            StopLocation = stop;
        }

        if (start.Length > 0 && !Helper_RackLabelLocation.TryParsePart(start, out _, out _))
        {
            StartLocationError =
                "Use a location ending in a 1–2 digit number, for example DC-E1-10.";
        }

        if (stop.Length > 0 && !Helper_RackLabelLocation.TryParsePart(stop, out _, out _))
        {
            StopLocationError =
                "Use a location ending in a 1–2 digit number, for example DC-E1-12.";
        }

        return string.IsNullOrEmpty(StartLocationError)
            && string.IsNullOrEmpty(StopLocationError);
    }

    private void RebuildRows(Model_DieLocationPartEntry? focus)
    {
        var labels = Helper_DieLocationGrouping.BuildLabels(_entries);
        Rows = new ObservableCollection<Model_DieLocationLabel>(labels);

        if (focus is null)
        {
            SelectedRow = Rows.FirstOrDefault();
        }
        else
        {
            SelectedRow =
                Rows.FirstOrDefault(label =>
                    string.Equals(label.Location, focus.Location, StringComparison.OrdinalIgnoreCase)
                    && label.Dies.Any(die =>
                        string.Equals(
                            die.PartNumber,
                            focus.PartNumber,
                            StringComparison.OrdinalIgnoreCase
                        )
                        && string.Equals(
                            die.DieNumber,
                            focus.DieNumber,
                            StringComparison.OrdinalIgnoreCase
                        )
                    )
                ) ?? Rows.FirstOrDefault();
        }

        UpdateSummary();
    }

    private void UpdateSummary()
    {
        if (Rows.Count == 0)
        {
            SummaryText = string.Empty;
            return;
        }

        var totalDies = Rows.Sum(static row => row.DieCount);
        var locationCount = Rows
            .Select(static row => row.Location)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Count();

        SummaryText =
            $"{Rows.Count} {(Rows.Count == 1 ? "label" : "labels")} for {totalDies} {(totalDies == 1 ? "die" : "dies")} across {locationCount} {(locationCount == 1 ? "location" : "locations")}.";
    }

    private bool ContainsPart(string partNumber) =>
        _entries.Any(entry =>
            string.Equals(entry.PartNumber, partNumber, StringComparison.OrdinalIgnoreCase)
        );

    private static List<string> ParsePartNumbers(string text) =>
        (text ?? string.Empty)
            .Split(
                (char[])[',', ';', '\r', '\n', '\t'],
                StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries
            )
            .Where(static token => token.Length > 0)
            .ToList();

    private void SetBusy(bool value)
    {
        IsBusy = value;
        NotifyPreviewState();
    }

    private void NotifyPreviewState() => OnPropertyChanged(nameof(CanPreview));

    private async Task UpdateThumbnailAsync(Model_DieLocationLabel? row)
    {
        var version = ++_thumbnailVersion;

        if (row is null)
        {
            SelectedThumbnail = null;
            return;
        }

        try
        {
            var bitmap = await Task.Run(
                () => _labelPrinting.RenderDieLocationLabel(row, ThumbnailDotsPerInch)
            );

            if (version != _thumbnailVersion)
            {
                bitmap?.Dispose();
                return;
            }

            if (bitmap is null)
            {
                SelectedThumbnail = null;
                return;
            }

            using (bitmap)
            using (var stream = new MemoryStream())
            {
                bitmap.Save(stream, ImageFormat.Png);
                stream.Position = 0;

                using var randomAccess = stream.AsRandomAccessStream();
                var image = new BitmapImage();
                await image.SetSourceAsync(randomAccess);

                if (version == _thumbnailVersion)
                {
                    SelectedThumbnail = image;
                }
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The die location label preview could not be drawn: {exception.Message}"
            );

            if (version == _thumbnailVersion)
            {
                SelectedThumbnail = null;
            }
        }
    }
}
