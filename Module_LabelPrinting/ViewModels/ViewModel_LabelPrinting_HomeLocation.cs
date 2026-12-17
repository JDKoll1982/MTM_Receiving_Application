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
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Models;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Shared.Enums;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>
/// The MTM Home Location Label page: autosuggest part entry across the non-inventoried parts list and
/// Infor Visual, a home location per part, a live table of the labels that will print and the selected
/// label's thumbnail.
/// </summary>
public partial class ViewModel_LabelPrinting_HomeLocation : ViewModel_Shared_Base
{
    private const float ThumbnailDotsPerInch = 120f;

    private const int SuggestionDelayMilliseconds = 200;

    private readonly IService_LabelHomeLocation _homeLocationService;
    private readonly IService_LabelPrinting _labelPrinting;
    private int _suggestionVersion;
    private int _thumbnailVersion;
    private bool _isSyncingFields;
    private bool _homeLocationEditedByUser;

    /// <summary>Creates the home location label page's view model.</summary>
    /// <param name="homeLocationService">Resolves parts, validates locations and saves home locations.</param>
    /// <param name="labelPrinting">Opens the print preview and draws the thumbnail.</param>
    /// <param name="errorHandler">The shared error handler.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="notificationService">The shared notification service.</param>
    public ViewModel_LabelPrinting_HomeLocation(
        IService_LabelHomeLocation homeLocationService,
        IService_LabelPrinting labelPrinting,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _homeLocationService =
            homeLocationService ?? throw new ArgumentNullException(nameof(homeLocationService));
        _labelPrinting = labelPrinting ?? throw new ArgumentNullException(nameof(labelPrinting));
    }

    /// <summary>Supplies the shell window handle the preview is centred on.</summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The part number or pasted list in the Part Number(s) box.</summary>
    [ObservableProperty]
    public partial string PartNumberText { get; set; } = string.Empty;

    /// <summary>The autosuggest matches for the text in the Part Number(s) box.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_HomeLocationPartSuggestion> Suggestions { get; set; } =
        new();

    /// <summary>The home location in the Home Location box.</summary>
    [ObservableProperty]
    public partial string HomeLocation { get; set; } = string.Empty;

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

    /// <summary>Every label the page will print, in the order the parts were added.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_HomeLocationLabelRow> Rows { get; set; } = new();

    /// <summary>The row whose label preview is shown and whose values are loaded for editing.</summary>
    [ObservableProperty]
    public partial Model_HomeLocationLabelRow? SelectedRow { get; set; }

    /// <summary>The selected label's thumbnail, or <c>null</c> while it is being drawn.</summary>
    [ObservableProperty]
    public partial ImageSource? SelectedThumbnail { get; set; }

    /// <summary>A message explaining the last refusal or skipped entry, or empty.</summary>
    [ObservableProperty]
    public partial string Message { get; set; } = string.Empty;

    /// <summary>True when the message area has something to say.</summary>
    public bool HasMessage => !string.IsNullOrEmpty(Message);

    /// <summary>
    /// True while a row is loaded in the boxes for editing, so the add button offers Update instead
    /// of Add to List.
    /// </summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(AddButtonText))]
    public partial bool IsEditingExisting { get; set; }

    /// <summary>The add button's caption.</summary>
    public string AddButtonText => IsEditingExisting ? "Update" : "Add to List";

    /// <summary>True when a label thumbnail is ready.</summary>
    public bool HasSelectedThumbnail => SelectedThumbnail is not null;

    /// <summary>True when the thumbnail area shows its placeholder instead of an image.</summary>
    public bool ShowThumbnailPlaceholder => SelectedThumbnail is null;

    /// <summary>True when the table has no labels yet.</summary>
    public bool HasNoRows => Rows.Count == 0;

    /// <summary>True when every label is valid and no check is running.</summary>
    public bool CanPreview =>
        !IsBusy && Rows.Count > 0 && Rows.All(static row => row.IsReady);

    /// <summary>
    /// Loads autosuggest matches for the text the operator typed. A short pause keeps a fast scanner or
    /// typist from firing a search per keystroke.
    /// </summary>
    /// <param name="text">The text currently in the Part Number(s) box.</param>
    public async Task UpdateSuggestionsAsync(string text)
    {
        var version = ++_suggestionVersion;
        var term = text?.Trim() ?? string.Empty;

        if (_isSyncingFields || term.Length == 0)
        {
            Suggestions = new ObservableCollection<Model_HomeLocationPartSuggestion>();
            return;
        }

        try
        {
            await Task.Delay(SuggestionDelayMilliseconds);

            if (version != _suggestionVersion)
            {
                return;
            }

            var result = await _homeLocationService.SearchPartsAsync(term);

            if (version != _suggestionVersion)
            {
                return;
            }

            Suggestions =
                result.IsSuccess && result.Data is not null
                    ? new ObservableCollection<Model_HomeLocationPartSuggestion>(result.Data)
                    : new ObservableCollection<Model_HomeLocationPartSuggestion>();
        }
        catch (Exception exception)
        {
            if (version == _suggestionVersion)
            {
                Suggestions = new ObservableCollection<Model_HomeLocationPartSuggestion>();
                _logger.LogWarning(
                    $"The home location label part suggestions could not be loaded: {exception.Message}"
                );
            }
        }
    }

    /// <summary>
    /// Applies a part picked from the autosuggest: puts its part number in the box and, for a
    /// non-inventoried part with one, fills the Home Location box with its stored home location.
    /// </summary>
    /// <param name="suggestion">The suggestion the operator picked.</param>
    public void ApplySuggestion(Model_HomeLocationPartSuggestion suggestion)
    {
        ArgumentNullException.ThrowIfNull(suggestion);

        var autoFilledStoredLocation =
            suggestion.IsNonInventoried && suggestion.StoredHomeLocation.Length > 0;

        _isSyncingFields = true;
        PartNumberText = suggestion.PartNumber;

        if (autoFilledStoredLocation)
        {
            HomeLocation = suggestion.StoredHomeLocation;
        }
        else if (!_homeLocationEditedByUser)
        {
            HomeLocation = string.Empty;
        }

        _isSyncingFields = false;

        if (autoFilledStoredLocation)
        {
            _homeLocationEditedByUser = false;
        }

        IsEditingExisting = false;
        Message = string.Empty;
    }

    /// <summary>Normalises the Home Location box the way the rack label normalises locations.</summary>
    public void NormalizeHomeLocation()
    {
        var normalized = Helper_RackLabelLocation.Normalize(HomeLocation);

        if (!string.Equals(normalized, HomeLocation, StringComparison.Ordinal))
        {
            _isSyncingFields = true;
            HomeLocation = normalized;
            _isSyncingFields = false;
        }
    }

    /// <summary>
    /// Adds every part number in the Part Number(s) box to the table, or updates the selected row when
    /// the page is editing one.
    /// </summary>
    [RelayCommand]
    public async Task AddOrUpdateAsync()
    {
        if (IsBusy)
        {
            return;
        }

        Message = string.Empty;

        if (IsEditingExisting && SelectedRow is not null)
        {
            await UpdateSelectedRowAsync(SelectedRow);
            return;
        }

        var tokens = ParsePartNumbers(PartNumberText);

        if (tokens.Count == 0)
        {
            Message = "Enter a part number or paste several separated by commas or new lines.";
            return;
        }

        var notices = new List<string>();
        var added = new List<Model_HomeLocationLabelRow>();
        var enteredLocation = _homeLocationEditedByUser
            ? Helper_RackLabelLocation.Normalize(HomeLocation)
            : string.Empty;

        SetBusy(true);

        try
        {
            foreach (var token in tokens)
            {
                if (ContainsPart(Rows, token, null))
                {
                    notices.Add($"'{token}' is already in the list.");
                    continue;
                }

                var outcome = await AddOneAsync(token, enteredLocation, notices);

                if (outcome is not null)
                {
                    added.Add(outcome);
                }
            }

            if (notices.Count > 0)
            {
                Message = string.Join(" ", notices);
            }

            if (added.Count > 0)
            {
                Rows = new ObservableCollection<Model_HomeLocationLabelRow>(Rows.Concat(added));
                SelectedRow = added[0];
            }
        }
        catch (Exception exception)
        {
            Message = $"The part numbers could not be checked: {exception.Message}";
            _logger.LogError(
                $"The home location label parts could not be checked: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_HomeLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Opens the print preview for the current, valid labels.</summary>
    [RelayCommand]
    public async Task PreviewAsync()
    {
        if (!CanPreview)
        {
            return;
        }

        Message = string.Empty;
        var labels = Rows.Select(static row => new Model_HomeLocationContent(row.PartNumber, row.Location)).ToList();
        var ownerHandle = GetWindowHandle?.Invoke() ?? IntPtr.Zero;
        SetBusy(true);

        try
        {
            var result = await _labelPrinting.PreviewHomeLocationLabelsAsync(labels, ownerHandle);

            if (result.Outcome is Enum_PrintJobOutcome.Refused or Enum_PrintJobOutcome.Failed)
            {
                Message = result.Message ?? "The home location labels could not be prepared for printing.";
            }
        }
        catch (Exception exception)
        {
            Message = $"The home location labels could not be prepared: {exception.Message}";
            _logger.LogError(
                $"The home location labels could not be previewed: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_HomeLocation)
            );
            _errorHandler.HandleException(
                exception,
                Enum_ErrorSeverity.Medium,
                nameof(PreviewAsync),
                nameof(ViewModel_LabelPrinting_HomeLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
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
    /// Searches the receiving app's non-inventoried home locations for every part whose saved home
    /// location falls inside the start-to-stop rack range and adds the matches to the print list.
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
            var result = await _homeLocationService.GetPartsInRangeAsync(
                plan.StartLocation,
                plan.StopLocation
            );

            if (!result.IsSuccess || result.Data is null)
            {
                Message =
                    result.ErrorMessage
                    ?? $"The receiving app's home locations could not be read for {plan.StartLocation} to {plan.StopLocation}.";
                return;
            }

            if (result.Data.Count == 0)
            {
                Message =
                    $"No receiving app home locations were found between {plan.StartLocation} and {plan.StopLocation}.";
                return;
            }

            var added = result
                .Data.Where(row => !ContainsPart(Rows, row.PartNumber, null))
                .ToList();

            if (added.Count == 0)
            {
                Message = "Every part with a home location in that range is already in the list.";
                return;
            }

            Rows = new ObservableCollection<Model_HomeLocationLabelRow>(Rows.Concat(added));
            SelectedRow = added[0];

            var notFound = added
                .Where(static row => !row.IsReady)
                .Select(static row => row.Location)
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            if (notFound.Count > 0)
            {
                Message =
                    $"These home locations were not found in Infor Visual: {string.Join(", ", notFound)}.";
            }
        }
        catch (Exception exception)
        {
            Message = $"The receiving app's home locations could not be read: {exception.Message}";
            _logger.LogError(
                $"The home location label range could not be read: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_HomeLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Clears every field, message, row and preview.</summary>
    [RelayCommand]
    public void Clear()
    {
        _suggestionVersion++;
        _isSyncingFields = true;
        PartNumberText = string.Empty;
        HomeLocation = string.Empty;
        _isSyncingFields = false;
        _homeLocationEditedByUser = false;
        StartLocation = string.Empty;
        StopLocation = string.Empty;
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;
        Suggestions = new ObservableCollection<Model_HomeLocationPartSuggestion>();
        ClearList();
    }

    /// <summary>Clears every row and the preview, leaving the typed boxes as they are.</summary>
    [RelayCommand]
    public void ClearList()
    {
        Message = string.Empty;
        Rows = new ObservableCollection<Model_HomeLocationLabelRow>();
        SelectedRow = null;
        SelectedThumbnail = null;
        IsEditingExisting = false;
    }

    partial void OnPartNumberTextChanged(string value)
    {
        if (_isSyncingFields)
        {
            return;
        }

        Message = string.Empty;

        if (IsEditingExisting)
        {
            IsEditingExisting = false;
        }
    }

    partial void OnHomeLocationChanged(string value)
    {
        if (!_isSyncingFields)
        {
            _homeLocationEditedByUser = true;
        }
    }

    partial void OnMessageChanged(string value) => OnPropertyChanged(nameof(HasMessage));

    partial void OnStartLocationErrorChanged(string value) =>
        OnPropertyChanged(nameof(HasStartLocationError));

    partial void OnStopLocationErrorChanged(string value) =>
        OnPropertyChanged(nameof(HasStopLocationError));

    partial void OnRowsChanged(ObservableCollection<Model_HomeLocationLabelRow> value)
    {
        OnPropertyChanged(nameof(HasNoRows));
        NotifyPreviewState();
    }

    partial void OnSelectedRowChanged(Model_HomeLocationLabelRow? value)
    {
        if (value is not null)
        {
            _isSyncingFields = true;
            PartNumberText = value.PartNumber;
            HomeLocation = value.Location;
            _isSyncingFields = false;
            _homeLocationEditedByUser = false;
            IsEditingExisting = true;
        }
        else
        {
            IsEditingExisting = false;
        }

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

    private async Task<Model_HomeLocationLabelRow?> AddOneAsync(
        string token,
        string enteredLocation,
        List<string> notices
    )
    {
        var resolved = await _homeLocationService.ResolvePartAsync(token);

        if (!resolved.IsSuccess || resolved.Data is null)
        {
            notices.Add(
                resolved.ErrorMessage
                    ?? $"Part '{token}' was not found in Infor Visual or the non-inventoried parts list, so it cannot be used."
            );
            return null;
        }

        var part = resolved.Data;

        if (ContainsPart(Rows, part.PartNumber, null))
        {
            notices.Add($"'{part.PartNumber}' is already in the list.");
            return null;
        }

        var location = enteredLocation.Length == 0 && part.IsNonInventoried
            ? part.StoredHomeLocation
            : enteredLocation;

        if (location.Length == 0)
        {
            return new Model_HomeLocationLabelRow(
                part.PartNumber,
                string.Empty,
                Enum_HomeLocationStatus.NeedsLocation,
                part.IsNonInventoried
            );
        }

        var validation = await _homeLocationService.ValidateLocationAsync(location);

        if (!validation.IsSuccess || validation.Data is null)
        {
            notices.Add(
                validation.ErrorMessage
                    ?? $"Location '{location}' could not be verified against Infor Visual."
            );
            return null;
        }

        var normalizedLocation = validation.Data.Location;

        if (!validation.Data.Exists)
        {
            notices.Add(
                $"Location '{normalizedLocation}' for '{part.PartNumber}' was not found in Infor Visual."
            );
            return new Model_HomeLocationLabelRow(
                part.PartNumber,
                normalizedLocation,
                Enum_HomeLocationStatus.InvalidLocation,
                part.IsNonInventoried
            );
        }

        if (part.IsNonInventoried)
        {
            var saved = await _homeLocationService.SaveHomeLocationAsync(
                part.PartNumber,
                normalizedLocation
            );

            if (!saved.IsSuccess)
            {
                notices.Add(
                    saved.ErrorMessage
                        ?? $"The home location for '{part.PartNumber}' could not be saved."
                );
                return null;
            }
        }

        return new Model_HomeLocationLabelRow(
            part.PartNumber,
            normalizedLocation,
            Enum_HomeLocationStatus.Ready,
            part.IsNonInventoried
        );
    }

    private async Task UpdateSelectedRowAsync(Model_HomeLocationLabelRow row)
    {
        var tokens = ParsePartNumbers(PartNumberText);

        if (tokens.Count != 1)
        {
            Message = "Enter one part number to update this row.";
            return;
        }

        var token = tokens[0];

        if (ContainsPart(Rows, token, row))
        {
            Message = $"'{token}' is already in the list.";
            return;
        }

        SetBusy(true);

        try
        {
            var resolved = await _homeLocationService.ResolvePartAsync(token);

            if (!resolved.IsSuccess || resolved.Data is null)
            {
                Message =
                    resolved.ErrorMessage
                    ?? $"Part '{token}' was not found in Infor Visual or the non-inventoried parts list, so it cannot be used.";
                return;
            }

            var part = resolved.Data;

            if (ContainsPart(Rows, part.PartNumber, row))
            {
                Message = $"'{part.PartNumber}' is already in the list.";
                return;
            }

            var enteredLocation = Helper_RackLabelLocation.Normalize(HomeLocation);
            var location = enteredLocation;

            if (
                location.Length == 0
                && part.IsNonInventoried
                && part.StoredHomeLocation.Length > 0
                && !string.Equals(part.PartNumber, row.PartNumber, StringComparison.OrdinalIgnoreCase)
            )
            {
                location = part.StoredHomeLocation;
            }

            Model_HomeLocationLabelRow updated;

            if (location.Length == 0)
            {
                updated = new Model_HomeLocationLabelRow(
                    part.PartNumber,
                    string.Empty,
                    Enum_HomeLocationStatus.NeedsLocation,
                    part.IsNonInventoried
                );
            }
            else
            {
                var validation = await _homeLocationService.ValidateLocationAsync(location);

                if (!validation.IsSuccess || validation.Data is null)
                {
                    Message =
                        validation.ErrorMessage
                        ?? $"Location '{location}' could not be verified against Infor Visual.";
                    return;
                }

                var normalizedLocation = validation.Data.Location;

                if (!validation.Data.Exists)
                {
                    ReplaceRow(
                        row,
                        new Model_HomeLocationLabelRow(
                            part.PartNumber,
                            normalizedLocation,
                            Enum_HomeLocationStatus.InvalidLocation,
                            part.IsNonInventoried
                        )
                    );
                    Message =
                        $"Location '{normalizedLocation}' for '{part.PartNumber}' was not found in Infor Visual.";
                    return;
                }

                if (part.IsNonInventoried)
                {
                    var saved = await _homeLocationService.SaveHomeLocationAsync(
                        part.PartNumber,
                        normalizedLocation
                    );

                    if (!saved.IsSuccess)
                    {
                        Message =
                            saved.ErrorMessage
                            ?? $"The home location for '{part.PartNumber}' could not be saved.";
                        return;
                    }
                }

                updated = new Model_HomeLocationLabelRow(
                    part.PartNumber,
                    normalizedLocation,
                    Enum_HomeLocationStatus.Ready,
                    part.IsNonInventoried
                );
            }

            ReplaceRow(row, updated);
        }
        catch (Exception exception)
        {
            Message = $"The part could not be updated: {exception.Message}";
            _logger.LogError(
                $"The home location label row could not be updated: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_HomeLocation)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void ReplaceRow(
        Model_HomeLocationLabelRow existing,
        Model_HomeLocationLabelRow updated
    )
    {
        var index = Rows.IndexOf(existing);

        if (index < 0)
        {
            return;
        }

        Rows[index] = updated;
        SelectedRow = updated;
    }

    private static bool ContainsPart(
        IEnumerable<Model_HomeLocationLabelRow> rows,
        string partNumber,
        Model_HomeLocationLabelRow? except
    ) =>
        rows.Any(row =>
            !ReferenceEquals(row, except)
            && string.Equals(row.PartNumber, partNumber, StringComparison.OrdinalIgnoreCase)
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

    private async Task UpdateThumbnailAsync(Model_HomeLocationLabelRow? row)
    {
        var version = ++_thumbnailVersion;

        if (row is null)
        {
            SelectedThumbnail = null;
            return;
        }

        try
        {
            var partNumber = row.PartNumber;
            var location = row.Location;
            var bitmap = await Task.Run(
                () =>
                    _labelPrinting.RenderHomeLocationLabel(
                        partNumber,
                        location,
                        ThumbnailDotsPerInch
                    )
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
                $"The home location label preview could not be drawn: {exception.Message}"
            );

            if (version == _thumbnailVersion)
            {
                SelectedThumbnail = null;
            }
        }
    }
}
