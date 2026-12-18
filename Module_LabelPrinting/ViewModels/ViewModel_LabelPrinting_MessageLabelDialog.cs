using System;
using System.Collections.Generic;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using Microsoft.UI.Xaml.Media.Imaging;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Helpers;
using MTM_Receiving_Application.Module_LabelPrinting.Models;

namespace MTM_Receiving_Application.Module_LabelPrinting.ViewModels;

/// <summary>The Message Label modal's view model.</summary>
public partial class ViewModel_LabelPrinting_MessageLabelDialog : ObservableObject
{
    private const float ThumbnailDotsPerInch = 120f;

    private const int PurchaseOrderDelayMilliseconds = 350;

    private const string SendToLine1 = "Send To";

    private const string VitsDriveName = "Vits Drive";

    private const string ExpoDriveName = "Expo Drive";

    private readonly IService_LabelPrinting? _labelPrinting;
    private readonly IService_InforVisual? _inforVisual;
    private readonly IService_LoggingUtility? _logger;

    private int _previewVersion;
    private int _purchaseOrderVersion;
    private string _validatedPurchaseOrder = string.Empty;
    private CancellationTokenSource? _purchaseOrderDelay;
    private bool _hasSendToPreset;
    private bool _isSwitchingSendToPreset;
    private string _savedLine1 = string.Empty;
    private string _savedLine2 = string.Empty;
    private string _savedBottomLabel =
        Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention;
    private string _savedBottomText = string.Empty;

    /// <summary>Creates the modal view model with the bottom caption set to Attention.</summary>
    /// <param name="labelPrinting">Renders the live preview; optional for tests.</param>
    /// <param name="inforVisual">Validates a PO number and resolves its vendor name.</param>
    /// <param name="logger">The application log.</param>
    public ViewModel_LabelPrinting_MessageLabelDialog(
        IService_LabelPrinting? labelPrinting = null,
        IService_InforVisual? inforVisual = null,
        IService_LoggingUtility? logger = null
    )
    {
        _labelPrinting = labelPrinting;
        _inforVisual = inforVisual;
        _logger = logger;
    }

    /// <summary>The bottom-line caption choices.</summary>
    public IReadOnlyList<string> BottomLabelOptions { get; } =
        (string[])
            [
                Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention,
                Helper_PrintLabelsDocumentInputs.MessageBottomLabelPurchaseOrder,
            ];

    /// <summary>The most labels one run can build.</summary>
    public int MaximumLabels => Helper_PrintLabelsDocumentInputs.MaximumMessageLabelCount;

    /// <summary>True to apply the fixed Send To / Vits Drive message with an Attention bottom line.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditMessage))]
    public partial bool IsSendToVitsDrive { get; set; }

    /// <summary>True to apply the fixed Send To / Expo Drive message with an Attention bottom line.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(CanEditMessage))]
    public partial bool IsSendToExpoDrive { get; set; }

    /// <summary>The main message line, or the CO-/WO- number.</summary>
    [ObservableProperty]
    public partial string Line1 { get; set; } = string.Empty;

    /// <summary>The optional second message line.</summary>
    [ObservableProperty]
    public partial string Line2 { get; set; } = string.Empty;

    /// <summary>The bottom-right caption: Attention or PO Number.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPurchaseOrderBottom))]
    [NotifyPropertyChangedFor(nameof(ValueHeader))]
    [NotifyPropertyChangedFor(nameof(ValuePlaceholder))]
    public partial string BottomLabel { get; set; } =
        Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention;

    /// <summary>The bottom-right value: the attention text or the PO number.</summary>
    [ObservableProperty]
    public partial string BottomText { get; set; } = string.Empty;

    /// <summary>The vendor resolved for the selected PO number.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasVendorName))]
    [NotifyPropertyChangedFor(nameof(VendorDisplay))]
    public partial string VendorName { get; set; } = string.Empty;

    /// <summary>How many labels to print, as the NumberBox supplies it.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(LabelCount))]
    [NotifyPropertyChangedFor(nameof(PreviewSummary))]
    public partial double HowManyValue { get; set; } = 1;

    /// <summary>True to print the box-count line on every label.</summary>
    [ObservableProperty]
    public partial bool IsBoxCounted { get; set; }

    /// <summary>The box name or prefix printed by the box-count line.</summary>
    [ObservableProperty]
    public partial string BoxName { get; set; } = string.Empty;

    /// <summary>The PO-number validation or lookup message, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasPurchaseOrderError))]
    public partial string PurchaseOrderError { get; set; } = string.Empty;

    /// <summary>The validation message shown in the modal, or empty.</summary>
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasValidationMessage))]
    public partial string ValidationMessage { get; set; } = string.Empty;

    /// <summary>The live label preview, or <c>null</c> while it is being drawn.</summary>
    [ObservableProperty]
    public partial ImageSource? SelectedThumbnail { get; set; }

    /// <summary>True while the preview is being redrawn.</summary>
    [ObservableProperty]
    public partial bool IsPreviewUpdating { get; set; }

    /// <summary>True when the message lines and bottom label can be edited.</summary>
    public bool CanEditMessage => !IsSendToVitsDrive && !IsSendToExpoDrive;

    /// <summary>True when the bottom line is a validated PO number.</summary>
    public bool IsPurchaseOrderBottom =>
        string.Equals(
            BottomLabel?.Trim(),
            Helper_PrintLabelsDocumentInputs.MessageBottomLabelPurchaseOrder,
            StringComparison.OrdinalIgnoreCase
        );

    /// <summary>The value box's header for the selected bottom line.</summary>
    public string ValueHeader => IsPurchaseOrderBottom ? "PO Number" : "Attention text";

    /// <summary>The value box's placeholder for the selected bottom line.</summary>
    public string ValuePlaceholder =>
        IsPurchaseOrderBottom ? "e.g. PO-073464" : "Optional bottom-right text";

    /// <summary>The rounded, clamped label count for a print run.</summary>
    public int LabelCount =>
        Math.Clamp(
            (int)Math.Round(HowManyValue, MidpointRounding.AwayFromZero),
            1,
            MaximumLabels
        );

    /// <summary>The preview card's summary line.</summary>
    public string PreviewSummary =>
        $"{LabelCount} {(LabelCount == 1 ? "label" : "labels")} | 6 x 4 in landscape";

    /// <summary>True when the PO-number lookup reported an error.</summary>
    public bool HasPurchaseOrderError => !string.IsNullOrEmpty(PurchaseOrderError);

    /// <summary>True when a vendor name was resolved for the PO number.</summary>
    public bool HasVendorName => !string.IsNullOrEmpty(VendorName);

    /// <summary>The vendor line shown beside the PO input.</summary>
    public string VendorDisplay => HasVendorName ? $"Vendor: {VendorName}" : string.Empty;

    /// <summary>True when the validation message has text.</summary>
    public bool HasValidationMessage => !string.IsNullOrEmpty(ValidationMessage);

    /// <summary>True when a label thumbnail is ready.</summary>
    public bool HasSelectedThumbnail => SelectedThumbnail is not null;

    /// <summary>True when the thumbnail area shows its placeholder instead of an image.</summary>
    public bool ShowThumbnailPlaceholder => SelectedThumbnail is null;

    partial void OnIsSendToVitsDriveChanged(bool value)
    {
        if (value && IsSendToExpoDrive)
        {
            _isSwitchingSendToPreset = true;
            IsSendToExpoDrive = false;
            _isSwitchingSendToPreset = false;
        }

        if (!_isSwitchingSendToPreset)
        {
            ApplySendToPreset();
        }
    }

    partial void OnIsSendToExpoDriveChanged(bool value)
    {
        if (value && IsSendToVitsDrive)
        {
            _isSwitchingSendToPreset = true;
            IsSendToVitsDrive = false;
            _isSwitchingSendToPreset = false;
        }

        if (!_isSwitchingSendToPreset)
        {
            ApplySendToPreset();
        }
    }

    private void ApplySendToPreset()
    {
        var driveName = IsSendToVitsDrive
            ? VitsDriveName
            : IsSendToExpoDrive
                ? ExpoDriveName
                : null;

        if (driveName is not null)
        {
            var isEnteringPreset = !_hasSendToPreset;
            if (isEnteringPreset)
            {
                _savedLine1 = Line1;
                _savedLine2 = Line2;
                _savedBottomLabel = BottomLabel;
                _savedBottomText = BottomText;
                _hasSendToPreset = true;
            }

            Line1 = SendToLine1;
            Line2 = driveName;

            if (isEnteringPreset)
            {
                BottomLabel = Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention;
                BottomText = string.Empty;
            }
        }
        else if (_hasSendToPreset)
        {
            _hasSendToPreset = false;
            Line1 = _savedLine1;
            Line2 = _savedLine2;
            BottomLabel = string.IsNullOrWhiteSpace(_savedBottomLabel)
                ? Helper_PrintLabelsDocumentInputs.MessageBottomLabelAttention
                : _savedBottomLabel;
            BottomText = _savedBottomText;
        }

        _ = RefreshPreviewAsync();
    }

    partial void OnLine1Changed(string value) => _ = RefreshPreviewAsync();

    partial void OnLine2Changed(string value) => _ = RefreshPreviewAsync();

    partial void OnBottomLabelChanged(string value)
    {
        CancelPurchaseOrderDelay();
        _validatedPurchaseOrder = string.Empty;
        _purchaseOrderVersion++;
        VendorName = string.Empty;
        PurchaseOrderError = string.Empty;

        if (BottomText.Length > 0)
        {
            BottomText = string.Empty;
        }

        _ = RefreshPreviewAsync();
    }

    partial void OnBottomTextChanged(string value)
    {
        if (IsPurchaseOrderBottom)
        {
            CancelPurchaseOrderDelay();
            _validatedPurchaseOrder = string.Empty;
            VendorName = string.Empty;

            if (string.IsNullOrWhiteSpace(value))
            {
                PurchaseOrderError = string.Empty;
            }
            else
            {
                SchedulePurchaseOrderValidation();
            }
        }

        _ = RefreshPreviewAsync();
    }

    partial void OnIsBoxCountedChanged(bool value) => _ = RefreshPreviewAsync();

    partial void OnBoxNameChanged(string value) => _ = RefreshPreviewAsync();

    partial void OnHowManyValueChanged(double value) => _ = RefreshPreviewAsync();

    partial void OnSelectedThumbnailChanged(ImageSource? value)
    {
        OnPropertyChanged(nameof(HasSelectedThumbnail));
        OnPropertyChanged(nameof(ShowThumbnailPlaceholder));
    }

    /// <summary>Builds the input record passed to validation.</summary>
    /// <returns>The modal inputs.</returns>
    public Model_PrintLabels_MessageLabelInput BuildInput() =>
        new(Line1, Line2, BottomLabel, BottomText, LabelCount, IsBoxCounted, BoxName);

    /// <summary>Builds the content shown in the live preview for one label.</summary>
    /// <returns>The preview label content, numbered 1 of the run.</returns>
    public Model_MessageLabelContent BuildPreviewContent()
    {
        var input = BuildInput();

        return new Model_MessageLabelContent(
            input.Line1,
            input.Line2,
            input.BottomLabel,
            input.BottomText,
            IsPurchaseOrderBottom ? VendorName : string.Empty,
            input.IsBoxCounted,
            input.BoxName,
            1,
            input.LabelCount
        );
    }

    /// <summary>Builds one label content per printed label, numbered from 1 through the total.</summary>
    /// <returns>The labels in print order.</returns>
    public IReadOnlyList<Model_MessageLabelContent> BuildLabels()
    {
        var input = BuildInput();
        var vendor = IsPurchaseOrderBottom ? VendorName : string.Empty;

        return Enumerable
            .Range(1, input.LabelCount)
            .Select(number => new Model_MessageLabelContent(
                input.Line1,
                input.Line2,
                input.BottomLabel,
                input.BottomText,
                vendor,
                input.IsBoxCounted,
                input.BoxName,
                number,
                input.LabelCount
            ))
            .ToList();
    }

    /// <summary>Validates the modal inputs and records the message for the modal.</summary>
    /// <returns>True when valid.</returns>
    public bool Validate()
    {
        var validation = Helper_PrintLabelsDocumentInputs.ValidateMessageLabel(BuildInput());
        ValidationMessage = validation ?? string.Empty;
        return validation is null;
    }

    /// <summary>
    /// Validates the modal inputs and, when PO Number is the bottom label, confirms the PO exists in
    /// Infor Visual before the preview or print run starts.
    /// </summary>
    /// <returns>True when valid.</returns>
    public async Task<bool> ValidateAsync()
    {
        CancelPurchaseOrderDelay();

        if (!Validate())
        {
            return false;
        }

        if (IsPurchaseOrderBottom)
        {
            var valid = await ValidatePurchaseOrderAsync(BottomText);
            if (!valid)
            {
                ValidationMessage = PurchaseOrderError;
                return false;
            }
        }

        ValidationMessage = string.Empty;
        return true;
    }

    /// <summary>
    /// Checks the PO number against Infor Visual and loads its vendor name. A valid lookup updates the
    /// preview so the vendor appears on the label.
    /// </summary>
    /// <param name="poNumber">The PO number typed in the bottom line.</param>
    /// <returns>True when the PO exists and is ready to print.</returns>
    public async Task<bool> ValidatePurchaseOrderAsync(string? poNumber)
    {
        var text = poNumber?.Trim() ?? string.Empty;
        var normalized = Helper_DunnagePoNumber.FormatForEntry(text);

        if (text.Length == 0 || !Helper_DunnagePoNumber.IsValidLookupInput(normalized))
        {
            _validatedPurchaseOrder = string.Empty;
            VendorName = string.Empty;
            PurchaseOrderError =
                text.Length == 0 ? string.Empty : "Enter a valid PO number such as PO-073464.";
            return false;
        }

        if (
            string.Equals(normalized, _validatedPurchaseOrder, StringComparison.OrdinalIgnoreCase)
            && PurchaseOrderError.Length == 0
        )
        {
            return true;
        }

        var version = ++_purchaseOrderVersion;

        if (_inforVisual is null)
        {
            _validatedPurchaseOrder = string.Empty;
            VendorName = string.Empty;
            PurchaseOrderError = "PO validation is not available right now.";
            return false;
        }

        try
        {
            var result = await _inforVisual.GetPOWithPartsAsync(normalized);
            if (version != _purchaseOrderVersion)
            {
                return false;
            }

            if (!result.IsSuccess)
            {
                _validatedPurchaseOrder = string.Empty;
                VendorName = string.Empty;
                PurchaseOrderError = $"Could not validate {normalized}: {result.ErrorMessage}";
                return false;
            }

            if (result.Data is null)
            {
                _validatedPurchaseOrder = string.Empty;
                VendorName = string.Empty;
                PurchaseOrderError = $"{normalized} was not found in Infor Visual.";
                return false;
            }

            _validatedPurchaseOrder = normalized;
            VendorName = result.Data.Vendor?.Trim() ?? string.Empty;
            PurchaseOrderError = string.Empty;
            _ = RefreshPreviewAsync();
            return true;
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                $"PO number validation failed for {normalized}: {exception.Message}"
            );

            if (version == _purchaseOrderVersion)
            {
                _validatedPurchaseOrder = string.Empty;
                VendorName = string.Empty;
                PurchaseOrderError = $"Could not validate {normalized}: {exception.Message}";
            }

            return false;
        }
    }

    /// <summary>Redraws the live label preview from the current modal inputs.</summary>
    /// <returns>A task that completes when the preview has been redrawn.</returns>
    public async Task RefreshPreviewAsync()
    {
        var version = ++_previewVersion;

        if (_labelPrinting is null)
        {
            SelectedThumbnail = null;
            IsPreviewUpdating = false;
            return;
        }

        var content = BuildPreviewContent();
        IsPreviewUpdating = true;

        try
        {
            var bitmap = await Task.Run(
                () => _labelPrinting.RenderMessageLabel(content, ThumbnailDotsPerInch)
            );

            if (version != _previewVersion)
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

                if (version == _previewVersion)
                {
                    SelectedThumbnail = image;
                }
            }
        }
        catch (Exception exception)
        {
            _logger?.LogWarning(
                $"The message label preview could not be drawn: {exception.Message}"
            );

            if (version == _previewVersion)
            {
                SelectedThumbnail = null;
            }
        }
        finally
        {
            if (version == _previewVersion)
            {
                IsPreviewUpdating = false;
            }
        }
    }

    private void SchedulePurchaseOrderValidation()
    {
        CancelPurchaseOrderDelay();
        _purchaseOrderDelay = new CancellationTokenSource();
        var token = _purchaseOrderDelay.Token;
        var text = BottomText;
        _ = DelayAndValidatePurchaseOrderAsync(text, token);
    }

    private async Task DelayAndValidatePurchaseOrderAsync(
        string text,
        CancellationToken cancellationToken
    )
    {
        try
        {
            await Task.Delay(PurchaseOrderDelayMilliseconds, cancellationToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        await ValidatePurchaseOrderAsync(text);
    }

    private void CancelPurchaseOrderDelay()
    {
        var previous = _purchaseOrderDelay;
        _purchaseOrderDelay = null;

        if (previous is null)
        {
            return;
        }

        previous.Cancel();
        previous.Dispose();
    }
}
