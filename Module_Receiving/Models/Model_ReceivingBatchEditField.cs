using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Receiving.Models;

/// <summary>The fields a batch may change, in the order the window lists them.</summary>
public enum Enum_ReceivingBatchFieldKey
{
    PartId = 0,
    HeatLot = 1,
    Location = 2,
    WeightQuantity = 3,
    PackagesPerLoad = 4,
    PackageType = 5,
    PoNumber = 6,
    UserSetVariable = 7,
    CustomerVariable = 8,
}

/// <summary>What to do with the typed value on each selected row.</summary>
public enum Enum_ReceivingBatchOperation
{
    Set = 0,
    Add = 1,
    Subtract = 2,
    ScaleBy = 3,
    Distribute = 4,
}

/// <summary>How a typed value has to be read before it is written onto a row.</summary>
public enum Enum_ReceivingBatchFieldKind
{
    Text = 0,
    Integer = 1,
    Decimal = 2,
    PackageType = 3,
}

/// <summary>
/// One row in the batch edit window: an editable field, its current value across the selection, the
/// operator's toggle and new value, and its findings.
/// </summary>
/// <remarks>
/// This is the only field catalogue in the application. A second one would let the Edit Mode batch
/// panel and the batch window disagree about what a field is called and how its value is read.
/// </remarks>
public partial class Model_ReceivingBatchEditField : ObservableObject
{
    public required Enum_ReceivingBatchFieldKey FieldKey { get; init; }

    public required Enum_ReceivingBatchFieldKind Kind { get; init; }

    /// <summary>The settings key the header text is read from.</summary>
    public required string HeaderKey { get; init; }

    /// <summary>The header shown to the operator, read from <see cref="HeaderKey"/>.</summary>
    [ObservableProperty]
    public partial string Header { get; set; } = string.Empty;

    /// <summary>The apply toggle. Off means every selected skid keeps its own value.</summary>
    [ObservableProperty]
    public partial bool IsOverridden { get; set; }

    /// <summary>What to do with <see cref="NewValueText"/>; only meaningful for numeric fields.</summary>
    [ObservableProperty]
    public partial Enum_ReceivingBatchOperation Operation { get; set; } = Enum_ReceivingBatchOperation.Set;

    /// <summary>The operand. Ignored when the operation is Distribute, which splits the value.</summary>
    [ObservableProperty]
    public partial decimal? OperationValue { get; set; }

    /// <summary>
    /// The single shared value, or the mixed literal when the selected skids disagree, or the blank
    /// literal. Never the first skid's value.
    /// </summary>
    [ObservableProperty]
    public partial string CurrentValueText { get; set; } = string.Empty;

    /// <summary>How many distinct values the selection holds, with blank counted separately.</summary>
    [ObservableProperty]
    public partial int DistinctValueCount { get; set; }

    /// <summary>What the operator typed, kept as text so a bad value can be shown back unchanged.</summary>
    [ObservableProperty]
    public partial string NewValueText { get; set; } = string.Empty;

    /// <summary>Mirrors the lookup control so the window has one busy concept.</summary>
    [ObservableProperty]
    public partial bool IsValidationInProgress { get; set; }

    /// <summary>Every finding for this field, in severity order.</summary>
    public ObservableCollection<Model_ReceivingBatchFinding> Findings { get; } = new();

    /// <summary>True for the fields that accept an operation other than Set.</summary>
    public bool IsNumeric =>
        Kind is Enum_ReceivingBatchFieldKind.Integer or Enum_ReceivingBatchFieldKind.Decimal;

    /// <summary>The operations this field offers. Only the numeric fields use more than Set.</summary>
    public IReadOnlyList<Model_ReceivingBatchOperationOption> OperationOptions =>
        IsNumeric ? s_numericOperations : s_setOnly;

    private static readonly IReadOnlyList<Model_ReceivingBatchOperationOption> s_setOnly =
    (Model_ReceivingBatchOperationOption[])[
        new()
        {
            Key = Enum_ReceivingBatchOperation.Set,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationSet,
        },
    ];

    private static readonly IReadOnlyList<Model_ReceivingBatchOperationOption> s_numericOperations =
    (Model_ReceivingBatchOperationOption[])[
        new()
        {
            Key = Enum_ReceivingBatchOperation.Set,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationSet,
        },
        new()
        {
            Key = Enum_ReceivingBatchOperation.Add,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationAdd,
        },
        new()
        {
            Key = Enum_ReceivingBatchOperation.Subtract,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationSubtract,
        },
        new()
        {
            Key = Enum_ReceivingBatchOperation.ScaleBy,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationScaleBy,
        },
        new()
        {
            Key = Enum_ReceivingBatchOperation.Distribute,
            LabelKey = Settings.ReceivingSettingsKeys.BatchEdit.UiTextKeys.OperationDistribute,
        },
    ];

    /// <summary>
    /// Reads <see cref="NewValueText"/> as the field's own type. A value that cannot be read is
    /// refused with a reason instead of being coerced, because one typo would otherwise be written
    /// onto every selected row.
    /// </summary>
    public bool TryRead(out object? value, out string error)
    {
        value = null;
        error = string.Empty;
        var trimmed = NewValueText?.Trim() ?? string.Empty;

        if (trimmed.Length == 0)
        {
            error = $"{Header} needs a value first.";
            return false;
        }

        switch (Kind)
        {
            case Enum_ReceivingBatchFieldKind.Integer when int.TryParse(trimmed, out var number):
                value = number;
                return true;

            case Enum_ReceivingBatchFieldKind.Integer:
                error = $"{Header} needs a whole number, for example 1.";
                return false;

            case Enum_ReceivingBatchFieldKind.Decimal
                when decimal.TryParse(
                    trimmed,
                    System.Globalization.NumberStyles.Number,
                    System.Globalization.CultureInfo.CurrentCulture,
                    out var amount
                ):
                value = amount;
                return true;

            case Enum_ReceivingBatchFieldKind.Decimal:
                error = $"{Header} needs a number, for example 1250.5.";
                return false;

            case Enum_ReceivingBatchFieldKind.PackageType:
                var match = MatchPackageType(trimmed);
                if (match is not null)
                {
                    value = match;
                    return true;
                }

                error =
                    $"{Header} must be one of {string.Join(", ", Enum.GetNames<Module_Core.Models.Enums.Enum_PackageType>())}.";
                return false;

            default:
                value = trimmed;
                return true;
        }
    }

    /// <summary>The label, so a combo box does not announce the type name.</summary>
    public override string ToString() => Header;

    /// <summary>
    /// Reads one batch field off a row. This is the only place that decides which member of
    /// <see cref="Model_ReceivingLoad"/> a batch field means.
    /// </summary>
    public static string ReadValue(Model_ReceivingLoad load, Enum_ReceivingBatchFieldKey key)
    {
        ArgumentNullException.ThrowIfNull(load);

        return key switch
        {
            Enum_ReceivingBatchFieldKey.PartId => load.PartID?.Trim() ?? string.Empty,
            Enum_ReceivingBatchFieldKey.HeatLot => load.HeatLotNumber?.Trim() ?? string.Empty,
            Enum_ReceivingBatchFieldKey.Location => load.InitialLocation?.Trim() ?? string.Empty,
            Enum_ReceivingBatchFieldKey.WeightQuantity => load.WeightQuantity.ToString(
                System.Globalization.CultureInfo.CurrentCulture
            ),
            Enum_ReceivingBatchFieldKey.PackagesPerLoad => load.PackagesPerLoad.ToString(
                System.Globalization.CultureInfo.CurrentCulture
            ),
            Enum_ReceivingBatchFieldKey.PackageType => load.PackageTypeName ?? string.Empty,
            Enum_ReceivingBatchFieldKey.PoNumber => load.PoNumber?.Trim() ?? string.Empty,
            Enum_ReceivingBatchFieldKey.UserSetVariable => load.UserSetVariable?.Trim()
                ?? string.Empty,
            Enum_ReceivingBatchFieldKey.CustomerVariable => load.UserSetCustomerName?.Trim()
                ?? string.Empty,
            _ => string.Empty,
        };
    }

    /// <summary>
    /// Writes one batch field onto a row held in memory. A value of the wrong type leaves the row
    /// untouched rather than blanking it.
    /// </summary>
    public static void WriteValue(
        Model_ReceivingLoad load,
        Enum_ReceivingBatchFieldKey key,
        object? value
    )
    {
        ArgumentNullException.ThrowIfNull(load);

        switch (key)
        {
            case Enum_ReceivingBatchFieldKey.PartId:
                load.PartID = value as string ?? load.PartID;
                break;
            case Enum_ReceivingBatchFieldKey.HeatLot:
                load.HeatLotNumber = value as string ?? load.HeatLotNumber;
                break;
            case Enum_ReceivingBatchFieldKey.Location:
                load.InitialLocation = value as string ?? load.InitialLocation;
                break;
            case Enum_ReceivingBatchFieldKey.WeightQuantity:
                if (value is decimal weight)
                {
                    load.WeightQuantity = weight;
                }

                break;
            case Enum_ReceivingBatchFieldKey.PackagesPerLoad:
                if (value is int packages)
                {
                    load.PackagesPerLoad = packages;
                }

                break;
            case Enum_ReceivingBatchFieldKey.PackageType:
                load.PackageTypeName = value as string ?? load.PackageTypeName;
                break;
            case Enum_ReceivingBatchFieldKey.PoNumber:
                load.PoNumber = value as string;
                break;
            case Enum_ReceivingBatchFieldKey.UserSetVariable:
                load.UserSetVariable = value as string ?? load.UserSetVariable;
                break;
            case Enum_ReceivingBatchFieldKey.CustomerVariable:
                load.UserSetCustomerName = value as string ?? load.UserSetCustomerName;
                break;
        }
    }

    /// <summary>Matches a typed package type name, accepting the plural the grid shows.</summary>
    private static string? MatchPackageType(string typed)
    {
        foreach (var name in Enum.GetNames<Module_Core.Models.Enums.Enum_PackageType>())
        {
            if (
                string.Equals(name, typed, StringComparison.OrdinalIgnoreCase)
                || string.Equals(name + "s", typed, StringComparison.OrdinalIgnoreCase)
            )
            {
                return name;
            }
        }

        return null;
    }
}

/// <summary>One choice in a numeric field's operation list.</summary>
public sealed class Model_ReceivingBatchOperationOption
{
    public required Enum_ReceivingBatchOperation Key { get; init; }

    /// <summary>The settings key that holds the operator text for this operation.</summary>
    public required string LabelKey { get; init; }

    /// <summary>The operator text, filled from settings by the batch window.</summary>
    public string Label { get; set; } = string.Empty;
}

/// <summary>
/// One finding, naming the rows it affects. The severity model is the one the approved safeguards
/// document already uses, so the window and that document cannot disagree.
/// </summary>
public enum Enum_ReceivingBatchSeverity
{
    Block = 0,
    Confirm = 1,
    Warn = 2,
    Info = 3,
}
