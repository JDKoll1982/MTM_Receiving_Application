using System;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml;
using MTM_Receiving_Application.Module_Core.Behaviors;
using MTM_Receiving_Application.Module_Core.Models.Enums;

namespace MTM_Receiving_Application.Module_Receiving.Models;
/// <summary>
/// Represents one load/skid of received material with all associated details.
/// Implements ObservableObject for data binding in WinUI 3.
/// </summary>
public partial class Model_ReceivingLoad : ObservableObject
{
    /// <summary>Display text for a blank heat/lot value; the stored value itself stays blank.</summary>
    public const string HeatLotDisplayFallback = "Nothing Entered";

    private static readonly Regex s_canonicalPoNumberPattern = new(
        @"^(?:PO-)?(?<digits>\d{1,6})(?<suffix>[Bb]?)$",
        RegexOptions.IgnoreCase
    );

    [ObservableProperty]
    public partial Guid LoadID { get; set; } = Guid.NewGuid();

    [ObservableProperty]
    public partial int? LabelDataRecordID { get; set; }

    [ObservableProperty]
    public partial int? HistoryRecordID { get; set; }

    [ObservableProperty]
    public partial bool IsSelected { get; set; }

    [ObservableProperty]
    public partial string PartID { get; set; } = string.Empty;

    /// <summary>
    /// The part type as recorded in storage (<c>part_type</c>). A stored row keeps that value,
    /// including an empty one, instead of a value derived from the part identifier.
    /// </summary>
    [ObservableProperty]
    public partial string PartType { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string? PoNumber { get; set; } // Nullable for non-PO items

    [ObservableProperty]
    public partial string PoLineNumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string SelectedPartSourcePONumber { get; set; } = string.Empty;

    [ObservableProperty]
    public partial int LoadNumber { get; set; }

    /// <summary>
    /// The recorded weight (<c>weight_quantity</c>). Read as stored: a history read never
    /// substitutes the issue quantity for it.
    /// </summary>
    [ObservableProperty]
    public partial decimal WeightQuantity { get; set; } = 0;

    /// <summary>
    /// The heat/lot number as stored. Blank stays blank in storage; views show
    /// <see cref="HeatLotNumberDisplay"/> instead.
    /// </summary>
    [ObservableProperty]
    public partial string HeatLotNumber { get; set; } = string.Empty;

    /// <summary>
    /// The lot's marking shape emoji, recorded when the lot was first seen. Empty when the
    /// line has no heat number or its part number is not on the enabled list.
    /// Persisted, so it is deliberately not ignored during session restore.
    /// </summary>
    [ObservableProperty]
    public partial string HeatShapeCode { get; set; } = string.Empty;

    /// <summary>
    /// The lot's marking color code. Always set and cleared together with the shape.
    /// </summary>
    [ObservableProperty]
    public partial string HeatColorCode { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InitialLocation { get; set; } = string.Empty; // Optional, validated only when populated

    [ObservableProperty]
    public partial int RemainingQuantity { get; set; }

    [ObservableProperty]
    public partial int PackagesPerLoad { get; set; } = 0; // Default to 0 (blank)

    [ObservableProperty]
    public partial string PackageTypeName { get; set; } = nameof(Enum_PackageType.Skid);

    [ObservableProperty]
    public partial Enum_PackageType PackageType { get; set; } = Enum_PackageType.Skid;

    [ObservableProperty]
    public partial decimal WeightPerPackage { get; set; }

    [ObservableProperty]
    public partial bool IsNonPOItem { get; set; }

    /// <summary>
    /// The receipt date and time (<c>received_date</c>). Read as stored: a history read never
    /// substitutes the creation time for it.
    /// </summary>
    [ObservableProperty]
    public partial DateTime ReceivedDate { get; set; } = DateTime.Now;

    /// <summary>
    /// Persistence timestamp for the row: the label-queue insert time for current labels and
    /// the archived received timestamp for history rows. Null for loads that exist only in
    /// the in-memory session. Together with the part it identifies the skids saved together.
    /// </summary>
    [ObservableProperty]
    [JsonIgnore]
    public partial DateTime? CreatedAt { get; set; }

    [ObservableProperty]
    public partial string? UserId { get; set; }

    [ObservableProperty]
    public partial string UserSetCustomerName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UserSetVariable { get; set; } = string.Empty;

    [ObservableProperty]
    [JsonIgnore]
    public partial Visibility UserSetVariableFieldVisibility { get; set; } = Visibility.Collapsed;

    [ObservableProperty]
    [JsonIgnore]
    public partial string UserSetVariableFieldHeaderText { get; set; } = "User Set Variable";

    [ObservableProperty]
    [JsonIgnore]
    public partial string UserSetVariableFieldPlaceholderText { get; set; } = "Enter variable value";

    [ObservableProperty]
    [JsonIgnore]
    public partial string UserSetVariableAccessibilityName { get; set; } = "User Set Variable";

    [ObservableProperty]
    public partial int EmployeeNumber { get; set; }

    [ObservableProperty]
    public partial bool IsQualityHoldRequired { get; set; }

    [ObservableProperty]
    public partial bool IsQualityHoldAcknowledged { get; set; }

    [ObservableProperty]
    public partial bool IsReprint { get; set; }

    [ObservableProperty]
    public partial string QualityHoldRestrictionType { get; set; } = string.Empty;

    // Additional fields from Infor Visual / PO data
    [ObservableProperty]
    public partial string PartDescription { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string UnitOfMeasure { get; set; } = "EA";

    [ObservableProperty]
    public partial decimal QtyOrdered { get; set; }

    [ObservableProperty]
    public partial string PoVendor { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string PoStatus { get; set; } = string.Empty;

    [ObservableProperty]
    public partial DateTime? PoDueDate { get; set; }

    public string PackageTypeDisplayName =>
        string.IsNullOrWhiteSpace(PackageTypeName) ? PackageType.ToString() : PackageTypeName;

    partial void OnPartIDChanged(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return;

        // Package count intentionally stays at its blank default (0) so the Package Type step
        // opens with empty boxes and Auto-Fill can copy counts down the grid. Rows left blank
        // fall back to a single package when the step is completed.
        try
        {
            var upperValue = value.ToUpperInvariant();
            if (upperValue.Contains("MMC"))
            {
                PackageType = Enum_PackageType.Coil;
                if (!HasStoredIdentity)
                {
                    PartType = "Coil"; // Set part type for validation
                }
            }
            else if (upperValue.Contains("MMF"))
            {
                PackageType = Enum_PackageType.Sheet;
                if (!HasStoredIdentity)
                {
                    PartType = "Sheet"; // Set part type for validation
                }
            }
            else if (!HasStoredIdentity)
            {
                // Default for non-MMC/MMF parts (tubes, etc.)
                PartType = "Standard";
            }
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine(
                $"[Model_ReceivingLoad] OnPartIDChanged error: {ex.Message}"
            );
        }

        OnPropertyChanged(nameof(BatchKey));
    }

    partial void OnPackageTypeChanged(Enum_PackageType value)
    {
        PackageTypeName = value.ToString();
        OnPropertyChanged(nameof(PackageTypeDisplayName));
    }

    partial void OnPoNumberChanged(string? value)
    {
        var normalizedPoNumber = NormalizePoNumber(value);
        if (string.Equals(value, normalizedPoNumber, StringComparison.Ordinal))
        {
            return;
        }

        PoNumber = normalizedPoNumber;
    }

    partial void OnHeatLotNumberChanged(string value)
    {
        OnPropertyChanged(nameof(HeatLotNumberDisplay));

        var normalizedHeatLotNumber = NormalizeHeatLotNumber(value);
        if (string.Equals(value, normalizedHeatLotNumber, StringComparison.Ordinal))
        {
            return;
        }

        HeatLotNumber = normalizedHeatLotNumber;
    }

    partial void OnPackageTypeNameChanged(string value)
    {
        if (Enum.TryParse<Enum_PackageType>(value, out var result))
        {
            if (PackageType != result)
            {
                PackageType = result;
            }
        }

        OnPropertyChanged(nameof(PackageTypeDisplayName));
    }

    /// <summary>
    /// Calculates and updates WeightPerPackage when quantity or package count changes.
    /// </summary>
    partial void OnWeightQuantityChanged(decimal value)
    {
        CalculateWeightPerPackage();
    }

    partial void OnWeightPerPackageChanged(decimal value)
    {
        OnPropertyChanged(nameof(WeightPerPackageDisplay));
        OnPropertyChanged(nameof(WeightPerPackageValueDisplay));
    }

    /// <summary>
    /// Calculates and updates WeightPerPackage when package count changes.
    /// </summary>
    partial void OnPackagesPerLoadChanged(int value)
    {
        CalculateWeightPerPackage();
    }

    partial void OnReceivedDateChanged(DateTime value)
    {
        OnPropertyChanged(nameof(ReceivedDateOffset));
    }

    partial void OnCreatedAtChanged(DateTime? value)
    {
        OnPropertyChanged(nameof(BatchKey));
    }

    partial void OnUnitOfMeasureChanged(string value)
    {
        OnPropertyChanged(nameof(WeightPerPackageLabel));
        OnPropertyChanged(nameof(WeightPerPackageDisplay));
        OnPropertyChanged(nameof(WeightPerPackageValueDisplay));
    }

    /// <summary>
    /// Calculates the per-package quantity by dividing the entered quantity across packages.
    /// </summary>
    private void CalculateWeightPerPackage()
    {
        if (PackagesPerLoad > 0)
        {
            WeightPerPackage = Math.Ceiling(WeightQuantity / PackagesPerLoad);
        }
        else
        {
            WeightPerPackage = 0;
        }
    }

    /// <summary>
    /// Gets the label shown for the per-package quantity in Guided Mode.
    /// </summary>
    public string WeightPerPackageLabel => $"{GetDisplayUnitOfMeasure()} per Package";

    /// <summary>
    /// Gets the formatted per-package quantity value with the Infor Visual unit type.
    /// </summary>
    public string WeightPerPackageValueDisplay =>
        $"{WeightPerPackage:F0} {GetDisplayUnitOfMeasure()}";

    /// <summary>
    /// Display property for review grid showing per-package quantity with unit.
    /// </summary>
    public string WeightPerPackageDisplay =>
        $"{WeightPerPackage:F0} {GetDisplayUnitOfMeasure()} per {PackageTypeName}";

    /// <summary>
    /// Display property for PO number handling null values.
    /// </summary>
    public string PONumberDisplay => string.IsNullOrEmpty(PoNumber) ? "N/A" : PoNumber;

    /// <summary>
    /// Display property for the heat/lot column: a blank heat/lot reads
    /// <see cref="HeatLotDisplayFallback"/> while <see cref="HeatLotNumber"/> stays blank in storage.
    /// </summary>
    public string HeatLotNumberDisplay =>
        string.IsNullOrWhiteSpace(HeatLotNumber) ? HeatLotDisplayFallback : HeatLotNumber;

    /// <summary>
    /// Date-only view of <see cref="ReceivedDate"/> used by the Edit Mode date editor.
    /// Assigning a date keeps the existing time of day so the row keeps its place in
    /// the save sequence. A null assignment (the editor was cleared) is ignored.
    /// </summary>
    public DateTimeOffset? ReceivedDateOffset
    {
        get => new(ReceivedDate);
        set
        {
            if (value is not { } date)
            {
                return;
            }

            var updated = date.Date.Add(ReceivedDate.TimeOfDay);
            if (ReceivedDate != updated)
            {
                ReceivedDate = updated;
            }
        }
    }

    /// <summary>
    /// Identity of the skid group this row was saved with: the part plus the second it was
    /// persisted. Rows still held in the session share an "unsaved" key, so a part entered
    /// in one go stays grouped before it reaches the database.
    /// </summary>
    public string BatchKey =>
        CreatedAt.HasValue
            ? $"{PartID}|{CreatedAt.Value.Ticks / TimeSpan.TicksPerSecond}"
            : $"{PartID}|unsaved";

    /// <summary>
    /// Display property for load number (used in DataTemplates where x:Bind cannot call into the parent ViewModel).
    /// </summary>
    public string LoadDisplayText => $"Load {LoadNumber}";

    // A row read from receiving_history or receiving_label_data carries its recorded part type,
    // which must stay as stored until the operator edits it.
    private bool HasStoredIdentity => HistoryRecordID.HasValue || LabelDataRecordID.HasValue;

    private string GetDisplayUnitOfMeasure()
    {
        return string.IsNullOrWhiteSpace(UnitOfMeasure)
            ? "Units"
            : UnitOfMeasure.Trim().ToUpperInvariant();
    }

    private static string? NormalizePoNumber(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmedValue = value.Trim();
        var match = s_canonicalPoNumberPattern.Match(trimmedValue);
        if (!match.Success)
        {
            return trimmedValue;
        }

        var digits = match.Groups["digits"].Value;
        var suffix = match.Groups["suffix"].Value.ToUpperInvariant();
        return $"PO-{digits.PadLeft(6, '0')}{suffix}";
    }

    private static string NormalizeHeatLotNumber(string value)
    {
        return Behavior_TextBoxCharacterCasing.NormalizeText(value);
    }
}
