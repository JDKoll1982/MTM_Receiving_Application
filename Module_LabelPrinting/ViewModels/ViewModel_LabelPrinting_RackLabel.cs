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
/// The MTM Rack Label page: single-location and range entry, Infor Visual checks, a live table of the
/// labels that will print and the selected label's thumbnail.
/// </summary>
public partial class ViewModel_LabelPrinting_RackLabel : ViewModel_Shared_Base
{
    /// <summary>The mode that prints one label per number from Start through Stop.</summary>
    public const int RangeModeIndex = 0;

    /// <summary>The mode that prints one label for one location.</summary>
    public const int SingleModeIndex = 1;

    private const float ThumbnailDotsPerInch = 120f;

    private readonly IService_LabelRack _rackService;
    private readonly IService_LabelPrinting _labelPrinting;
    private int _validationVersion;
    private int _thumbnailVersion;
    private bool _isInitialising = true;

    /// <summary>Creates the rack label page's view model.</summary>
    /// <param name="rackService">Validates locations against Infor Visual.</param>
    /// <param name="labelPrinting">Opens the print preview and draws the thumbnail.</param>
    /// <param name="errorHandler">The shared error handler.</param>
    /// <param name="logger">The application log.</param>
    /// <param name="notificationService">The shared notification service.</param>
    public ViewModel_LabelPrinting_RackLabel(
        IService_LabelRack rackService,
        IService_LabelPrinting labelPrinting,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _rackService = rackService ?? throw new ArgumentNullException(nameof(rackService));
        _labelPrinting = labelPrinting ?? throw new ArgumentNullException(nameof(labelPrinting));
        _isInitialising = false;
    }

    /// <summary>Supplies the shell window handle the preview is centred on.</summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    /// <summary>The selected entry mode, counted from the RadioButtons' order.</summary>
    [ObservableProperty]
    public partial int ModeIndex { get; set; } = RangeModeIndex;

    /// <summary>True when the page is printing a start-to-stop range.</summary>
    public bool IsRangeMode => ModeIndex == RangeModeIndex;

    /// <summary>True when the page is printing one location.</summary>
    public bool IsSingleMode => ModeIndex == SingleModeIndex;

    /// <summary>The range's start location as typed.</summary>
    [ObservableProperty]
    public partial string StartLocation { get; set; } = string.Empty;

    /// <summary>The range's stop location as typed.</summary>
    [ObservableProperty]
    public partial string StopLocation { get; set; } = string.Empty;

    /// <summary>The single location as typed.</summary>
    [ObservableProperty]
    public partial string SingleLocation { get; set; } = string.Empty;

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

    /// <summary>The validation message for the single location, or empty.</summary>
    [ObservableProperty]
    public partial string SingleLocationError { get; set; } = string.Empty;

    /// <summary>True when the single location has a validation message.</summary>
    public bool HasSingleLocationError => !string.IsNullOrEmpty(SingleLocationError);

    /// <summary>The range-level validation message, or empty.</summary>
    [ObservableProperty]
    public partial string ErrorMessage { get; set; } = string.Empty;

    /// <summary>True when the range has a validation message.</summary>
    public bool HasErrorMessage => !string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Every label the current input will print, with its Infor Visual state.</summary>
    [ObservableProperty]
    public partial ObservableCollection<Model_RackLabelLocationRow> Rows { get; set; } = new();

    /// <summary>The row whose label preview is shown.</summary>
    [ObservableProperty]
    public partial Model_RackLabelLocationRow? SelectedRow { get; set; }

    /// <summary>The selected label's thumbnail, or <c>null</c> while it is being drawn.</summary>
    [ObservableProperty]
    public partial ImageSource? SelectedThumbnail { get; set; }

    /// <summary>True when a label thumbnail is ready.</summary>
    public bool HasSelectedThumbnail => SelectedThumbnail is not null;

    /// <summary>True when the thumbnail area shows its placeholder instead of an image.</summary>
    public bool ShowThumbnailPlaceholder => SelectedThumbnail is null;

    /// <summary>The selected row's location, or empty.</summary>
    public string SelectedLocationText => SelectedRow?.Location ?? string.Empty;

    /// <summary>The count and range sentence above the table.</summary>
    [ObservableProperty]
    public partial string SummaryText { get; set; } = string.Empty;

    /// <summary>True when the inputs are valid, every label exists in Infor Visual and no check is running.</summary>
    public bool CanPreview =>
        !IsBusy
        && Rows.Count > 0
        && Rows.All(static row => row.Exists)
        && string.IsNullOrEmpty(StartLocationError)
        && string.IsNullOrEmpty(StopLocationError)
        && string.IsNullOrEmpty(SingleLocationError)
        && string.IsNullOrEmpty(ErrorMessage);

    /// <summary>Validates the single location and rebuilds its one-row table.</summary>
    public async Task ValidateSingleLocationAsync()
    {
        if (!IsSingleMode)
        {
            return;
        }

        var version = ++_validationVersion;
        SingleLocationError = string.Empty;
        ErrorMessage = string.Empty;

        var normalized = Helper_RackLabelLocation.Normalize(SingleLocation);
        SingleLocation = normalized;
        ClearResults();

        if (normalized.Length == 0)
        {
            return;
        }

        SetBusy(true);

        try
        {
            var result = await _rackService.ValidateLocationAsync(normalized);

            if (version != _validationVersion)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                ErrorMessage =
                    result.ErrorMessage
                    ?? $"Location '{normalized}' could not be verified against Infor Visual.";
                return;
            }

            var row = result.Data;
            var rows = new ObservableCollection<Model_RackLabelLocationRow> { row };
            Rows = rows;
            SelectedRow = row;
            SummaryText = $"This will generate 1 label for {row.Location}.";

            if (!row.Exists)
            {
                SingleLocationError =
                    $"Location '{row.Location}' was not found in Infor Visual.";
            }
        }
        catch (Exception exception)
        {
            if (version == _validationVersion)
            {
                ErrorMessage =
                    $"Location '{normalized}' could not be verified against Infor Visual: {exception.Message}";
                _logger.LogError(
                    $"The rack label single location could not be validated: {exception.Message}",
                    exception,
                    nameof(ViewModel_LabelPrinting_RackLabel)
                );
            }
        }
        finally
        {
            if (version == _validationVersion)
            {
                SetBusy(false);
            }
        }
    }

    /// <summary>
    /// Normalizes and validates the range fields, swaps a reversed range, generates every label and
    /// checks each one against Infor Visual.
    /// </summary>
    public async Task ValidateRangeAsync()
    {
        if (!IsRangeMode)
        {
            return;
        }

        var version = ++_validationVersion;
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;
        ErrorMessage = string.Empty;

        var start = Helper_RackLabelLocation.Normalize(StartLocation);
        var stop = Helper_RackLabelLocation.Normalize(StopLocation);
        StartLocation = start;
        StopLocation = stop;
        ClearResults();

        if (start.Length == 0 && stop.Length == 0)
        {
            return;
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

        if (!string.IsNullOrEmpty(StartLocationError) || !string.IsNullOrEmpty(StopLocationError))
        {
            SummaryText = "Correct the highlighted location to build the range.";
            return;
        }

        if (start.Length == 0 || stop.Length == 0)
        {
            await ValidateEnteredRangeEndpointAsync(
                start.Length > 0 ? start : stop,
                start.Length > 0,
                version
            );
            return;
        }

        var plan = Helper_RackLabelLocation.TryBuildRange(start, stop, out var error);

        if (plan is null)
        {
            ErrorMessage = error ?? "Enter a valid Start Location and Stop Location.";
            return;
        }

        StartLocation = plan.StartLocation;
        StopLocation = plan.StopLocation;
        SetBusy(true);

        try
        {
            var result = await _rackService.ValidateLocationsAsync(plan.Locations);

            if (version != _validationVersion)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                ErrorMessage =
                    result.ErrorMessage
                    ?? "The locations could not be verified against Infor Visual.";
                return;
            }

            var rows = new ObservableCollection<Model_RackLabelLocationRow>(result.Data);
            Rows = rows;
            SelectedRow = rows.FirstOrDefault();

            var missing = rows
                .Where(static row => !row.Exists)
                .Select(static row => row.Location)
                .ToList();

            if (missing.Count > 0)
            {
                ErrorMessage =
                    $"These locations do not exist in Infor Visual: {string.Join(", ", missing)}.";
            }

            SummaryText =
                plan.Locations.Count == 1
                    ? $"This will generate 1 label: {plan.StartLocation}."
                    : $"This will generate {plan.Locations.Count} labels, ranging from {plan.StartLocation} to {plan.StopLocation}.";
        }
        catch (Exception exception)
        {
            if (version == _validationVersion)
            {
                ErrorMessage =
                    $"The locations could not be verified against Infor Visual: {exception.Message}";
                _logger.LogError(
                    $"The rack label range could not be validated: {exception.Message}",
                    exception,
                    nameof(ViewModel_LabelPrinting_RackLabel)
                );
            }
        }
        finally
        {
            if (version == _validationVersion)
            {
                SetBusy(false);
            }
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

        ErrorMessage = string.Empty;
        var locations = Rows.Select(static row => row.Location).ToList();
        var ownerHandle = GetWindowHandle?.Invoke() ?? IntPtr.Zero;
        SetBusy(true);

        try
        {
            var result = await _labelPrinting.PreviewRackLabelsAsync(locations, ownerHandle);

            if (result.Outcome is Enum_PrintJobOutcome.Refused or Enum_PrintJobOutcome.Failed)
            {
                ErrorMessage =
                    result.Message ?? "The rack labels could not be prepared for printing.";
            }
        }
        catch (Exception exception)
        {
            ErrorMessage = $"The rack labels could not be prepared: {exception.Message}";
            _logger.LogError(
                $"The rack labels could not be previewed: {exception.Message}",
                exception,
                nameof(ViewModel_LabelPrinting_RackLabel)
            );
            _errorHandler.HandleException(
                exception,
                Enum_ErrorSeverity.Medium,
                nameof(PreviewAsync),
                nameof(ViewModel_LabelPrinting_RackLabel)
            );
        }
        finally
        {
            SetBusy(false);
        }
    }

    /// <summary>Clears every location, message, row and preview.</summary>
    [RelayCommand]
    public void Clear()
    {
        _validationVersion++;
        StartLocation = string.Empty;
        StopLocation = string.Empty;
        SingleLocation = string.Empty;
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;
        SingleLocationError = string.Empty;
        ErrorMessage = string.Empty;
        ClearResults();
    }

    partial void OnModeIndexChanged(int value)
    {
        if (_isInitialising)
        {
            return;
        }

        OnPropertyChanged(nameof(IsRangeMode));
        OnPropertyChanged(nameof(IsSingleMode));
        _validationVersion++;
        StartLocationError = string.Empty;
        StopLocationError = string.Empty;
        SingleLocationError = string.Empty;
        ErrorMessage = string.Empty;
        ClearResults();
    }

    partial void OnStartLocationErrorChanged(string value)
    {
        OnPropertyChanged(nameof(HasStartLocationError));
        NotifyPreviewState();
    }

    partial void OnStopLocationErrorChanged(string value)
    {
        OnPropertyChanged(nameof(HasStopLocationError));
        NotifyPreviewState();
    }

    partial void OnSingleLocationErrorChanged(string value)
    {
        OnPropertyChanged(nameof(HasSingleLocationError));
        NotifyPreviewState();
    }

    partial void OnErrorMessageChanged(string value)
    {
        OnPropertyChanged(nameof(HasErrorMessage));
        NotifyPreviewState();
    }

    partial void OnRowsChanged(ObservableCollection<Model_RackLabelLocationRow> value) =>
        NotifyPreviewState();

    partial void OnSelectedRowChanged(Model_RackLabelLocationRow? value)
    {
        OnPropertyChanged(nameof(SelectedLocationText));
        _ = UpdateThumbnailAsync(value);
    }

    partial void OnSelectedThumbnailChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(HasSelectedThumbnail));
        OnPropertyChanged(nameof(ShowThumbnailPlaceholder));
    }

    private async Task ValidateEnteredRangeEndpointAsync(
        string location,
        bool isStart,
        int version
    )
    {
        SetBusy(true);

        try
        {
            var result = await _rackService.ValidateLocationAsync(location);

            if (version != _validationVersion)
            {
                return;
            }

            if (!result.IsSuccess || result.Data is null)
            {
                ErrorMessage =
                    result.ErrorMessage
                    ?? $"Location '{location}' could not be verified against Infor Visual.";
                return;
            }

            if (!result.Data.Exists)
            {
                var message = $"Location '{result.Data.Location}' was not found in Infor Visual.";

                if (isStart)
                {
                    StartLocationError = message;
                }
                else
                {
                    StopLocationError = message;
                }
            }

            SummaryText = isStart
                ? "Enter a Stop Location to build the range."
                : "Enter a Start Location to build the range.";
        }
        catch (Exception exception)
        {
            if (version == _validationVersion)
            {
                ErrorMessage =
                    $"Location '{location}' could not be verified against Infor Visual: {exception.Message}";
                _logger.LogError(
                    $"The rack label endpoint could not be validated: {exception.Message}",
                    exception,
                    nameof(ViewModel_LabelPrinting_RackLabel)
                );
            }
        }
        finally
        {
            if (version == _validationVersion)
            {
                SetBusy(false);
            }
        }
    }

    private void ClearResults()
    {
        Rows = new ObservableCollection<Model_RackLabelLocationRow>();
        SelectedRow = null;
        SelectedThumbnail = null;
        SummaryText = string.Empty;
        NotifyPreviewState();
    }

    private void SetBusy(bool value)
    {
        IsBusy = value;
        NotifyPreviewState();
    }

    private void NotifyPreviewState() => OnPropertyChanged(nameof(CanPreview));

    private async Task UpdateThumbnailAsync(Model_RackLabelLocationRow? row)
    {
        var version = ++_thumbnailVersion;

        if (row is null)
        {
            SelectedThumbnail = null;
            return;
        }

        try
        {
            var location = row.Location;
            var bitmap = await Task.Run(
                () => _labelPrinting.RenderRackLabel(location, ThumbnailDotsPerInch)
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
                $"The rack label preview could not be drawn: {exception.Message}"
            );

            if (version == _thumbnailVersion)
            {
                SelectedThumbnail = null;
            }
        }
    }
}
