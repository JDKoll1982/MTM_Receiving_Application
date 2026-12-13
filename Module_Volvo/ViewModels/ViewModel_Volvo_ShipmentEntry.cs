using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MediatR;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reporting;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Settings.Core.Helpers;
using MTM_Receiving_Application.Module_Settings.Core.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Helpers;
using MTM_Receiving_Application.Module_Volvo.Models;
using MTM_Receiving_Application.Module_Volvo.Requests;
using MTM_Receiving_Application.Module_Volvo.Requests.Commands;
using MTM_Receiving_Application.Module_Volvo.Requests.Queries;
using MTM_Receiving_Application.Module_Volvo.Settings;
using AppInfoBarSeverity = MTM_Receiving_Application.Module_Core.Models.Enums.InfoBarSeverity;

namespace MTM_Receiving_Application.Module_Volvo.ViewModels;

/// <summary>
/// ViewModel for Volvo shipment entry (CQRS-enabled with MediatR)
/// </summary>
public partial class ViewModel_Volvo_ShipmentEntry : ViewModel_Shared_Base
{
    private readonly IMediator _mediator;
    private readonly IService_InforVisual _inforVisualService;
    private readonly IService_ReceivingValidation _receivingValidation;

    private readonly IService_LabelViewLauncher _labelViewLauncher;
    private readonly Module_LabelPrinting.Contracts.IService_LabelPrinting? _labelPrinting;
    private readonly IService_VolvoRecipientSettings _recipientSettings;
    private readonly Views.View_Volvo_GeneratedLabelDataDialog? _generatedLabelDataDialog;
    private readonly IService_Window _windowService;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly Module_Settings.Core.Interfaces.IService_SettingsLabelPathResolver? _labelPathResolver;
    private readonly Module_Shared.Views.View_Shared_MasterLabelDialog? _masterLabelDialog;
    private readonly Func<Module_Shared.Views.View_Shared_PrintSavedLabelsDialog>? _savedLabelsDialogFactory;

    /// <summary>Rows read for the saved-label print control, kept so a tick maps back to its queued row.</summary>
    private IReadOnlyList<Model_VolvoGeneratedLabelData> _savedLabelRows = (Model_VolvoGeneratedLabelData[])[];

    private static readonly Model_LabelPathSource s_volvoLabelSource = new()
    {
        ButtonId = "volvo",
        UserCategory = VolvoSettingsKeys.UserLabels.Category,
        UserKey = VolvoSettingsKeys.UserLabels.VolvoLabelPath,
        SystemCategory = "Volvo",
        SystemKey = VolvoSettingsKeys.Labels.VolvoLabelPath,
    };

    // Public accessors for code-behind dialog
    public IService_ErrorHandler ErrorHandler => _errorHandler;
    public IService_LoggingUtility Logger => _logger;
    public bool UseMockLocationList => _receivingValidation.UseMockLocationList;
    public IReadOnlyList<string> PresetLocations => _receivingValidation.PresetLocations;

    public ViewModel_Volvo_ShipmentEntry(
        IMediator mediator,
        IService_InforVisual inforVisualService,
        IService_ReceivingValidation receivingValidation,
        IService_LabelViewLauncher labelViewLauncher,
        IService_ReportingClipboard reportingClipboard,
        IService_VolvoRecipientSettings recipientSettings,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Window windowService,
        IService_UserSessionManager sessionManager,
        IService_Notification notificationService,
        Views.View_Volvo_GeneratedLabelDataDialog? generatedLabelDataDialog = null,
        Module_Settings.Core.Interfaces.IService_SettingsLabelPathResolver? labelPathResolver = null,
        Module_Shared.Views.View_Shared_MasterLabelDialog? masterLabelDialog = null,
        MTM_Receiving_Application.Module_LabelPrinting.Contracts.IService_LabelPrinting? labelPrinting = null,
        Func<Module_Shared.Views.View_Shared_PrintSavedLabelsDialog>? savedLabelsDialogFactory = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _mediator = mediator ?? throw new ArgumentNullException(nameof(mediator));
        _inforVisualService =
            inforVisualService ?? throw new ArgumentNullException(nameof(inforVisualService));
        _receivingValidation =
            receivingValidation ?? throw new ArgumentNullException(nameof(receivingValidation));
        _labelViewLauncher =
            labelViewLauncher ?? throw new ArgumentNullException(nameof(labelViewLauncher));
        ArgumentNullException.ThrowIfNull(reportingClipboard);
        _recipientSettings =
            recipientSettings ?? throw new ArgumentNullException(nameof(recipientSettings));
        _generatedLabelDataDialog = generatedLabelDataDialog;
        _labelPathResolver = labelPathResolver;
        _masterLabelDialog = masterLabelDialog;
        _savedLabelsDialogFactory = savedLabelsDialogFactory;
        _labelPrinting = labelPrinting;
        _windowService = windowService;
        _sessionManager = sessionManager;

        AttachPartsCollectionHandlers(Parts);
    }

    #region Observable Properties

    [ObservableProperty]
    public partial DateTimeOffset? ShipmentDate { get; set; } = DateTimeOffset.Now;

    [ObservableProperty]
    public partial int ShipmentNumber { get; set; } = 1;

    [ObservableProperty]
    public partial string Notes { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_VolvoShipmentLine> Parts { get; set; } = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_VolvoPart> AvailableParts { get; set; } = new();

    private List<Model_VolvoPart> _allParts = new();

    [ObservableProperty]
    public partial ObservableCollection<Model_VolvoPart> SuggestedParts { get; set; } = new();

    [ObservableProperty]
    public partial Model_VolvoShipmentLine? SelectedPart { get; set; }

    public bool HasSelectedPart => SelectedPart != null;

    [ObservableProperty]
    public partial Model_VolvoPart? SelectedPartToAdd { get; set; }

    [ObservableProperty]
    public partial string PartSearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ReceivedSkidsToAdd { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool CanSave { get; set; } = false;

    [ObservableProperty]
    public partial bool IsSuccessMessageVisible { get; set; } = false;

    [ObservableProperty]
    public partial string SuccessMessage { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool HasPendingShipment { get; set; } = false;

    [ObservableProperty]
    public partial bool HasActiveQueueRows { get; set; }

    [ObservableProperty]
    public partial bool IsAutoSaveInProgress { get; set; }

    private int? _currentShipmentId;
    private string _lastGeneratedShipmentFingerprint = string.Empty;
    private readonly SemaphoreSlim _autoSaveLock = new(1, 1);
    private Task _pendingAutoSaveTask = Task.CompletedTask;

    public bool HasAnyParts => Parts.Count > 0;

    #endregion


    #region Initialization

    /// <summary>
    /// Initializes ViewModel - loads initial data and checks for pending shipment (CQRS)
    /// </summary>
    public async Task InitializeAsync()
    {
        try
        {
            IsBusy = true;
            StatusMessage = "Initializing shipment entry...";

            // Get initial shipment data (current date + next shipment number)
            var initialDataQuery = new GetInitialShipmentDataQuery();
            var initialDataResult = await _mediator.Send(initialDataQuery);

            if (initialDataResult.IsSuccess && initialDataResult.Data != null)
            {
                ShipmentDate = initialDataResult.Data.CurrentDate;
                ShipmentNumber = initialDataResult.Data.NextShipmentNumber;
                await _logger.LogInfoAsync($"Initialized with shipment number: {ShipmentNumber}");
            }
            else
            {
                await _errorHandler.HandleErrorAsync(
                    initialDataResult.ErrorMessage ?? "Failed to get initial shipment data",
                    Enum_ErrorSeverity.Medium
                );
            }

            // Load part master data for quantity-per-skid cache
            await LoadAllPartsAsync();

            // Check for any pending shipment (CQRS)
            var pendingQuery = new GetPendingShipmentQuery();
            // Legacy save method removed after CQRS migration completion.
            var pendingResult = await _mediator.Send(pendingQuery);

            if (pendingResult.IsSuccess && pendingResult.Data != null)
            {
                HasPendingShipment = true;
                _currentShipmentId = pendingResult.Data.Id;
                await LoadPendingShipmentAsync(pendingResult.Data.Id);
            }

            await RefreshActiveQueueAvailabilityAsync();

            StatusMessage = "Ready";
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync(
                $"Error initializing Volvo shipment entry: {ex.Message}",
                ex
            );
            await _errorHandler.HandleErrorAsync(
                "Error initializing Volvo shipment entry",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;
            RefreshCommandStates();
        }
    }

    /// <summary>
    /// Loads pending shipment data (CQRS)
    /// </summary>
    /// <param name="shipmentId"></param>
    private async Task LoadPendingShipmentAsync(int shipmentId)
    {
        try
        {
            // Get shipment detail using MediatR
            var detailQuery = new GetShipmentDetailQuery { ShipmentId = shipmentId };
            var detailResult = await _mediator.Send(detailQuery);

            if (detailResult.IsSuccess && detailResult.Data != null)
            {
                var shipment = detailResult.Data.Shipment;
                _currentShipmentId = shipment.Id;
                ShipmentDate = new DateTimeOffset(shipment.ShipmentDate);
                ShipmentNumber = shipment.ShipmentNumber;
                Notes = shipment.Notes ?? string.Empty;

                // Load lines
                ReplaceParts(detailResult.Data.Lines);

                ApplyCachedQuantitiesToLines();
                await EnrichPartDescriptionsFromInforVisualAsync(Parts);
                await SyncGeneratedLabelDataAsync(_currentShipmentId);

                await _logger.LogInfoAsync(
                    $"Loaded pending shipment #{shipment.ShipmentNumber} with {Parts.Count} parts"
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error loading pending shipment: {ex.Message}", ex);
        }
    }

    private async Task LoadAllPartsAsync()
    {
        try
        {
            var partsResult = await _mediator.Send(
                new GetAllVolvoPartsQuery { IncludeInactive = true }
            );

            if (partsResult.IsSuccess && partsResult.Data != null)
            {
                _allParts = partsResult.Data;
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error loading Volvo parts cache: {ex.Message}", ex);
        }
    }

    private void ApplyCachedQuantitiesToLines()
    {
        if (_allParts == null || _allParts.Count == 0)
        {
            foreach (var line in Parts)
            {
                line.PoStatus = VolvoLinePoStatus.NormalizeStorageValue(line.PoStatus);
            }

            return;
        }

        var partsByNumber = _allParts.ToDictionary(
            p => p.PartNumber,
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var line in Parts)
        {
            line.PoStatus = VolvoLinePoStatus.NormalizeStorageValue(line.PoStatus);

            if (
                !string.IsNullOrWhiteSpace(line.PartNumber)
                && partsByNumber.TryGetValue(line.PartNumber, out var part)
            )
            {
                if (string.IsNullOrWhiteSpace(line.PartDescription))
                {
                    line.PartDescription = part.Description;
                }

                if (line.QuantityPerSkid <= 0)
                {
                    line.QuantityPerSkid = part.QuantityPerSkid;
                }
            }

            if (line.CalculatedPieceCount <= 0 && line.QuantityPerSkid > 0)
            {
                line.CalculatedPieceCount = line.QuantityPerSkid * line.ReceivedSkidCount;
            }
        }
    }

    #endregion

    #region AutoSuggestBox Support

    /// <summary>
    /// Loads all parts for the Add Part dialog
    /// </summary>
    public async Task LoadAllPartsForDialogAsync()
    {
        try
        {
            var partsResult = await _mediator.Send(
                new GetAllVolvoPartsQuery
                {
                    IncludeInactive = false, // Only show active parts in dialog
                }
            );

            if (partsResult.IsSuccess && partsResult.Data != null)
            {
                AvailableParts = new ObservableCollection<Model_VolvoPart>(
                    partsResult.Data.OrderBy(p => p.PartNumber)
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error loading parts for dialog: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Updates the part suggestions list based on user's search text (CQRS)
    /// Uses SearchVolvoPartsQuery for autocomplete functionality
    /// </summary>
    /// <param name="queryText">Search text from AutoSuggestBox</param>
    public async Task UpdatePartSuggestionsAsync(string queryText)
    {
        if (string.IsNullOrWhiteSpace(queryText))
        {
            ReplaceSuggestedParts(Array.Empty<Model_VolvoPart>(), clearSelection: true);
            return;
        }

        try
        {
            // Use MediatR query for search
            var searchQuery = new SearchVolvoPartsQuery { SearchText = queryText, MaxResults = 20 };

            var searchResult = await _mediator.Send(searchQuery);

            if (searchResult.IsSuccess && searchResult.Data != null)
            {
                ReplaceSuggestedParts(searchResult.Data, preferredPartNumber: queryText);
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error searching parts: {ex.Message}", ex);
        }
    }

    /// <summary>
    /// Handles when user selects a part from the AutoSuggestBox dropdown
    /// Sets the search text and selected part for adding to shipment
    /// </summary>
    /// <param name="chosenPart">The part selected from suggestions</param>
    public void OnPartSuggestionChosen(Model_VolvoPart? chosenPart)
    {
        if (chosenPart != null)
        {
            PartSearchText = chosenPart.PartNumber;
            SelectedPartToAdd = chosenPart;
        }
    }

    partial void OnPartSearchTextChanged(string value)
    {
        _ = UpdatePartSuggestionsAsync(value);
    }

    #endregion

    #region Card Actions

    public async Task WaitForPendingAutoSaveAsync()
    {
        await _pendingAutoSaveTask;
    }

    public async Task<Model_Dao_Result> AddPartFromDialogAsync(
        Model_VolvoPart selectedPart,
        int skidCount,
        string? location
    )
    {
        await WaitForPendingAutoSaveAsync();

        if (
            Parts.Any(p =>
                p.PartNumber.Equals(selectedPart.PartNumber, StringComparison.OrdinalIgnoreCase)
            )
        )
        {
            return Model_Dao_Result_Factory.Failure(
                $"Part {selectedPart.PartNumber} is already in this shipment. Remove or edit the existing card instead."
            );
        }

        var newLine = new Model_VolvoShipmentLine
        {
            PartNumber = selectedPart.PartNumber,
            PartDescription = await ResolvePartDescriptionAsync(
                selectedPart.PartNumber,
                selectedPart.Description
            ),
            PoStatus = VolvoLinePoStatus.Pending,
            Location = location?.Trim() ?? string.Empty,
            QuantityPerSkid = selectedPart.QuantityPerSkid,
            ReceivedSkidCount = skidCount,
            CalculatedPieceCount = selectedPart.QuantityPerSkid * skidCount,
            HasDiscrepancy = false,
            ExpectedSkidCount = null,
            DiscrepancyNote = string.Empty,
            IsExpanded = true,
        };

        Parts.Add(newLine);
        await _logger.LogInfoAsync(
            $"User added part {selectedPart.PartNumber}, {skidCount} skids ({newLine.CalculatedPieceCount} pcs)"
        );

        return await PersistCurrentShipmentAsync();
    }

    public async Task<Model_Dao_Result> RemovePartCardAsync(Model_VolvoShipmentLine line)
    {
        await WaitForPendingAutoSaveAsync();

        Parts.Remove(line);
        await _logger.LogInfoAsync($"User removed part {line.PartNumber} from shipment");
        return await PersistCurrentShipmentAsync();
    }

    public async Task<Model_Dao_Result> UpdatePartNumberAsync(
        Model_VolvoShipmentLine line,
        Model_VolvoPart replacementPart
    )
    {
        await WaitForPendingAutoSaveAsync();

        if (
            Parts.Any(p =>
                !ReferenceEquals(p, line)
                && p.PartNumber.Equals(
                    replacementPart.PartNumber,
                    StringComparison.OrdinalIgnoreCase
                )
            )
        )
        {
            return Model_Dao_Result_Factory.Failure(
                $"Part {replacementPart.PartNumber} already exists in the current list. Remove or edit the existing card instead."
            );
        }

        line.PartNumber = replacementPart.PartNumber;
        line.PartDescription = await ResolvePartDescriptionAsync(
            replacementPart.PartNumber,
            replacementPart.Description
        );
        line.QuantityPerSkid = replacementPart.QuantityPerSkid;

        return await PersistCurrentShipmentAsync();
    }

    public async Task<Model_Dao_Result> UpdateReceivedSkidsAsync(
        Model_VolvoShipmentLine line,
        int receivedSkids
    )
    {
        line.ReceivedSkidCount = receivedSkids;
        return await PersistCurrentShipmentAsync();
    }

    public async Task<Model_Dao_Result> UpdateQuantityPerSkidAsync(
        Model_VolvoShipmentLine line,
        int quantityPerSkid
    )
    {
        await WaitForPendingAutoSaveAsync();
        line.QuantityPerSkid = quantityPerSkid;
        return await PersistCurrentShipmentAsync();
    }

    public async Task<Model_Dao_Result> ClearDiscrepancyAsync(Model_VolvoShipmentLine line)
    {
        await WaitForPendingAutoSaveAsync();
        line.HasDiscrepancy = false;
        return await PersistCurrentShipmentAsync();
    }

    #endregion

    #region Commands

    /// <summary>
    /// Adds part to shipment using AddPartToShipmentCommand (CQRS)
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanAddPart))]
    private async Task AddPartAsync()
    {
        if (SelectedPartToAdd == null || string.IsNullOrWhiteSpace(ReceivedSkidsToAdd))
        {
            return;
        }

        try
        {
            // Parse and validate skid count
            if (
                !int.TryParse(ReceivedSkidsToAdd, out int skidCount)
                || skidCount < 1
                || skidCount > 99
            )
            {
                await _errorHandler.HandleErrorAsync(
                    "Received skid count must be a number between 1 and 99",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                );
                return;
            }

            // Check for duplicate part number
            if (
                Parts.Any(p =>
                    p.PartNumber.Equals(
                        SelectedPartToAdd.PartNumber,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            {
                await _errorHandler.HandleErrorAsync(
                    $"Part {SelectedPartToAdd.PartNumber} is already in this shipment. Remove it first if you want to update the quantity.",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                );
                return;
            }

            // Validate part using MediatR command (checks part exists in master data)
            var addCommand = new AddPartToShipmentCommand
            {
                PartNumber = SelectedPartToAdd.PartNumber,
                ReceivedSkidCount = skidCount,
                HasDiscrepancy = false,
            };

            var validationResult = await _mediator.Send(addCommand);

            if (!validationResult.IsSuccess)
            {
                await _errorHandler.HandleErrorAsync(
                    validationResult.ErrorMessage ?? "Failed to validate part",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
                return;
            }

            // Validation passed - add to ObservableCollection
            var calculatedPieces = SelectedPartToAdd.QuantityPerSkid * skidCount;

            var newLine = new Model_VolvoShipmentLine
            {
                PartNumber = SelectedPartToAdd.PartNumber,
                Location = await ResolvePartLocationAsync(SelectedPartToAdd.PartNumber),
                QuantityPerSkid = SelectedPartToAdd.QuantityPerSkid,
                ReceivedSkidCount = skidCount,
                CalculatedPieceCount = calculatedPieces,
                HasDiscrepancy = false,
                ExpectedSkidCount = null,
                DiscrepancyNote = string.Empty,
            };

            Parts.Add(newLine);

            // Log user action
            await _logger.LogInfoAsync(
                $"User added part {SelectedPartToAdd.PartNumber}, {skidCount} skids ({calculatedPieces} pcs)"
            );

            // Reset input fields
            SelectedPartToAdd = null;
            ReceivedSkidsToAdd = string.Empty;
            PartSearchText = string.Empty;
            ReplaceSuggestedParts(Array.Empty<Model_VolvoPart>(), clearSelection: true);

            ValidateSaveEligibility();
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error adding part: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error adding part to shipment",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
    }

    private bool CanAddPart()
    {
        return SelectedPartToAdd != null
            && !string.IsNullOrWhiteSpace(ReceivedSkidsToAdd)
            && int.TryParse(ReceivedSkidsToAdd, out int count)
            && count >= 1
            && count <= 99;
    }

    /// <summary>
    /// Removes part from shipment using RemovePartFromShipmentCommand (CQRS)
    /// </summary>
    [RelayCommand]
    private async Task RemovePartAsync()
    {
        if (SelectedPart == null)
        {
            return;
        }

        try
        {
            // Validate removal using MediatR command
            var removeCommand = new RemovePartFromShipmentCommand
            {
                PartNumber = SelectedPart.PartNumber,
            };

            var validationResult = await _mediator.Send(removeCommand);

            if (!validationResult.IsSuccess)
            {
                await _errorHandler.HandleErrorAsync(
                    validationResult.ErrorMessage ?? "Failed to validate part removal",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                );
                return;
            }

            // Validation passed - remove from ObservableCollection
            var removedPartNumber = SelectedPart.PartNumber;
            Parts.Remove(SelectedPart);

            if (Parts.Count == 0 && HasPendingShipment && _currentShipmentId.HasValue)
            {
                var deleteResult = await _mediator.Send(
                    new DeletePendingShipmentCommand { ShipmentId = _currentShipmentId.Value }
                );

                if (!deleteResult.IsSuccess)
                {
                    await _errorHandler.HandleErrorAsync(
                        deleteResult.ErrorMessage ?? "Failed to delete empty pending shipment",
                        Enum_ErrorSeverity.Medium,
                        null,
                        true
                    );
                    return;
                }

                HasPendingShipment = false;
                _currentShipmentId = null;
                StatusMessage = "Pending shipment removed";
                await RefreshActiveQueueAvailabilityAsync();
            }

            await _logger.LogInfoAsync($"User removed part {removedPartNumber} from shipment");
            ValidateSaveEligibility();
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error removing part: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error removing part from shipment",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            RefreshCommandStates();
        }
    }

    /// <summary>
    /// Saves the shipment (if not already saved), runs component explosion, and confirms
    /// label data in the database.  Returns a summary of parts and piece counts.
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanGenerateLabels))]
    private async Task GenerateLabelsAsync()
    {
        var shouldResetStatusToReady = false;

        try
        {
            IsBusy = true;
            StatusMessage = "Generating labels...";

            int shipmentId;

            // First, save the shipment if not already saved
            if (!HasPendingShipment)
            {
                var saveResult = await SaveShipmentInternalAsync();
                if (!saveResult.IsSuccess)
                {
                    await _errorHandler.HandleErrorAsync(
                        saveResult.ErrorMessage
                            ?? "Failed to save shipment before generating labels",
                        Enum_ErrorSeverity.Medium,
                        null,
                        true
                    );
                    return;
                }

                shipmentId = saveResult.Data.ShipmentId;
                _currentShipmentId = shipmentId;
                HasPendingShipment = true;
            }
            else if (_currentShipmentId.HasValue && _currentShipmentId.Value > 0)
            {
                shipmentId = _currentShipmentId.Value;
            }
            else
            {
                var pendingResult = await _mediator.Send(
                    new GetPendingShipmentQuery
                    {
                        UserName =
                            _sessionManager.CurrentSession?.User?.WindowsUsername
                            ?? Environment.UserName,
                    }
                );

                if (!pendingResult.IsSuccess || pendingResult.Data == null)
                {
                    await _errorHandler.HandleErrorAsync(
                        "No pending shipment found",
                        Enum_ErrorSeverity.Medium,
                        null,
                        true
                    );
                    return;
                }

                shipmentId = pendingResult.Data.Id;
                _currentShipmentId = shipmentId;
                HasPendingShipment = true;
            }

            // Generate label data using MediatR query
            var labelQuery = new GenerateLabelQuery { ShipmentId = shipmentId };
            var labelResult = await _mediator.Send(labelQuery);

            if (labelResult.IsSuccess)
            {
                _lastGeneratedShipmentFingerprint = BuildCurrentGenerationFingerprint(shipmentId);
                SuccessMessage = $"Labels generated successfully!\n{labelResult.Data}";
                IsSuccessMessageVisible = true;
                StatusMessage = "Labels generated";
                shouldResetStatusToReady = true;
                await _logger.LogInfoAsync(
                    $"Labels generated for shipment ID: {shipmentId}: {labelResult.Data}"
                );
            }
            else
            {
                await _errorHandler.HandleErrorAsync(
                    labelResult.ErrorMessage ?? "Failed to generate labels",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error generating labels: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error generating labels",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;

            if (shouldResetStatusToReady)
            {
                SetReadyStatus();
            }

            RefreshCommandStates();
        }
    }

    [RelayCommand(CanExecute = nameof(CanPreviewEmail))]
    private async Task PreviewEmailAsync()
    {
        var shouldResetStatusToReady = false;

        try
        {
            IsBusy = true;
            StatusMessage = "Formatting email...";

            int shipmentId;

            if (!HasPendingShipment)
            {
                var saveResult = await SaveShipmentInternalAsync();
                if (!saveResult.IsSuccess)
                {
                    await _errorHandler.HandleErrorAsync(
                        saveResult.ErrorMessage ?? "Failed to save shipment before preview",
                        Enum_ErrorSeverity.Medium,
                        null,
                        true
                    );
                    return;
                }

                shipmentId = saveResult.Data.ShipmentId;
                HasPendingShipment = true;
            }
            else
            {
                if (_currentShipmentId.HasValue && _currentShipmentId.Value > 0)
                {
                    shipmentId = _currentShipmentId.Value;
                }
                else
                {
                    var pendingResult = await _mediator.Send(
                        new GetPendingShipmentQuery
                        {
                            UserName =
                                _sessionManager.CurrentSession?.User?.WindowsUsername
                                ?? Environment.UserName,
                        }
                    );

                    if (!pendingResult.IsSuccess || pendingResult.Data == null)
                    {
                        await _errorHandler.HandleErrorAsync(
                            "No pending shipment found",
                            Enum_ErrorSeverity.Medium,
                            null,
                            true
                        );
                        return;
                    }

                    shipmentId = pendingResult.Data.Id;
                    _currentShipmentId = shipmentId;
                }
            }

            var emailResult = await _mediator.Send(
                new FormatEmailDataQuery { ShipmentId = shipmentId }
            );

            if (!emailResult.IsSuccess || emailResult.Data == null)
            {
                await _errorHandler.HandleErrorAsync(
                    emailResult.ErrorMessage ?? "Failed to format email data",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
                return;
            }

            await ShowEmailPreviewDialogAsync(emailResult.Data);
            shouldResetStatusToReady = true;
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error previewing email: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error previewing email",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;

            if (shouldResetStatusToReady)
            {
                SetReadyStatus();
            }

            RefreshCommandStates();
        }
    }

    [RelayCommand]
    private async Task OpenMasterLabelDialogAsync()
    {
        if (_masterLabelDialog is null || _labelPathResolver is null)
        {
            return;
        }

        try
        {
            var operatorEmployeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
            if (operatorEmployeeNumber <= 0)
            {
                StatusMessage = "No signed-in operator. Sign in before printing a master label.";
                return;
            }

            var operatorName =
                _sessionManager.CurrentSession?.User?.WindowsUsername ?? Environment.UserName;

            var rowsResult = await _mediator.Send(new GetVolvoGeneratedLabelDataQuery());
            if (!rowsResult.IsSuccess)
            {
                StatusMessage = $"Could not load generated label rows: {rowsResult.ErrorMessage}";
                return;
            }

            var ownRows = (rowsResult.Data ?? new List<Model_VolvoGeneratedLabelData>())
                .Where(row => row.EmployeeNumber == operatorEmployeeNumber)
                .ToList();

            var poNumberByShipment = new Dictionary<int, string>();
            foreach (var shipmentId in ownRows.Select(row => row.ShipmentId).Distinct())
            {
                var detail = await _mediator.Send(new GetShipmentDetailQuery { ShipmentId = shipmentId });
                poNumberByShipment[shipmentId] = detail.IsSuccess
                    ? detail.Data?.Shipment.PONumber ?? string.Empty
                    : string.Empty;
            }

            var rows = ownRows.ConvertAll(row => new Model_MasterLabelSourceRow
                {
                    Module = "Volvo",
                    SourceRowId = row.Id.ToString(),
                    LoadNumber = string.Empty,
                    WeightQuantity = row.Quantity,
                    HeatLotNumber = string.Empty,
                    InitialLocation = string.Empty,
                    PoNumber = poNumberByShipment.TryGetValue(row.ShipmentId, out var poNumber)
                        ? poNumber
                        : string.Empty,
                    PartId = row.PartNumber,
                    Location = string.Empty,
                    WorkDate = DateOnly.FromDateTime(row.ShipmentDate),
                    OperatorEmployeeNumber = operatorEmployeeNumber,
                });

            var masterLabelPath = await _labelPathResolver.ResolveAsync(
                Helper_MasterLabelPathRequest.ForVolvo()
            );

            await _masterLabelDialog.ShowAsync(
                "Volvo",
                operatorEmployeeNumber,
                operatorName,
                rows,
                masterLabelPath,
                LoadMasterLabelHistoryAsync,
                LoadMasterLabelPartSuggestionsAsync
            );

            if (_masterLabelDialog.ViewModel.WantsLabelPathSettings)
            {
                await RedirectToSettingsPageAsync(
                    typeof(Module_Settings.Volvo.Views.View_Settings_Volvo_LabelPaths),
                    "Opening the label path settings so the master label file can be set."
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync(
                $"Error opening the master label dialog: {ex.Message}",
                ex
            );
            StatusMessage = "The master label dialog could not be opened.";
        }
    }

    /// <summary>
    /// Opens the print control for the rows currently saved on the Volvo label data table, so a queued tag
    /// can be printed again without regenerating the shipment's labels. Volvo has no miniature tag.
    /// </summary>
    /// <returns>A task that completes when the control has been closed.</returns>
    [RelayCommand(CanExecute = nameof(CanPrintSavedLabels))]
    private async Task PrintSavedLabelsAsync()
    {
        if (_savedLabelsDialogFactory is null || _labelPrinting is null)
        {
            StatusMessage =
                "The saved label control is not available. Open the label in LabelView instead.";
            return;
        }

        try
        {
            var dialog = _savedLabelsDialogFactory();

            await dialog.ShowAsync(
                "Volvo",
                offersMiniLabel: false,
                LoadSavedLabelRowsAsync,
                PrintSavedLabelRowsAsync,
                showLotCodeCards: null,
                GetWindowHandle?.Invoke() ?? IntPtr.Zero
            );
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync(
                $"The saved Volvo label rows could not be shown: {ex.Message}",
                ex
            );
            StatusMessage = "The saved label rows could not be shown.";
        }
    }

    /// <summary>Reads the rows currently saved on the Volvo label data table.</summary>
    private async Task<IReadOnlyList<Model_PrintSavedLabelRow>> LoadSavedLabelRowsAsync(
        System.Threading.CancellationToken cancellationToken
    )
    {
        var queued = await _mediator.Send(new GetVolvoGeneratedLabelDataQuery());

        if (!queued.IsSuccess)
        {
            throw new InvalidOperationException(queued.ErrorMessage);
        }

        _savedLabelRows = queued.Data ?? [];

        return _savedLabelRows
            .Select(row => new Model_PrintSavedLabelRow
            {
                SourceRowId = row.Id.ToString(),
                LabelNumber = row.SkidNumber.ToString(),
                PartId = row.PartNumber ?? string.Empty,
                PartDescription = row.PartDescription ?? string.Empty,
                Quantity = row.Quantity,
                WorkDate = DateOnly.FromDateTime(row.ShipmentDate),
                OperatorEmployeeNumber = row.EmployeeNumber ?? 0,
            })
            .ToList();
    }

    /// <summary>Prints the ticked saved rows on the Volvo tag through the one preview.</summary>
    private async Task<Model_PrintJobResult> PrintSavedLabelRowsAsync(
        IReadOnlyList<Model_PrintSavedLabelRow> rows,
        bool isMini,
        IntPtr ownerWindowHandle
    )
    {
        var chosen = rows.Select(row => row.SourceRowId).ToHashSet(StringComparer.Ordinal);
        var mine = _savedLabelRows.Where(row => chosen.Contains(row.Id.ToString())).ToList();

        if (mine.Count == 0)
        {
            return new Model_PrintJobResult
            {
                JobId = Guid.NewGuid().ToString("N"),
                Outcome = Module_Shared.Enums.Enum_PrintJobOutcome.Refused,
                Message = "No saved row matched what was ticked, so nothing was printed.",
            };
        }

        var tags = Helper_VolvoLabelContent.BuildAll(mine);

        return await _labelPrinting!.PreviewVolvoLabelsAsync(
            tags,
            // The saved-label window's own handle keeps the preview over the rows rather than over the page.
            ownerWindowHandle != IntPtr.Zero
                ? ownerWindowHandle
                : GetWindowHandle?.Invoke() ?? IntPtr.Zero
        );
    }

    /// <summary>
    /// Supplies archived Volvo rows to the master label dialog. A failed read throws, so the dialog
    /// reports why instead of presenting an empty range as "no rows matched".
    /// </summary>
    private async Task<IReadOnlyList<Model_MasterLabelSourceRow>> LoadMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    )
    {
        var result = await _mediator.Send(new GetVolvoMasterLabelHistoryQuery(from, to, partId));

        return result.IsSuccess
            ? result.Data ?? new List<Model_MasterLabelSourceRow>()
            : throw new InvalidOperationException(result.ErrorMessage);
    }

    /// <summary>
    /// Supplies the part numbers the live queue and the archive hold for a range, which is what the
    /// dialog suggests while the operator types. An empty list is enough for a failed read.
    /// </summary>
    private async Task<IReadOnlyList<string>> LoadMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    )
    {
        var result = await _mediator.Send(new GetVolvoMasterLabelPartSuggestionsQuery(from, to));

        return result.IsSuccess ? result.Data ?? new List<string>() : new List<string>();
    }

    [RelayCommand]
    private Task OpenVolvoLabelAsync() => PrintVolvoLabelsAsync();

    /// <summary>
    /// Opens the Volvo label file in LABELVIEW, which stays offered while the native layout waits on the
    /// owner's sign-off.
    /// </summary>
    [RelayCommand]
    private Task OpenVolvoLabelFileAsync() => OpenLabelAsync(s_volvoLabelSource, "Volvo Label");

    /// <summary>
    /// Prints the signed-in operator's queued Volvo tags from the application's own layout through the one
    /// preview.
    /// </summary>
    /// <remarks>
    /// The queued rows carry the operator who queued them, so this prints that operator's tags and never a
    /// colleague's. The re-queue procedure mints a fresh row id, so a queued tag cannot be traced back to the
    /// history row it came from, which is why the scope is the operator's queue rather than this page's batch.
    /// </remarks>
    private async Task PrintVolvoLabelsAsync()
    {
        if (_labelPrinting is null)
        {
            StatusMessage =
                "The application label printer is not available. Open the label in LabelView instead.";
            return;
        }

        var employeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;

        if (employeeNumber <= 0)
        {
            StatusMessage = "No signed-in operator. Sign in before printing a Volvo label.";
            return;
        }

        try
        {
            var queued = await _mediator.Send(new GetVolvoGeneratedLabelDataQuery());

            if (!queued.IsSuccess)
            {
                StatusMessage = $"Could not read the label queue: {queued.ErrorMessage}";
                return;
            }

            var mine = (queued.Data ?? new List<Model_VolvoGeneratedLabelData>())
                .Where(row => (row.EmployeeNumber ?? 0) == employeeNumber)
                .ToList();

            if (mine.Count == 0)
            {
                StatusMessage = "There are no queued Volvo labels to print. Generate the labels first.";
                return;
            }

            var tags = Helper_VolvoLabelContent.BuildAll(mine);
            var result = await _labelPrinting.PreviewVolvoLabelsAsync(
                tags,
                GetWindowHandle?.Invoke() ?? IntPtr.Zero
            );

            StatusMessage = Helper_SharedPrintResultText.Describe(result);
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "The Volvo labels could not be printed.",
                Enum_ErrorSeverity.Error,
                ex
            );
        }
    }

    /// <summary>
    /// Set by the view's code-behind so a print action can parent its print preview to the app window
    /// without the ViewModel taking a dependency on UI types.
    /// </summary>
    public Func<IntPtr>? GetWindowHandle { get; set; }

    private async Task OpenLabelAsync(Model_LabelPathSource source, string labelName)
    {
        var executablePath = await _labelViewLauncher.ResolveExecutablePathAsync();
        if (string.IsNullOrWhiteSpace(executablePath))
        {
            await RedirectToSettingsPageAsync(
                typeof(Module_Settings.Core.Views.View_Settings_LabelViewExecutable),
                "LabelView is not configured. Opening LabelView settings."
            );
            return;
        }

        if (_labelPathResolver is null)
        {
            return;
        }

        var labelPath = await _labelPathResolver.ResolveAsync(source);
        if (!_labelViewLauncher.IsLabelFilePathValid(labelPath))
        {
            await RedirectToSettingsPageAsync(
                typeof(Module_Settings.Core.Views.View_Settings_LabelViewExecutable),
                $"{labelName} path is missing or invalid. Opening LabelView settings."
            );
            return;
        }

        var launchResult = await _labelViewLauncher.LaunchOrFocusLabelAsync(labelPath);
        if (!launchResult.IsSuccess)
        {
            await _errorHandler.HandleDaoErrorAsync(launchResult, nameof(OpenLabelAsync));
            return;
        }

        StatusMessage = $"{labelName} opened in LabelView.";
    }

    private async Task ShowEmailPreviewDialogAsync(Model_VolvoEmailData emailData)
    {
        try
        {
            var xamlRoot = _windowService.GetXamlRoot();
            if (xamlRoot == null)
            {
                await _errorHandler.ShowUserErrorAsync(
                    "Cannot show the email preview because the window host is unavailable.",
                    "Email Preview",
                    nameof(ShowEmailPreviewDialogAsync)
                );
                return;
            }

            var toResult = await _recipientSettings.GetFormattedRecipientsAsync("To");
            var ccResult = await _recipientSettings.GetFormattedRecipientsAsync("CC");

            string toRecipients =
                toResult.IsSuccess && toResult.Data != null ? toResult.Data : string.Empty;
            string ccRecipients =
                ccResult.IsSuccess && ccResult.Data != null ? ccResult.Data : string.Empty;

            var formattedEmailDocument = BuildFormattedEmailDocument(emailData);
            var dialogModel = BuildEmailPreviewDialogModel(
                emailData,
                toRecipients,
                ccRecipients,
                formattedEmailDocument
            );
            var dialog = new Views.View_Volvo_EmailPreviewDialog { XamlRoot = xamlRoot };
            dialog.Initialize(dialogModel);

            var result = await dialog.ShowAsync();

            if (result == ContentDialogResult.Primary)
            {
                var copySucceeded = await dialog.CopyEmailBodyAsync();
                if (!copySucceeded)
                {
                    return;
                }

                SuccessMessage =
                    "Email copied to clipboard (paste into Outlook as formatted table)!";
                IsSuccessMessageVisible = true;
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error showing email preview dialog: {ex.Message}", ex);
            await _errorHandler.ShowUserErrorAsync(
                "The email preview could not be opened.",
                "Email Preview",
                nameof(ShowEmailPreviewDialogAsync)
            );
        }
    }

    [RelayCommand]
    private async Task ViewLabelDataAsync()
    {
        try
        {
            await WaitForPendingAutoSaveAsync();

            if (_currentShipmentId.HasValue && _currentShipmentId.Value > 0)
            {
                var syncResult = await SyncGeneratedLabelDataAsync(_currentShipmentId);
                if (!syncResult.IsSuccess)
                {
                    await _errorHandler.ShowUserErrorAsync(
                        syncResult.ErrorMessage ?? "Failed to refresh generated label data.",
                        "Generated Label Data",
                        nameof(ViewLabelDataAsync)
                    );
                    return;
                }
            }

            var xamlRoot = _windowService.GetXamlRoot();
            if (xamlRoot == null)
            {
                await _errorHandler.ShowUserErrorAsync(
                    "Cannot show the label data dialog because the window host is unavailable.",
                    "Generated Label Data",
                    nameof(ViewLabelDataAsync)
                );
                return;
            }

            if (_generatedLabelDataDialog is null)
            {
                await _errorHandler.ShowUserErrorAsync(
                    "The generated label data dialog is unavailable.",
                    "Generated Label Data",
                    nameof(ViewLabelDataAsync)
                );
                return;
            }

            _generatedLabelDataDialog.XamlRoot = xamlRoot;
            await _generatedLabelDataDialog.InitializeAsync();
            await _generatedLabelDataDialog.ShowAsync();
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync(
                $"Error showing generated label data dialog: {ex.Message}",
                ex
            );
            await _errorHandler.ShowUserErrorAsync(
                "The generated label data dialog could not be opened.",
                "Generated Label Data",
                nameof(ViewLabelDataAsync)
            );
        }
    }

    private async Task RedirectToSettingsPageAsync(Type pageType, string statusMessage)
    {
        var navigationSucceeded = await _windowService.NavigateToSettingsPageAsync(pageType);
        StatusMessage = navigationSucceeded
            ? statusMessage
            : $"{statusMessage} Unable to navigate automatically.";
    }

    private Model_VolvoEmailPreviewDialog BuildEmailPreviewDialogModel(
        Model_VolvoEmailData emailData,
        string toRecipients,
        string ccRecipients,
        Model_FormattedReportDocument formattedEmailDocument
    )
    {
        return new Model_VolvoEmailPreviewDialog
        {
            ToRecipients = toRecipients,
            CcRecipients = ccRecipients,
            Subject = emailData.Subject,
            AdditionalNotes = emailData.AdditionalNotes,
            PreviewHtmlDocument = BuildPreviewHtmlDocument(formattedEmailDocument.HtmlFragment),
            PlainTextPreview = BuildPlainTextEmail(emailData),
            FormattedEmailDocument = formattedEmailDocument,
        };
    }

    private string BuildPlainTextEmail(Model_VolvoEmailData emailData)
    {
        var text = new StringBuilder();
        text.AppendLine(emailData.Greeting);
        text.AppendLine();
        text.AppendLine(emailData.Message);
        text.AppendLine();

        if (emailData.Discrepancies.Count > 0)
        {
            text.AppendLine("**DISCREPANCIES NOTED**");
            text.AppendLine();
            text.AppendLine("Part Number\tPacklist Qty\tReceived Qty\tDifference\tNote");
            text.AppendLine(new string('-', 80));
            foreach (var disc in emailData.Discrepancies)
            {
                string diffStr =
                    disc.Difference > 0 ? $"+{disc.Difference}" : disc.Difference.ToString();
                text.AppendLine(
                    $"{disc.PartNumber}\t{disc.PacklistQty}\t{disc.ReceivedQty}\t{diffStr}\t{disc.Note}"
                );
            }
            text.AppendLine();
        }

        text.AppendLine("Requested Lines:");
        text.AppendLine();
        text.AppendLine("Part Number\tQuantity (pcs)");
        text.AppendLine(new string('-', 40));
        foreach (var kvp in emailData.RequestedLines.OrderBy(x => x.Key))
        {
            text.AppendLine($"{kvp.Key}\t{kvp.Value}");
        }
        text.AppendLine();

        if (!string.IsNullOrWhiteSpace(emailData.AdditionalNotes))
        {
            text.AppendLine("Additional Notes:");
            text.AppendLine(emailData.AdditionalNotes);
            text.AppendLine();
        }
        return text.ToString();
    }

    private static Model_FormattedReportDocument BuildFormattedEmailDocument(
        Model_VolvoEmailData emailData
    )
    {
        var html = new StringBuilder();
        var plainText = new StringBuilder();

        html.AppendLine("<div style='font-family: Calibri, Arial, sans-serif; font-size: 11pt;'>");
        plainText.AppendLine(emailData.Greeting);
        plainText.AppendLine();
        plainText.AppendLine(emailData.Message);
        plainText.AppendLine();

        AppendSectionStart(html, "Message", "#edf2f7", "#1f2937");
        html.AppendLine(
            $"<div style='margin: 0 0 8px 0;'>{System.Net.WebUtility.HtmlEncode(emailData.Greeting)}</div>"
        );
        html.AppendLine(
            $"<div style='margin: 0;'>{System.Net.WebUtility.HtmlEncode(emailData.Message)}</div>"
        );
        AppendSectionEnd(html);

        if (emailData.Discrepancies.Count > 0)
        {
            AppendSectionStart(html, "Discrepancies Noted", "#fde68a", "#1f2937");
            html.AppendLine(
                "<table style='border-collapse: collapse; width: 100%; table-layout: auto; margin: 6px 0 10px 0;'>"
            );
            html.AppendLine("<thead>");
            html.AppendLine(
                "<tr style='background-color: #fde68a; color: #1f2937; font-weight: 700;'>"
            );
            AppendHeaderCell(html, "Part Number");
            AppendHeaderCell(html, "Packlist Qty (pcs)");
            AppendHeaderCell(html, "Received Qty (pcs)");
            AppendHeaderCell(html, "Difference (pcs)");
            AppendHeaderCell(html, "Note");
            html.AppendLine("</tr>");
            html.AppendLine("</thead>");
            html.AppendLine("<tbody>");

            plainText.AppendLine("**DISCREPANCIES NOTED**");
            plainText.AppendLine();
            plainText.AppendLine(
                "Part Number\tPacklist Qty (pcs)\tReceived Qty (pcs)\tDifference (pcs)\tNote"
            );
            plainText.AppendLine(new string('-', 80));

            foreach (var disc in emailData.Discrepancies)
            {
                string diffStr =
                    disc.Difference > 0 ? $"+{disc.Difference}" : disc.Difference.ToString();
                html.AppendLine("<tr style='background-color: #ffffff;'>");
                AppendBodyCell(html, disc.PartNumber);
                AppendBodyCell(html, disc.PacklistQty.ToString(), "right");
                AppendBodyCell(html, disc.ReceivedQty.ToString(), "right");
                AppendBodyCell(html, diffStr, "right");
                AppendBodyCell(html, disc.Note);
                html.AppendLine("</tr>");
                plainText.AppendLine(
                    $"{disc.PartNumber}\t{disc.PacklistQty}\t{disc.ReceivedQty}\t{diffStr}\t{disc.Note}"
                );
            }

            html.AppendLine("</tbody>");
            html.AppendLine("</table>");
            AppendSectionEnd(html);
            plainText.AppendLine();
        }

        AppendSectionStart(html, "Requested Lines", "#dbeafe", "#1d4ed8");
        html.AppendLine(
            "<table style='border-collapse: collapse; width: 100%; table-layout: auto; margin: 6px 0 10px 0;'>"
        );
        html.AppendLine("<thead>");
        html.AppendLine(
            "<tr style='background-color: #dbeafe; color: #1d4ed8; font-weight: 700;'>"
        );
        AppendHeaderCell(html, "Part Number");
        AppendHeaderCell(html, "Quantity (pcs)");
        html.AppendLine("</tr>");
        html.AppendLine("</thead>");
        html.AppendLine("<tbody>");

        plainText.AppendLine("Requested Lines:");
        plainText.AppendLine();
        plainText.AppendLine("Part Number\tQuantity (pcs)");
        plainText.AppendLine(new string('-', 40));

        foreach (var kvp in emailData.RequestedLines.OrderBy(x => x.Key))
        {
            html.AppendLine("<tr style='background-color: #ffffff;'>");
            AppendBodyCell(html, kvp.Key);
            AppendBodyCell(html, kvp.Value.ToString(), "right");
            html.AppendLine("</tr>");
            plainText.AppendLine($"{kvp.Key}\t{kvp.Value}");
        }

        html.AppendLine("</tbody>");
        html.AppendLine("</table>");
        AppendSectionEnd(html);
        plainText.AppendLine();

        if (!string.IsNullOrWhiteSpace(emailData.AdditionalNotes))
        {
            AppendSectionStart(html, "Additional Notes", "#e2e8f0", "#475569");
            html.AppendLine(
                $"<div style='white-space: pre-wrap;'>{System.Net.WebUtility.HtmlEncode(emailData.AdditionalNotes)}</div>"
            );
            AppendSectionEnd(html);

            plainText.AppendLine("Additional Notes:");
            plainText.AppendLine(emailData.AdditionalNotes);
            plainText.AppendLine();
        }

        html.AppendLine("</div>");

        return new Model_FormattedReportDocument
        {
            HtmlFragment = html.ToString(),
            PlainText = plainText.ToString(),
        };
    }

    private static string BuildPreviewHtmlDocument(string htmlFragment)
    {
        return "<!DOCTYPE html>"
            + "<html><head><meta charset=\"utf-8\" />"
            + "<style>body { margin: 0; padding: 12px; background: #ffffff; }</style>"
            + "</head><body>"
            + htmlFragment
            + "</body></html>";
    }

    private static void AppendSectionStart(
        StringBuilder html,
        string title,
        string accentBackground,
        string accentForeground
    )
    {
        html.AppendLine(
            "<div style='margin: 0 0 16px 0; border: 1px solid #cbd5e1; border-radius: 4px; overflow: hidden; background-color: #ffffff;'>"
        );
        html.AppendLine(
            $"<div style='background-color: {accentBackground}; color: {accentForeground}; padding: 10px 12px; font-weight: 700; display: block;'>{System.Net.WebUtility.HtmlEncode(title)}</div>"
        );
        html.AppendLine("<div style='padding: 10px 12px 12px 12px;'>");
    }

    private static void AppendSectionEnd(StringBuilder html)
    {
        html.AppendLine("</div>");
        html.AppendLine("</div>");
    }

    private static void AppendHeaderCell(StringBuilder html, string value)
    {
        html.AppendLine(
            $"<th style='border: 1px solid #c8d6e5; padding: 6px 10px; text-align: left; vertical-align: top; word-wrap: break-word;'>{System.Net.WebUtility.HtmlEncode(value)}</th>"
        );
    }

    private static void AppendBodyCell(StringBuilder html, string? value, string alignment = "left")
    {
        html.AppendLine(
            $"<td style='border: 1px solid #c8d6e5; padding: 6px 10px; text-align: {alignment}; vertical-align: top; word-wrap: break-word;'>{System.Net.WebUtility.HtmlEncode(value ?? string.Empty)}</td>"
        );
    }

    [RelayCommand]
    private void ViewHistory()
    {
        _logger.LogInfo("Navigating to Volvo Shipment History");
#pragma warning disable CS0618
        var view = App.GetService<Views.View_Volvo_History>();
#pragma warning restore CS0618
        if (view != null && App.MainWindow is MainWindow mainWindow)
        {
            mainWindow.SetContentPage(view, "Volvo Shipment History");
        }
    }

    /// <summary>
    /// Saves shipment as pending using SavePendingShipmentCommand (CQRS)
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanSaveAsPending))]
    private async Task SaveAsPendingAsync()
    {
        var shouldResetStatusToReady = false;

        try
        {
            IsBusy = true;
            StatusMessage = "Saving shipment...";

            // Validate first
            if (!ValidateShipment())
            {
                await _errorHandler.HandleErrorAsync(
                    "Please add at least one part before saving",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                );
                return;
            }

            // Build command with ShipmentLineDto list
            var partsDto = Parts
                .Select(p => new ShipmentLineDto
                {
                    PartNumber = p.PartNumber,
                    Location = p.Location,
                    QuantityPerSkid = p.QuantityPerSkid,
                    ReceivedSkidCount = p.ReceivedSkidCount,
                    PoStatus = VolvoLinePoStatus.NormalizeStorageValue(p.PoStatus),
                    ExpectedSkidCount = p.ExpectedSkidCount.HasValue
                        ? (int?)p.ExpectedSkidCount.Value
                        : null,
                    HasDiscrepancy = p.HasDiscrepancy,
                    DiscrepancyNote = p.DiscrepancyNote ?? string.Empty,
                })
                .ToList();

            var saveCommand = new SavePendingShipmentCommand
            {
                ShipmentDate = ShipmentDate ?? DateTimeOffset.Now,
                ShipmentNumber = ShipmentNumber,
                Notes = Notes ?? string.Empty,
                Parts = partsDto,
            };

            var result = await _mediator.Send(saveCommand);

            if (result.IsSuccess)
            {
                _currentShipmentId = result.Data;
                SuccessMessage = $"Shipment #{ShipmentNumber} saved as pending";
                IsSuccessMessageVisible = true;
                HasPendingShipment = true;
                HasActiveQueueRows = true;
                StatusMessage = "Shipment saved";
                shouldResetStatusToReady = true;
                await _logger.LogInfoAsync(
                    $"Shipment #{ShipmentNumber} saved as pending (ID: {result.Data})"
                );
            }
            else
            {
                await _errorHandler.HandleErrorAsync(
                    result.ErrorMessage ?? "Failed to save shipment",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error saving shipment: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error saving shipment",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;

            if (shouldResetStatusToReady)
            {
                SetReadyStatus();
            }

            RefreshCommandStates();
        }
    }

    /// <summary>
    /// Internal save method for backward compatibility (legacy code)
    /// TODO: Migrate all callers to use SavePendingShipmentCommand directly
    /// </summary>
    private async Task<
        Model_Dao_Result<(int ShipmentId, int ShipmentNumber)>
    > SaveShipmentInternalAsync()
    {
        // Validate
        if (!ValidateShipment())
        {
            return Model_Dao_Result_Factory.Failure<(int ShipmentId, int ShipmentNumber)>(
                "Shipment validation failed"
            );
        }

        // Use MediatR command for save
        var partsDto = Parts
            .Select(p => new ShipmentLineDto
            {
                PartNumber = p.PartNumber,
                Location = p.Location,
                QuantityPerSkid = p.QuantityPerSkid,
                ReceivedSkidCount = p.ReceivedSkidCount,
                PoStatus = VolvoLinePoStatus.NormalizeStorageValue(p.PoStatus),
                ExpectedSkidCount = p.ExpectedSkidCount.HasValue
                    ? (int?)p.ExpectedSkidCount.Value
                    : null,
                HasDiscrepancy = p.HasDiscrepancy,
                DiscrepancyNote = p.DiscrepancyNote ?? string.Empty,
            })
            .ToList();

        var saveCommand = new SavePendingShipmentCommand
        {
            ShipmentId = _currentShipmentId,
            ShipmentDate = ShipmentDate ?? DateTimeOffset.Now,
            ShipmentNumber = ShipmentNumber,
            Notes = Notes ?? string.Empty,
            Parts = partsDto,
        };

        try
        {
            var result = await _mediator.Send(saveCommand);

            if (result.IsSuccess)
            {
                _currentShipmentId = result.Data;
                HasPendingShipment = true;
                HasActiveQueueRows = true;
                return new Model_Dao_Result<(int ShipmentId, int ShipmentNumber)>
                {
                    Success = true,
                    Data = (result.Data, ShipmentNumber),
                };
            }

            return Model_Dao_Result_Factory.Failure<(int ShipmentId, int ShipmentNumber)>(
                result.ErrorMessage
            );
        }
        catch (FluentValidation.ValidationException vex)
        {
            var errors = string.Join("; ", vex.Errors.Select(e => e.ErrorMessage));
            return Model_Dao_Result_Factory.Failure<(int ShipmentId, int ShipmentNumber)>(
                $"Validation failed: {errors}"
            );
        }
        catch (Exception ex)
        {
            return Model_Dao_Result_Factory.Failure<(int ShipmentId, int ShipmentNumber)>(
                $"Save failed: {ex.Message}"
            );
        }
    }

    /// <summary>
    /// Completes pending shipment using CompleteShipmentCommand (CQRS)
    /// </summary>
    [RelayCommand(CanExecute = nameof(CanCompleteShipment))]
    private async Task CompleteShipmentAsync()
    {
        // This will be used when completing a pending shipment with PO/Receiver numbers
        try
        {
            IsBusy = true;
            StatusMessage = "Completing shipment...";

            Model_VolvoShipment? shipment = null;

            if (_currentShipmentId.HasValue && _currentShipmentId.Value > 0)
            {
                var detailResult = await _mediator.Send(
                    new GetShipmentDetailQuery { ShipmentId = _currentShipmentId.Value }
                );

                if (detailResult.IsSuccess && detailResult.Data != null)
                {
                    shipment = detailResult.Data.Shipment;
                }
            }

            if (shipment == null)
            {
                var pendingResult = await _mediator.Send(
                    new GetPendingShipmentQuery
                    {
                        UserName =
                            _sessionManager.CurrentSession?.User?.WindowsUsername
                            ?? Environment.UserName,
                    }
                );

                if (!pendingResult.IsSuccess || pendingResult.Data == null)
                {
                    await _errorHandler.HandleErrorAsync(
                        "No pending shipment found",
                        Enum_ErrorSeverity.Medium,
                        null,
                        true
                    );
                    return;
                }

                shipment = pendingResult.Data;
                _currentShipmentId = shipment.Id;
                HasPendingShipment = true;
            }

            // Show completion dialog
            await ShowCompletionDialogAsync(shipment);
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error completing shipment: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error completing shipment",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;
            RefreshCommandStates();
        }
    }

    private async Task ShowCompletionDialogAsync(Model_VolvoShipment shipment)
    {
        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            return;
        }

        var dialog = new ContentDialog
        {
            Title = $"Complete Shipment #{shipment.ShipmentNumber}",
            PrimaryButtonText = "Complete",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = xamlRoot,
        };

        var stackPanel = new StackPanel { Spacing = 12 };

        var poTextBox = new TextBox
        {
            Header = "PO Number",
            PlaceholderText = "Enter PO number (e.g., PO-062450)",
        };

        var receiverTextBox = new TextBox
        {
            Header = "Receiver Number",
            PlaceholderText = "Enter receiver number (e.g., 134393)",
        };

        stackPanel.Children.Add(poTextBox);
        stackPanel.Children.Add(receiverTextBox);
        dialog.Content = stackPanel;

        var result = await dialog.ShowAsync();

        if (result != ContentDialogResult.Primary)
        {
            SetReadyStatus();
            return;
        }

        if (result == ContentDialogResult.Primary)
        {
            if (
                string.IsNullOrWhiteSpace(poTextBox.Text)
                || string.IsNullOrWhiteSpace(receiverTextBox.Text)
            )
            {
                await _errorHandler.HandleErrorAsync(
                    "PO Number and Receiver Number are required",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                );
                return;
            }

            // Use MediatR CompleteShipmentCommand
            var partsDto = Parts
                .Select(p => new ShipmentLineDto
                {
                    PartNumber = p.PartNumber,
                    Location = p.Location,
                    QuantityPerSkid = p.QuantityPerSkid,
                    ReceivedSkidCount = p.ReceivedSkidCount,
                    PoStatus = VolvoLinePoStatus.NormalizeStorageValue(p.PoStatus),
                    ExpectedSkidCount = p.ExpectedSkidCount.HasValue
                        ? (int?)p.ExpectedSkidCount.Value
                        : null,
                    HasDiscrepancy = p.HasDiscrepancy,
                    DiscrepancyNote = p.DiscrepancyNote ?? string.Empty,
                })
                .ToList();

            var completeCommand = new CompleteShipmentCommand
            {
                ShipmentId = _currentShipmentId ?? shipment.Id,
                ShipmentDate = ShipmentDate ?? DateTimeOffset.Now,
                ShipmentNumber = ShipmentNumber,
                PONumber = poTextBox.Text.Trim(),
                ReceiverNumber = receiverTextBox.Text.Trim(),
                Notes = Notes ?? string.Empty,
                Parts = partsDto,
            };

            var completeResult = await _mediator.Send(completeCommand);

            if (completeResult.IsSuccess)
            {
                SuccessMessage = $"Shipment #{ShipmentNumber} completed successfully!";
                IsSuccessMessageVisible = true;
                HasPendingShipment = false;
                _currentShipmentId = null;
                await RefreshActiveQueueAvailabilityAsync();
                await _logger.LogInfoAsync(
                    $"Shipment #{ShipmentNumber} completed with PO: {poTextBox.Text.Trim()}"
                );

                // Clear the form
                ClearShipmentForm();
                SetReadyStatus();
            }
            else
            {
                await _errorHandler.HandleErrorAsync(
                    completeResult.ErrorMessage ?? "Failed to complete shipment",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
            }
        }
    }

    [RelayCommand]
    private async Task ToggleDiscrepancyAsync(Model_VolvoShipmentLine? line)
    {
        if (line == null)
        {
            return;
        }

        var xamlRoot = _windowService.GetXamlRoot();
        if (xamlRoot == null)
        {
            return;
        }

        if (line.HasDiscrepancy)
        {
            var confirmDialog = new ContentDialog
            {
                Title = "Remove Discrepancy",
                Content = "Remove the discrepancy for this line?",
                PrimaryButtonText = "Remove",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Primary,
                XamlRoot = xamlRoot,
            };

            var confirmResult = await confirmDialog.ShowAsync();
            if (confirmResult == ContentDialogResult.Primary)
            {
                line.HasDiscrepancy = false;
                await PersistCurrentShipmentAsync();
            }

            return;
        }

        var expectedSkidsBox = new NumberBox
        {
            Header = "Expected Skids",
            Minimum = 1,
            SpinButtonPlacementMode = NumberBoxSpinButtonPlacementMode.Hidden,
            Value = line.ExpectedSkidCount ?? 1,
        };

        var noteBox = new TextBox
        {
            Header = "Discrepancy Note",
            PlaceholderText = "Explain discrepancy",
            Text = line.DiscrepancyNote ?? string.Empty,
        };

        var panel = new StackPanel { Spacing = 12 };
        panel.Children.Add(expectedSkidsBox);
        panel.Children.Add(noteBox);

        var dialog = new ContentDialog
        {
            Title = "Report Discrepancy",
            Content = panel,
            PrimaryButtonText = "Save",
            CloseButtonText = "Cancel",
            DefaultButton = ContentDialogButton.Primary,
            XamlRoot = xamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return;
        }

        if (expectedSkidsBox.Value < 1)
        {
            await _errorHandler.HandleErrorAsync(
                "Expected skids must be greater than 0",
                Enum_ErrorSeverity.Low,
                null,
                true
            );
            return;
        }

        line.HasDiscrepancy = true;
        line.ExpectedSkidCount = expectedSkidsBox.Value;
        line.DiscrepancyNote = string.IsNullOrWhiteSpace(noteBox.Text) ? null : noteBox.Text.Trim();
        await PersistCurrentShipmentAsync();
    }

    [RelayCommand]
    private void StartNewEntry()
    {
        IsSuccessMessageVisible = false;
        SuccessMessage = string.Empty;
        HasPendingShipment = false;
        _currentShipmentId = null;
        ClearShipmentForm();
    }

    /// <summary>
    /// Moves all active Volvo shipment rows from the queue tables to the
    /// history archive tables after an explicit user confirmation.
    /// </summary>
    /// <param name="clearAllRows"></param>
    [RelayCommand(CanExecute = nameof(CanClearLabelData))]
    private async Task ClearLabelDataAsync(bool clearAllRows = false)
    {
        try
        {
            var xamlRoot = _windowService.GetXamlRoot();
            if (xamlRoot == null)
            {
                return;
            }

            var confirmDialog = new ContentDialog
            {
                Title = "Clear Label Data",
                Content =
                    "Are you sure you want to archive and clear the active Volvo label queue? All queued shipment rows will be moved to history. This action cannot be undone.",
                PrimaryButtonText = "Clear Label Data",
                CloseButtonText = "Cancel",
                DefaultButton = ContentDialogButton.Close,
                XamlRoot = xamlRoot,
            };

            MTM_Receiving_Application.Module_Core.Helpers.Helper_UI_ContentDialogTheme.ApplyTheme(
                confirmDialog,
                xamlRoot
            );

            var dialogResult = await confirmDialog.ShowAsync();
            if (dialogResult != ContentDialogResult.Primary)
            {
                StatusMessage = "Clear label data cancelled";
                SetReadyStatus();
                return;
            }

            IsBusy = true;
            StatusMessage = "Clearing label data...";

            var command = new ClearLabelDataCommand
            {
                ArchivedBy = Environment.UserName,
                ClearAllRows = clearAllRows,
            };
            var result = await _mediator.Send(command);

            if (result.IsSuccess)
            {
                if (result.Data > 0)
                {
                    SuccessMessage =
                        $"Label data cleared — {result.Data} record(s) moved to history";
                    IsSuccessMessageVisible = true;
                    StatusMessage = "Label data cleared";
                    HasPendingShipment = false;
                    _lastGeneratedShipmentFingerprint = string.Empty;
                    ClearShipmentForm();
                    await RefreshActiveQueueAvailabilityAsync();
                    await _logger.LogInfoAsync(
                        $"Clear label data completed: {result.Data} records archived by {Environment.UserName}"
                    );
                    SetReadyStatus();
                }
                else
                {
                    IsSuccessMessageVisible = false;
                    SuccessMessage = string.Empty;
                    StatusMessage = "No active label data found to clear";
                    HasActiveQueueRows = false;
                    await _logger.LogInfoAsync(
                        $"Clear label data requested by {Environment.UserName}, but no active queue rows were available to archive."
                    );
                    SetReadyStatus();
                }
            }
            else
            {
                await _errorHandler.HandleErrorAsync(
                    result.ErrorMessage ?? "Failed to clear label data",
                    Enum_ErrorSeverity.Medium,
                    null,
                    true
                );
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error clearing label data: {ex.Message}", ex);
            await _errorHandler.HandleErrorAsync(
                "Error clearing label data",
                Enum_ErrorSeverity.Medium,
                ex,
                true
            );
        }
        finally
        {
            IsBusy = false;
            RefreshCommandStates();
        }
    }

    #endregion

    #region Validation

    private bool ValidateShipment()
    {
        if (Parts.Count == 0)
        {
            _errorHandler
                .HandleErrorAsync(
                    "At least one part is required",
                    Enum_ErrorSeverity.Low,
                    null,
                    true
                )
                .ConfigureAwait(false);
            return false;
        }

        foreach (var part in Parts)
        {
            if (string.IsNullOrWhiteSpace(part.PartNumber))
            {
                _errorHandler
                    .HandleErrorAsync(
                        "All parts must have a part number selected",
                        Enum_ErrorSeverity.Low,
                        null,
                        true
                    )
                    .ConfigureAwait(false);
                return false;
            }

            if (part.ReceivedSkidCount <= 0)
            {
                _errorHandler
                    .HandleErrorAsync(
                        $"Part {part.PartNumber} must have at least 1 skid",
                        Enum_ErrorSeverity.Low,
                        null,
                        true
                    )
                    .ConfigureAwait(false);
                return false;
            }

            if (part.HasDiscrepancy && !part.ExpectedSkidCount.HasValue)
            {
                _errorHandler
                    .HandleErrorAsync(
                        $"Part {part.PartNumber} has discrepancy but no expected skid count",
                        Enum_ErrorSeverity.Low,
                        null,
                        true
                    )
                    .ConfigureAwait(false);
                return false;
            }
        }

        return true;
    }

    private void ValidateSaveEligibility()
    {
        CanSave =
            Parts.Count > 0
            && Parts.All(p => !string.IsNullOrWhiteSpace(p.PartNumber) && p.ReceivedSkidCount > 0);
        RefreshCommandStates();
    }

    private bool CanGenerateLabels()
    {
        return HasShipmentData() && !HasLabelsGeneratedForCurrentShipment();
    }

    private bool CanPreviewEmail()
    {
        return HasShipmentData();
    }

    private bool CanSaveAsPending()
    {
        return !IsBusy && Parts.Count > 0;
    }

    private bool CanCompleteShipment()
    {
        return !IsBusy && !IsAutoSaveInProgress && Parts.Count > 0;
    }

    private bool CanClearLabelData()
    {
        return !IsBusy && HasActiveQueueRows;
    }

    /// <summary>
    /// True when the saved-label control has something to print: the same availability Clear Label Data
    /// uses, so the two buttons can never disagree about whether the queue holds rows.
    /// </summary>
    public bool CanPrintSavedLabels => !IsBusy && HasActiveQueueRows;

    partial void OnHasActiveQueueRowsChanged(bool value) =>
        PrintSavedLabelsCommand.NotifyCanExecuteChanged();

    private bool HasShipmentData()
    {
        return !IsBusy
            && !IsAutoSaveInProgress
            && Parts.Count > 0
            && Parts.All(p => !string.IsNullOrWhiteSpace(p.PartNumber) && p.ReceivedSkidCount > 0);
    }

    private async Task<Model_Dao_Result> PersistCurrentShipmentAsync()
    {
        var currentSaveTask = PersistCurrentShipmentInternalAsync();
        _pendingAutoSaveTask = currentSaveTask;
        return await currentSaveTask;
    }

    private async Task<Model_Dao_Result> PersistCurrentShipmentInternalAsync()
    {
        await _autoSaveLock.WaitAsync();

        try
        {
            IsAutoSaveInProgress = true;

            if (Parts.Count == 0)
            {
                if (HasPendingShipment && _currentShipmentId.HasValue)
                {
                    var deleteResult = await _mediator.Send(
                        new DeletePendingShipmentCommand { ShipmentId = _currentShipmentId.Value }
                    );

                    if (!deleteResult.IsSuccess)
                    {
                        ShowStatus(
                            deleteResult.ErrorMessage
                                ?? "Auto-save failed while clearing the empty shipment.",
                            AppInfoBarSeverity.Warning
                        );
                        return deleteResult;
                    }
                }

                HasPendingShipment = false;
                HasActiveQueueRows = false;
                _currentShipmentId = null;
                return Model_Dao_Result_Factory.Success();
            }

            var saveCommand = new SavePendingShipmentCommand
            {
                ShipmentId = _currentShipmentId,
                ShipmentDate = ShipmentDate ?? DateTimeOffset.Now,
                ShipmentNumber = ShipmentNumber,
                Notes = Notes ?? string.Empty,
                Parts = Parts
                    .Select(line => new ShipmentLineDto
                    {
                        PartNumber = line.PartNumber,
                        Location = line.Location,
                        QuantityPerSkid = line.QuantityPerSkid,
                        ReceivedSkidCount = line.ReceivedSkidCount,
                        PoStatus = VolvoLinePoStatus.NormalizeStorageValue(line.PoStatus),
                        ExpectedSkidCount = line.ExpectedSkidCount.HasValue
                            ? Convert.ToInt32(line.ExpectedSkidCount.Value)
                            : null,
                        HasDiscrepancy = line.HasDiscrepancy,
                        DiscrepancyNote = line.DiscrepancyNote ?? string.Empty,
                    })
                    .ToList(),
            };

            var saveResult = await _mediator.Send(saveCommand);
            if (!saveResult.IsSuccess)
            {
                ShowStatus(
                    saveResult.ErrorMessage
                        ?? "Auto-save failed. Your changes are still shown and will be retried on the next action.",
                    AppInfoBarSeverity.Warning
                );
                return saveResult;
            }

            _currentShipmentId = saveResult.Data;
            HasPendingShipment = true;
            HasActiveQueueRows = true;

            var syncResult = await SyncGeneratedLabelDataAsync(_currentShipmentId);
            if (!syncResult.IsSuccess)
            {
                ShowStatus(
                    syncResult.ErrorMessage
                        ?? "Auto-save succeeded but generated label data could not be refreshed.",
                    AppInfoBarSeverity.Warning
                );
                return Model_Dao_Result_Factory.Failure(
                    syncResult.ErrorMessage
                        ?? "Generated label data refresh failed after auto-save."
                );
            }

            StatusMessage = "Changes saved";
            return Model_Dao_Result_Factory.Success();
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync($"Error during Volvo auto-save: {ex.Message}", ex);
            ShowStatus(
                "Auto-save failed. Your changes are still shown and will be retried on the next action.",
                AppInfoBarSeverity.Warning
            );
            return Model_Dao_Result_Factory.Failure("Volvo auto-save failed", ex);
        }
        finally
        {
            IsAutoSaveInProgress = false;
            RefreshCommandStates();
            _autoSaveLock.Release();
        }
    }

    private bool HasLabelsGeneratedForCurrentShipment()
    {
        if (string.IsNullOrWhiteSpace(_lastGeneratedShipmentFingerprint))
        {
            return false;
        }

        return string.Equals(
            _lastGeneratedShipmentFingerprint,
            BuildCurrentGenerationFingerprint(_currentShipmentId),
            StringComparison.Ordinal
        );
    }

    private string BuildCurrentGenerationFingerprint(int? shipmentId)
    {
        var normalizedNotes = string.IsNullOrWhiteSpace(Notes) ? string.Empty : Notes.Trim();
        var orderedLines = Parts
            .OrderBy(part => part.PartNumber, StringComparer.OrdinalIgnoreCase)
            .ThenBy(part => part.Location, StringComparer.OrdinalIgnoreCase)
            .Select(part =>
                string.Join(
                    "|",
                    part.PartNumber?.Trim() ?? string.Empty,
                    part.Location?.Trim() ?? string.Empty,
                    part.QuantityPerSkid,
                    part.ReceivedSkidCount,
                    part.CalculatedPieceCount,
                    part.HasDiscrepancy,
                    part.ExpectedSkidCount?.ToString() ?? string.Empty,
                    part.DiscrepancyNote?.Trim() ?? string.Empty
                )
            );

        return string.Join(
            "||",
            shipmentId?.ToString() ?? string.Empty,
            ShipmentDate?.Date.ToString("yyyy-MM-dd") ?? string.Empty,
            ShipmentNumber,
            normalizedNotes,
            string.Join("||", orderedLines)
        );
    }

    private async Task RefreshActiveQueueAvailabilityAsync()
    {
        try
        {
            var activeQueueResult = await _mediator.Send(
                new GetShipmentHistoryQuery
                {
                    StartDate = new DateTimeOffset(new DateTime(2000, 1, 1)),
                    EndDate = new DateTimeOffset(new DateTime(2100, 12, 31)),
                    StatusFilter = VolvoShipmentStatus.AllDisplayName,
                }
            );

            HasActiveQueueRows =
                activeQueueResult.IsSuccess && activeQueueResult.Data is { Count: > 0 };
        }
        catch (Exception ex)
        {
            HasActiveQueueRows = false;
            await _logger.LogErrorAsync(
                $"Error checking Volvo active queue availability: {ex.Message}",
                ex
            );
        }
    }

    private void RefreshCommandStates()
    {
        AddPartCommand.NotifyCanExecuteChanged();
        GenerateLabelsCommand.NotifyCanExecuteChanged();
        PreviewEmailCommand.NotifyCanExecuteChanged();
        ViewLabelDataCommand.NotifyCanExecuteChanged();
        SaveAsPendingCommand.NotifyCanExecuteChanged();
        CompleteShipmentCommand.NotifyCanExecuteChanged();
        ClearLabelDataCommand.NotifyCanExecuteChanged();
        PrintSavedLabelsCommand.NotifyCanExecuteChanged();
    }

    private void SetReadyStatus()
    {
        StatusMessage = "Ready";

        if (StatusSeverity == AppInfoBarSeverity.Informational)
        {
            IsStatusOpen = false;
        }
    }

    private async Task EnrichPartDescriptionsFromInforVisualAsync(
        IEnumerable<Model_VolvoShipmentLine> lines
    )
    {
        var partNumbers = lines
            .Select(line => line.PartNumber?.Trim())
            .Where(partNumber => string.IsNullOrWhiteSpace(partNumber) is false)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .ToList();

        if (partNumbers.Count == 0)
        {
            return;
        }

        var descriptionsByPartNumber = new Dictionary<string, string>(
            StringComparer.OrdinalIgnoreCase
        );

        foreach (var partNumber in partNumbers)
        {
            var description = await ResolvePartDescriptionAsync(partNumber, string.Empty);
            if (string.IsNullOrWhiteSpace(description))
            {
                continue;
            }

            descriptionsByPartNumber[partNumber] = description;
        }

        foreach (var line in lines)
        {
            if (
                string.IsNullOrWhiteSpace(line.PartNumber)
                || !descriptionsByPartNumber.TryGetValue(line.PartNumber, out var description)
            )
            {
                continue;
            }

            line.PartDescription = description;
        }
    }

    private async Task<string> ResolvePartDescriptionAsync(
        string? partNumber,
        string? fallbackDescription
    )
    {
        if (string.IsNullOrWhiteSpace(partNumber))
        {
            return fallbackDescription?.Trim() ?? string.Empty;
        }

        try
        {
            var partResult = await _inforVisualService.GetPartByIDAsync(partNumber.Trim());
            if (
                partResult.IsSuccess
                && partResult.Data is not null
                && string.IsNullOrWhiteSpace(partResult.Data.Description) is false
            )
            {
                return partResult.Data.Description.Trim();
            }
        }
        catch (Exception ex)
        {
            await _logger.LogErrorAsync(
                $"Error resolving Infor Visual description for part {partNumber}: {ex.Message}",
                ex
            );
        }

        return fallbackDescription?.Trim() ?? string.Empty;
    }

    private async Task<Model_Dao_Result<int>> SyncGeneratedLabelDataAsync(int? shipmentId)
    {
        if (!shipmentId.HasValue || shipmentId.Value <= 0)
        {
            return Model_Dao_Result_Factory.Success<int>(0);
        }

        return await _mediator.Send(
            new SyncVolvoGeneratedLabelDataCommand { ShipmentId = shipmentId.Value }
        );
    }

    public async Task<string> ResolvePartLocationAsync(string partNumber)
    {
        if (string.IsNullOrWhiteSpace(partNumber))
        {
            return string.Empty;
        }

        if (UseMockLocationList)
        {
            return ResolveMockLocation(partNumber);
        }

        var partResult = await _inforVisualService.GetPartByIDAsync(partNumber.Trim());
        if (!partResult.IsSuccess || partResult.Data is null)
        {
            return string.Empty;
        }

        return partResult.Data.DefaultLocationId?.Trim() ?? string.Empty;
    }

    private string ResolveMockLocation(string partNumber)
    {
        if (PresetLocations.Count == 0)
        {
            return string.Empty;
        }

        var index =
            Math.Abs(StringComparer.OrdinalIgnoreCase.GetHashCode(partNumber))
            % PresetLocations.Count;
        return PresetLocations[index];
    }

    #endregion

    #region Event Handlers

    partial void OnPartsChanged(ObservableCollection<Model_VolvoShipmentLine> value)
    {
        AttachPartsCollectionHandlers(value);
        _lastGeneratedShipmentFingerprint = string.Empty;
        OnPropertyChanged(nameof(HasAnyParts));
        ValidateSaveEligibility();
        RefreshCommandStates();
    }

    partial void OnShipmentDateChanged(DateTimeOffset? value)
    {
        _lastGeneratedShipmentFingerprint = string.Empty;
        RefreshCommandStates();
    }

    partial void OnShipmentNumberChanged(int value)
    {
        _lastGeneratedShipmentFingerprint = string.Empty;
        RefreshCommandStates();
    }

    partial void OnNotesChanged(string value)
    {
        _lastGeneratedShipmentFingerprint = string.Empty;
        RefreshCommandStates();
    }

    partial void OnPartsChanging(
        ObservableCollection<Model_VolvoShipmentLine> oldValue,        ObservableCollection<Model_VolvoShipmentLine> newValue
    )
    {
        DetachPartsCollectionHandlers(oldValue);
    }

    partial void OnSelectedPartToAddChanged(Model_VolvoPart? value)
    {
        AddPartCommand.NotifyCanExecuteChanged();
    }

    partial void OnSelectedPartChanged(Model_VolvoShipmentLine? value)
    {
        OnPropertyChanged(nameof(HasSelectedPart));
    }

    partial void OnReceivedSkidsToAddChanged(string value)
    {
        AddPartCommand.NotifyCanExecuteChanged();
    }

    #endregion

    #region Helper Methods

    /// <summary>
    /// Clears all shipment form fields and resets to default state
    /// Extracted to avoid code duplication
    /// </summary>
    private void ClearShipmentForm()
    {
        _lastGeneratedShipmentFingerprint = string.Empty;
        ReplaceParts(Array.Empty<Model_VolvoShipmentLine>());
        Notes = string.Empty;
        ShipmentNumber = 1;
        _currentShipmentId = null;
        SelectedPartToAdd = null;
        ReceivedSkidsToAdd = string.Empty;
        PartSearchText = string.Empty;
        ReplaceSuggestedParts(Array.Empty<Model_VolvoPart>(), clearSelection: true);
        RefreshCommandStates();
    }

    private void ReplaceParts(IEnumerable<Model_VolvoShipmentLine> lines)
    {
        var selectedPartNumber = SelectedPart?.PartNumber;
        var expandStatesByPartNumber = Parts.ToDictionary(
            part => part.PartNumber,
            part => part.IsExpanded,
            StringComparer.OrdinalIgnoreCase
        );

        var newLines = lines.ToList();
        foreach (var line in newLines)
        {
            if (expandStatesByPartNumber.TryGetValue(line.PartNumber, out var isExpanded))
            {
                line.IsExpanded = isExpanded;
            }
        }

        Parts = new ObservableCollection<Model_VolvoShipmentLine>(newLines);
        ApplyCachedQuantitiesToLines();
        SelectedPart = string.IsNullOrWhiteSpace(selectedPartNumber)
            ? null
            : Parts.FirstOrDefault(part =>
                part.PartNumber.Equals(selectedPartNumber, StringComparison.OrdinalIgnoreCase)
            );
    }

    private void ReplaceSuggestedParts(
        IEnumerable<Model_VolvoPart> parts,
        string? preferredPartNumber = null,
        bool clearSelection = false
    )
    {
        var selectedPartNumber = clearSelection ? null : preferredPartNumber;
        SuggestedParts = new ObservableCollection<Model_VolvoPart>(parts);
        SelectedPartToAdd = string.IsNullOrWhiteSpace(selectedPartNumber)
            ? null
            : SuggestedParts.FirstOrDefault(part =>
                part.PartNumber.Equals(selectedPartNumber, StringComparison.OrdinalIgnoreCase)
            );
    }

    private void AttachPartsCollectionHandlers(ObservableCollection<Model_VolvoShipmentLine>? parts)
    {
        if (parts == null)
        {
            return;
        }

        parts.CollectionChanged -= OnPartsCollectionChanged;
        parts.CollectionChanged += OnPartsCollectionChanged;

        foreach (var line in parts)
        {
            AttachShipmentLineHandlers(line);
        }
    }

    private void DetachPartsCollectionHandlers(ObservableCollection<Model_VolvoShipmentLine>? parts)
    {
        if (parts == null)
        {
            return;
        }

        parts.CollectionChanged -= OnPartsCollectionChanged;

        foreach (var line in parts)
        {
            DetachShipmentLineHandlers(line);
        }
    }

    private void OnPartsCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        if (e.OldItems != null)
        {
            foreach (var oldItem in e.OldItems.OfType<Model_VolvoShipmentLine>())
            {
                DetachShipmentLineHandlers(oldItem);
            }
        }

        if (e.NewItems != null)
        {
            foreach (var newItem in e.NewItems.OfType<Model_VolvoShipmentLine>())
            {
                AttachShipmentLineHandlers(newItem);
            }
        }

        _lastGeneratedShipmentFingerprint = string.Empty;
        OnPropertyChanged(nameof(HasAnyParts));
        ValidateSaveEligibility();
        RefreshCommandStates();
    }

    private void AttachShipmentLineHandlers(Model_VolvoShipmentLine line)
    {
        if (line is INotifyPropertyChanged notifyPropertyChanged)
        {
            notifyPropertyChanged.PropertyChanged -= OnShipmentLinePropertyChanged;
            notifyPropertyChanged.PropertyChanged += OnShipmentLinePropertyChanged;
        }
    }

    private void DetachShipmentLineHandlers(Model_VolvoShipmentLine line)
    {
        if (line is INotifyPropertyChanged notifyPropertyChanged)
        {
            notifyPropertyChanged.PropertyChanged -= OnShipmentLinePropertyChanged;
        }
    }

    private void OnShipmentLinePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _lastGeneratedShipmentFingerprint = string.Empty;
        ValidateSaveEligibility();
        RefreshCommandStates();
    }

    #endregion
}

