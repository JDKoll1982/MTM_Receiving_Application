using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Helpers;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The batch window: one change, reviewed against every selected skid, applied in memory only.
/// </summary>
/// <remarks>
/// Nothing here touches storage. Apply mutates the <see cref="Model_ReceivingLoad"/> instances Edit
/// Mode already holds and marks them as pending, so the save that follows is the same save a single
/// edited skid already uses. Preview and apply are built from one evaluation, so what the operator
/// reads is what gets written.
/// </remarks>
public partial class ViewModel_Receiving_BatchEdit : ViewModel_Shared_Base
{
    private readonly IReadOnlyList<Model_ReceivingLoad> _rows;
    private readonly Enum_DataSourceType _sourceMode;
    private readonly IService_InforVisual _inforVisual;
    private readonly IService_QualityHoldWarning _qualityHoldWarning;
    private readonly Helper_ReceivingBatchAcknowledgement _acknowledgement = new();
    private Dictionary<Model_ReceivingLoad, List<BatchFieldOutcome>> _outcomes = new();
    private Model_InforVisualPart? _validatedPart;
    private int _validationVersion;

    public ViewModel_Receiving_BatchEdit(
        IReadOnlyList<Model_ReceivingLoad> rows,
        Enum_DataSourceType sourceMode,
        IService_InforVisual inforVisual,
        IService_QualityHoldWarning qualityHoldWarning,
        IService_ReceivingSettings receivingSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        ArgumentNullException.ThrowIfNull(rows);
        ArgumentNullException.ThrowIfNull(inforVisual);
        ArgumentNullException.ThrowIfNull(qualityHoldWarning);
        ArgumentNullException.ThrowIfNull(receivingSettings);

        _rows = rows;
        _sourceMode = sourceMode;
        _inforVisual = inforVisual;
        _qualityHoldWarning = qualityHoldWarning;
        ArgumentNullException.ThrowIfNull(receivingSettings);

        Fields = new ObservableCollection<Model_ReceivingBatchEditField>(BuildFields());
        FillOperationLabels();
        RefreshCurrentValues();
        NotifyApplyStateChanged();
    }

    /// <summary>The Cancel button's text, from settings.</summary>
    public string CancelText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Cancel);

    /// <summary>The window title, from settings.</summary>
    public string TitleText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Title);

    /// <summary>The findings pane heading, from settings.</summary>
    public string FindingsPaneText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingsPane);

    /// <summary>The preview heading, from settings.</summary>
    public string PreviewText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Preview);

    /// <summary>The acknowledgement label, from settings.</summary>
    public string AcknowledgementText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Acknowledgement);

    /// <summary>The show-only-changed option's label, from settings.</summary>
    public string ChangedOnlyText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ChangedOnly);

    /// <summary>The accessible name for the field list, from settings.</summary>
    public string FieldsToChangeText =>
        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldsToChangeAccessible);

    /// <summary>What the lookup failure says, from settings.</summary>
    public string LookupUnavailableText =>
        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable);

    /// <summary>The retry action's text, from settings.</summary>
    public string RetryText => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.Retry);

    private void FillOperationLabels()
    {
        foreach (var option in Fields.SelectMany(candidate => candidate.OperationOptions))
        {
            option.Label = Text(option.LabelKey);
        }
    }

    /// <summary>Every editable field, in the order the window lists them.</summary>
    public ObservableCollection<Model_ReceivingBatchEditField> Fields { get; }

    /// <summary>
    /// The identity this batch is logged under. Minted when the window opens, so every log line in
    /// the batch's sequence can carry it, and carried to the save so the handoff keeps it.
    /// </summary>
    public string BatchId { get; } = Helper_ReceivingBatchId.Next(DateTime.Now);

    /// <summary>Every finding named against the skids it affects, in severity order.</summary>
    public ObservableCollection<Model_ReceivingBatchFinding> Findings { get; } = new();

    /// <summary>Every before and after value per skid and field.</summary>
    public ObservableCollection<Model_ReceivingBatchRowPreview> PreviewRows { get; } = new();

    /// <summary>The source the batch will overwrite, in the operator's words.</summary>
    public string SourceModeText =>
        _sourceMode switch
        {
            Enum_DataSourceType.CurrentLabels => Text(
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeCurrentLabels
            ),
            Enum_DataSourceType.History => Text(
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeHistory
            ),
            _ => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.SourceModeMemory),
        };

    /// <summary>True when a Block finding exists, which disables Apply.</summary>
    public bool HasBlockingFinding => Helper_ReceivingBatchAcknowledgement.HasBlocking(Findings);

    /// <summary>True when a Confirm finding is still unacknowledged, which gates Apply.</summary>
    public bool RequiresAcknowledgement => !_acknowledgement.IsSatisfied(Findings);

    /// <summary>True when Apply may run.</summary>
    public bool CanApply =>
        !IsBusy
        && _rows.Count > 0
        && Fields.Any(candidate => candidate.IsOverridden)
        && !HasBlockingFinding;

    /// <summary>The Apply button's text, with the number of skids it will touch.</summary>
    public string ApplyToSkidsText =>
        string.Format(
            CultureInfo.CurrentCulture,
            Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.ApplyToSkids),
            _rows.Count
        );

    /// <summary>True when the operator asked to see only the fields that actually change.</summary>
    [ObservableProperty]
    public partial bool ShowOnlyChanged { get; set; } = true;

    partial void OnShowOnlyChangedChanged(bool value) => RebuildPreview();

    /// <summary>True when a lookup could not be reached, so Apply stays blocked rather than guessing.</summary>
    [ObservableProperty]
    public partial bool HasLookupError { get; set; }

    /// <summary>True when the batch has no selected skid and therefore cannot be applied.</summary>
    public bool HasNoSelectedSkid => _rows.Count == 0;

    /// <summary>The skids the batch will change, for the dialog's source line.</summary>
    public IReadOnlyList<Model_ReceivingLoad> Rows => _rows;

    /// <summary>Re-runs validation after a lookup failure.</summary>
    [RelayCommand]
    private async Task RetryValidationAsync()
    {
        HasLookupError = false;
        await ValidateAsync();
    }

    /// <summary>
    /// Runs every check that can be run without touching storage, then the part and location lookups,
    /// and reduces the result to Block, Confirm, Warn and Info findings.
    /// </summary>
    public async Task ValidateAsync()
    {
        var version = ++_validationVersion;
        Findings.Clear();
        _outcomes = new Dictionary<Model_ReceivingLoad, List<BatchFieldOutcome>>();
        _validatedPart = null;

        if (_rows.Count == 0)
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                Enum_ReceivingBatchFieldKey.PartId,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNoSelectedSkid,
                Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNoSelectedSkid),
                (string[])[]
            );
            RebuildPreview();
            NotifyApplyStateChanged();
            return;
        }

        EvaluateEveryRow();

        var partField = FieldFor(Enum_ReceivingBatchFieldKey.PartId);
        if (partField?.IsOverridden == true)
        {
            await ValidatePartAsync(partField, version);

            if (version != _validationVersion)
            {
                return;
            }
        }

        var locationField = FieldFor(Enum_ReceivingBatchFieldKey.Location);
        if (locationField?.IsOverridden == true)
        {
            await ValidateLocationAsync(locationField, version);

            if (version != _validationVersion)
            {
                return;
            }
        }

        RebuildPreview();
        NotifyApplyStateChanged();
    }

    /// <summary>
    /// Writes the evaluated changes into the rows held in memory and marks them pending. Returns what
    /// was applied and the before and after values, or an empty result when Apply is not allowed.
    /// </summary>
    public async Task<Model_ReceivingBatchEditResult> ApplyAsync()
    {
        await ValidateAsync();

        if (!CanApply || RequiresAcknowledgement)
        {
            return Model_ReceivingBatchEditResult.Empty;
        }

        var applied = new List<Model_ReceivingLoad>();

        foreach (var (row, outcomes) in _outcomes)
        {
            if (outcomes.Count == 0)
            {
                continue;
            }

            foreach (var outcome in outcomes)
            {
                Model_ReceivingBatchEditField.WriteValue(row, outcome.FieldKey, outcome.Value);
            }

            row.HasPendingBatchChange = true;
            applied.Add(row);
        }

        if (_validatedPart is { } part && FieldFor(Enum_ReceivingBatchFieldKey.PartId) is { IsOverridden: true })
        {
            // Every skid is re-derived from the new part rather than copying the first skid's record.
            var isRestricted = _qualityHoldWarning.IsRestrictedPart(part.PartID);
            foreach (var row in applied)
            {
                row.PartDescription = part.Description;
                row.UnitOfMeasure = part.UnitOfMeasure;
                row.PartType = part.PartType;
                row.IsQualityHoldRequired = isRestricted;
            }
        }

        _logger.LogInfo(
            $"Batch {BatchId}: applied {Fields.Count(candidate => candidate.IsOverridden)} field(s) to {applied.Count} skid(s) in memory from {_sourceMode}"
        );

        LastResult = new Model_ReceivingBatchEditResult
        {
            AppliedRows = applied,
            BeforeAndAfter = PreviewRows.ToList(),
            BatchId = BatchId,
            TargetPartId = TargetPartId,
        };

        return LastResult;
    }

    /// <summary>The part the batch will move the skids to, or null when the part is left alone.</summary>
    public string? TargetPartId =>
        FieldFor(Enum_ReceivingBatchFieldKey.PartId) is { IsOverridden: true } part
            ? part.NewValueText
            : null;

    /// <summary>What the last successful apply produced, so the save can publish it.</summary>
    public Model_ReceivingBatchEditResult LastResult { get; private set; } =
        Model_ReceivingBatchEditResult.Empty;

    /// <summary>Records the operator's one acknowledgement for this batch.</summary>
    public void Acknowledge()
    {
        _acknowledgement.AcknowledgeAll(Findings);
        NotifyApplyStateChanged();
    }

    /// <summary>
    /// Reads every field's current value across the selection: one shared value, the mixed literal,
    /// or the blank literal. Never the first skid's value.
    /// </summary>
    private void RefreshCurrentValues()
    {
        foreach (var field in Fields)
        {
            var values = _rows
                .Select(row => Model_ReceivingBatchEditField.ReadValue(row, field.FieldKey))
                .Distinct(StringComparer.OrdinalIgnoreCase)
                .ToList();

            field.DistinctValueCount = values.Count;
            field.CurrentValueText = Render(values);
        }
    }

    private string Render(IReadOnlyList<string> values) =>
        values.Count switch
        {
            0 => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.BlankValue),
            1 when values[0].Length == 0 => Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.BlankValue),
            1 => values[0],
            _ => string.Format(
                CultureInfo.CurrentCulture,
                Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.MixedValues),
                values.Count
            ),
        };

    private void EvaluateEveryRow()
    {
        foreach (var row in _rows)
        {
            var outcomes = new List<BatchFieldOutcome>();

            foreach (var field in Fields.Where(field => field.IsOverridden))
            {
                if (!TryEvaluateField(row, field, out var outcome))
                {
                    continue;
                }

                if (outcome is null)
                {
                    continue;
                }

                outcomes.Add(outcome);
            }

            _outcomes[row] = outcomes;
        }
    }

    /// <summary>
    /// Works out one field's new value on one row. A value that cannot be read produces a Block
    /// finding rather than being coerced, because one typo would otherwise be written everywhere.
    /// </summary>
    private bool TryEvaluateField(
        Model_ReceivingLoad row,
        Model_ReceivingBatchEditField field,
        out BatchFieldOutcome? outcome
    )
    {
        outcome = null;

        if (field.Kind is Enum_ReceivingBatchFieldKind.Integer or Enum_ReceivingBatchFieldKind.Decimal)
        {
            if (!TryEvaluateNumeric(row, field, out outcome))
            {
                return false;
            }

            return true;
        }

        if (!field.TryRead(out var value, out var error))
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                field.HeaderKey,
                error,
                (string[])[row.LoadNumber.ToString(CultureInfo.CurrentCulture)]
            );
            return false;
        }

        outcome = new BatchFieldOutcome(field.FieldKey, value, value?.ToString() ?? string.Empty);
        return true;
    }

    private bool TryEvaluateNumeric(
        Model_ReceivingLoad row,
        Model_ReceivingBatchEditField field,
        out BatchFieldOutcome? outcome
    )
    {
        outcome = null;

        if (!decimal.TryParse(
                field.NewValueText,
                NumberStyles.Number,
                CultureInfo.CurrentCulture,
                out var typed
            ))
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                field.HeaderKey,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNumberRequired),
                    field.Header
                ),
                (string[])[row.LoadNumber.ToString(CultureInfo.CurrentCulture)]
            );
            return false;
        }

        var isInteger = field.Kind == Enum_ReceivingBatchFieldKind.Integer;
        var share = typed;

        if (field.Operation == Enum_ReceivingBatchOperation.Distribute)
        {
            share = _rows.Count == 0 ? 0m : typed / _rows.Count;

            if (isInteger && typed % _rows.Count != 0m)
            {
                AddFinding(
                    Enum_ReceivingBatchSeverity.Block,
                    field.FieldKey,
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingDistributeRemainder,
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingDistributeRemainder),
                        _rows.Count
                    ),
                    _rows.Select(item => item.LoadNumber.ToString(CultureInfo.CurrentCulture))
                        .ToList()
                );
                return false;
            }
        }

        var current =
            field.FieldKey == Enum_ReceivingBatchFieldKey.WeightQuantity
                ? row.WeightQuantity
                : row.PackagesPerLoad;

        var updated = field.Operation switch
        {
            Enum_ReceivingBatchOperation.Add => current + typed,
            Enum_ReceivingBatchOperation.Subtract => current - typed,
            Enum_ReceivingBatchOperation.ScaleBy => current * typed,
            Enum_ReceivingBatchOperation.Distribute => current + share,
            _ => typed,
        };

        if (updated < 0m)
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNegativeQuantity,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingNegativeQuantity),
                    row.LoadNumber
                ),
                (string[])[row.LoadNumber.ToString(CultureInfo.CurrentCulture)]
            );
            return false;
        }

        object value = isInteger
            ? (int)Math.Round(updated, MidpointRounding.AwayFromZero)
            : updated;

        outcome = new BatchFieldOutcome(
            field.FieldKey,
            value,
            updated.ToString("N2", CultureInfo.CurrentCulture)
        );
        return true;
    }

    private async Task ValidatePartAsync(Model_ReceivingBatchEditField field, int version)
    {
        if (!field.TryRead(out var value, out var error) || value is not string partId)
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                field.HeaderKey,
                error,
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
            return;
        }

        var lookup = await _inforVisual.GetPartByIDAsync(partId);

        if (version != _validationVersion)
        {
            return;
        }

        if (!lookup.IsSuccess)
        {
            HasLookupError = true;
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable,
                Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable),
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
            return;
        }

        if (lookup.Data is null)
        {
            var fuzzy = await _inforVisual.FuzzySearchPartsAsync(partId);

            if (version != _validationVersion)
            {
                return;
            }
            if (fuzzy.IsSuccess && fuzzy.Data is { Count: > 0 })
            {
                AddFinding(
                    Enum_ReceivingBatchSeverity.Confirm,
                    field.FieldKey,
                    ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartApproximate,
                    string.Format(
                        CultureInfo.CurrentCulture,
                        Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartApproximate),
                        partId
                    ),
                    _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
                );
                return;
            }

            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartNoExactMatch,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartNoExactMatch),
                    partId
                ),
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
            return;
        }

        // Keep the looked-up record so Apply can re-derive every row from the new part. Validation
        // itself stays read-only: cancelling the window must leave the skids exactly as they were.
        _validatedPart = lookup.Data;

        if (_qualityHoldWarning.IsRestrictedPart(partId))
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Confirm,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartRestricted,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingPartRestricted),
                    partId
                ),
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
        }
    }

    private async Task ValidateLocationAsync(Model_ReceivingBatchEditField field, int version)
    {
        if (!field.TryRead(out var value, out _) || value is not string location)
        {
            return;
        }

        var exists = await _inforVisual.LocationExistsAsync(location, string.Empty);

        if (version != _validationVersion)
        {
            return;
        }

        if (!exists.IsSuccess)
        {
            HasLookupError = true;
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable,
                Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLookupUnavailable),
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
            return;
        }

        if (!exists.Data)
        {
            AddFinding(
                Enum_ReceivingBatchSeverity.Block,
                field.FieldKey,
                ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLocationNoExactMatch,
                string.Format(
                    CultureInfo.CurrentCulture,
                    Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingLocationNoExactMatch),
                    location
                ),
                _rows.Select(row => row.LoadNumber.ToString(CultureInfo.CurrentCulture)).ToList()
            );
        }
    }

    private void RebuildPreview()
    {
        PreviewRows.Clear();

        foreach (var row in _rows)
        {
            var changes = new List<Model_ReceivingBatchFieldChange>();

            // The compact view lists only the fields the operator switched on. The full view lists
            // every field, so a value that will not move is still shown beside the ones that will.
            var fieldsToShow = ShowOnlyChanged
                ? Fields.Where(field => field.IsOverridden)
                : Fields;

            foreach (var field in fieldsToShow)
            {
                var before = Model_ReceivingBatchEditField.ReadValue(row, field.FieldKey);
                var after = _outcomes.TryGetValue(row, out var outcomes)
                    ? outcomes
                        .FirstOrDefault(outcome => outcome.FieldKey == field.FieldKey)
                        ?.DisplayText
                    : null;

                var afterText = after ?? before;
                if (ShowOnlyChanged && string.Equals(before, afterText, StringComparison.Ordinal))
                {
                    continue;
                }

                changes.Add(
                    new Model_ReceivingBatchFieldChange
                    {
                        FieldKey = field.FieldKey,
                        FieldHeader = field.Header,
                        BeforeText = before,
                        AfterText = afterText,
                    }
                );
            }

            if (ShowOnlyChanged && changes.Count == 0)
            {
                continue;
            }

            PreviewRows.Add(
                new Model_ReceivingBatchRowPreview
                {
                    LoadNumber = row.LoadNumber,
                    Location = row.InitialLocation ?? string.Empty,
                    Changes = changes,
                }
            );
        }
    }

    private void AddFinding(
        Enum_ReceivingBatchSeverity severity,
        Enum_ReceivingBatchFieldKey fieldKey,
        string messageKey,
        string message,
        IReadOnlyList<string> affectedLoadNumbers
    )
    {
        Findings.Add(
            new Model_ReceivingBatchFinding
            {
                Severity = severity,
                FieldKey = fieldKey,
                MessageKey = messageKey,
                Message = message,
                AffectedLoadNumbers = affectedLoadNumbers,
                AffectedSkidsText =
                    affectedLoadNumbers.Count == 0
                        ? string.Empty
                        : string.Format(
                            CultureInfo.CurrentCulture,
                            Text(ReceivingSettingsKeys.BatchEdit.UiTextKeys.FindingAffectedSkids),
                            string.Join(", ", affectedLoadNumbers)
                        ),
            }
        );
    }

    private Model_ReceivingBatchEditField? FieldFor(Enum_ReceivingBatchFieldKey key) =>
        Fields.FirstOrDefault(field => field.FieldKey == key);

    private void NotifyApplyStateChanged()
    {
        OnPropertyChanged(nameof(HasBlockingFinding));
        OnPropertyChanged(nameof(RequiresAcknowledgement));
        OnPropertyChanged(nameof(CanApply));
        OnPropertyChanged(nameof(ApplyToSkidsText));
        OnPropertyChanged(nameof(HasNoSelectedSkid));
    }

    private static string Text(string key) =>
        ReceivingSettingsDefaults.StringDefaults.TryGetValue(key, out var value)
            ? value
            : string.Empty;

    private static IEnumerable<Model_ReceivingBatchEditField> BuildFields() =>
    (Model_ReceivingBatchEditField[])[
        Field(
            Enum_ReceivingBatchFieldKey.PartId,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldPartId
        ),
        Field(
            Enum_ReceivingBatchFieldKey.HeatLot,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldHeatLot
        ),
        Field(
            Enum_ReceivingBatchFieldKey.Location,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldLocation
        ),
        Field(
            Enum_ReceivingBatchFieldKey.WeightQuantity,
            Enum_ReceivingBatchFieldKind.Decimal,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldWeightQuantity
        ),
        Field(
            Enum_ReceivingBatchFieldKey.PackagesPerLoad,
            Enum_ReceivingBatchFieldKind.Integer,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldPackagesPerLoad
        ),
        Field(
            Enum_ReceivingBatchFieldKey.PackageType,
            Enum_ReceivingBatchFieldKind.PackageType,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldPackageType
        ),
        Field(
            Enum_ReceivingBatchFieldKey.PoNumber,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldPoNumber
        ),
        Field(
            Enum_ReceivingBatchFieldKey.UserSetVariable,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldUserSetVariable
        ),
        Field(
            Enum_ReceivingBatchFieldKey.CustomerVariable,
            Enum_ReceivingBatchFieldKind.Text,
            ReceivingSettingsKeys.BatchEdit.UiTextKeys.FieldCustomerVariable
        ),
    ];

    private static Model_ReceivingBatchEditField Field(
        Enum_ReceivingBatchFieldKey key,
        Enum_ReceivingBatchFieldKind kind,
        string headerKey
    ) =>
        new()
        {
            FieldKey = key,
            Kind = kind,
            HeaderKey = headerKey,
            Header = Text(headerKey),
            // PO number starts off, because rewriting a purchase order reference is the exception.
            IsOverridden = false,
        };

    private sealed record BatchFieldOutcome(
        Enum_ReceivingBatchFieldKey FieldKey,
        object? Value,
        string DisplayText
    );
}
