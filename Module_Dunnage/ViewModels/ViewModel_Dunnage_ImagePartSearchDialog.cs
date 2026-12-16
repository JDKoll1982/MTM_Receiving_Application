using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Enums;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.Settings;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// ViewModel for the image-backed Dunnage part search dialog.
/// </summary>
public partial class ViewModel_Dunnage_ImagePartSearchDialog : ViewModel_Shared_Base
{
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_DunnageWorkflow _workflowService;
    private readonly IService_DunnageSettings _dunnageSettings;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_SearchTokenService? _searchTokenService;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    private const int MaxUdcSlots = 10;
    private const int DefaultGridPageSize = 8;
    private int _gridPageSize = DefaultGridPageSize;
    private List<Model_DunnagePart> _allParts = new();
    private List<Model_DunnagePart> _filteredParts = new();
    private Dictionary<string, Model_InventoriedDunnage> _inventoryDetailsByPartId =
        new(StringComparer.OrdinalIgnoreCase);
    private bool _isRestoringShowPartsPreference;
    private bool _persistedShowPartsWithoutImages;

    public ViewModel_Dunnage_ImagePartSearchDialog(
        IService_MySQL_Dunnage dunnageService,
        IService_DunnageWorkflow workflowService,
        IService_DunnageSettings dunnageSettings,
        IService_UserSessionManager sessionManager,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SearchTokenService? searchTokenService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _dunnageService = dunnageService;
        _workflowService = workflowService;
        _dunnageSettings = dunnageSettings;
        _sessionManager = sessionManager;
        _searchTokenService = searchTokenService;
        Activate();

        _ = LoadShowPartsPreferenceAsync();

        if (_workflowService.CurrentStep == Enum_DunnageWorkflowStep.ImagePartSearch)
        {
            RefreshForCurrentEntry();
        }
    }

    [ObservableProperty]
    public partial string FilterText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_DunnagePart> DisplayedParts { get; set; } = new();

    [ObservableProperty]
    public partial string EmptyStateMessage { get; set; } = "Loading parts with images...";

    [ObservableProperty]
    public partial bool ShowPartsWithoutImages { get; set; }

    [ObservableProperty]
    public partial int CurrentPage { get; set; } = 1;

    [ObservableProperty]
    public partial int SelectedPageIndex { get; set; }

    [ObservableProperty]
    public partial int TotalPages { get; set; } = 1;

    public bool HasNoResults => DisplayedParts.Count == 0;

    public string Heading => "Search Non-Inventoried Parts by Image";

    /// <summary>Listens for workflow step changes while the hosting page is loaded.</summary>
    public void Activate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
        _workflowService.StepChanged += OnWorkflowStepChanged;
    }

    /// <summary>Stops listening when the hosting page unloads.</summary>
    public void Deactivate()
    {
        _workflowService.StepChanged -= OnWorkflowStepChanged;
    }

    private void OnWorkflowStepChanged(object? sender, EventArgs e)
    {
        if (_workflowService.CurrentStep != Enum_DunnageWorkflowStep.ImagePartSearch)
        {
            return;
        }

        RefreshForCurrentEntry();
    }

    private void RefreshForCurrentEntry()
    {
        FilterText = string.Empty;
        _ = LoadPartsCommand.ExecuteAsync(null);
    }

    [RelayCommand]
    private async Task LoadPartsAsync()
    {
        if (IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;
            EmptyStateMessage = ShowPartsWithoutImages
                ? "Loading non-inventoried parts..."
                : "Loading parts with images...";

            var result = await _dunnageService.GetAllPartsAsync();
            if (!result.IsSuccess || result.Data is null)
            {
                DisplayedParts = new ObservableCollection<Model_DunnagePart>();
                EmptyStateMessage = result.ErrorMessage ?? "Failed to load non-inventoried parts.";
                OnPropertyChanged(nameof(HasNoResults));
                return;
            }

            _allParts = result.Data.OrderBy(static part => part.PartId).ToList();

            await LoadInventoryDetailsAsync();

            ApplyFilter();
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(LoadPartsAsync),
                nameof(ViewModel_Dunnage_ImagePartSearchDialog)
            );
            DisplayedParts = new ObservableCollection<Model_DunnagePart>();
            EmptyStateMessage = "Failed to load non-inventoried parts.";
            OnPropertyChanged(nameof(HasNoResults));
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SelectPartAsync(Model_DunnagePart? part)
    {
        if (part is null || IsBusy)
        {
            return;
        }

        try
        {
            IsBusy = true;

            var session = _workflowService.CurrentSession;
            session.SelectedPart = part;
            session.SelectedTypeId = part.TypeId;
            session.SelectedTypeName = part.DunnageTypeName;
            session.IsPartSelectionFromImageSearch = true;

            var typeResult = await _dunnageService.GetTypeByIdAsync(part.TypeId);
            if (typeResult.IsSuccess && typeResult.Data is not null)
            {
                session.SelectedType = typeResult.Data;
            }
            else
            {
                session.SelectedType = new Model_DunnageType
                {
                    Id = part.TypeId,
                    TypeName = part.DunnageTypeName,
                    ImagePath = part.DunnageTypeImagePath,
                };
            }

            _logger.LogInfo(
                $"ImagePartSearch: Selected part {part.PartId} and navigating to PartSelection",
                "Dunnage"
            );

            _workflowService.GoToStep(Enum_DunnageWorkflowStep.PartSelection);
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(SelectPartAsync),
                nameof(ViewModel_Dunnage_ImagePartSearchDialog)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    partial void OnFilterTextChanged(string value)
    {
        ApplyFilter();
    }

    public async Task HandleShowPartsWithoutImagesChangedAsync(bool isChecked)
    {
        if (_isRestoringShowPartsPreference)
        {
            return;
        }

        if (ShowPartsWithoutImages != isChecked)
        {
            _isRestoringShowPartsPreference = true;
            ShowPartsWithoutImages = isChecked;
            _isRestoringShowPartsPreference = false;
            ApplyFilter();
        }

        if (isChecked == _persistedShowPartsWithoutImages)
        {
            return;
        }

        await PersistShowPartsPreferenceAsync(isChecked);
    }

    private async Task LoadShowPartsPreferenceAsync()
    {
        _isRestoringShowPartsPreference = true;

        try
        {
            var savedPreference = await _dunnageSettings.GetBoolAsync(
                DunnageSettingsKeys.UserPreferences.ShowPartsWithoutImages,
                GetCurrentUserId()
            );

            _persistedShowPartsWithoutImages = savedPreference;
            ShowPartsWithoutImages = savedPreference;
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"ImagePartSearch: Failed to load 'show parts without images' preference. Falling back to images only. Error: {ex.Message}",
                "ImagePartSearch"
            );

            _persistedShowPartsWithoutImages = false;
            ShowPartsWithoutImages = false;
        }
        finally
        {
            _isRestoringShowPartsPreference = false;
            ApplyFilter();
        }
    }

    private async Task PersistShowPartsPreferenceAsync(bool isChecked)
    {
        try
        {
            await _dunnageSettings.SaveStringAsync(
                DunnageSettingsKeys.UserPreferences.ShowPartsWithoutImages,
                isChecked ? "true" : "false",
                GetCurrentUserId()
            );

            _persistedShowPartsWithoutImages = isChecked;

            _logger.LogInfo(
                $"ImagePartSearch: 'Show parts without images' saved as {isChecked}",
                "ImagePartSearch"
            );
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"ImagePartSearch: Failed to save 'show parts without images' preference. Error: {ex.Message}",
                "ImagePartSearch"
            );

            _isRestoringShowPartsPreference = true;
            ShowPartsWithoutImages = _persistedShowPartsWithoutImages;
            _isRestoringShowPartsPreference = false;
            ApplyFilter();
        }
    }

    private int? GetCurrentUserId()
    {
        int? employeeNumber = _sessionManager.CurrentSession?.User?.EmployeeNumber;
        return employeeNumber.HasValue && employeeNumber.Value > 0 ? employeeNumber : null;
    }

    /// <summary>
    /// Loads the inventory type and additional notes per part so the filter can match them.
    /// A failure here only narrows what the filter can find, so it never blocks the dialog.
    /// </summary>
    private async Task LoadInventoryDetailsAsync()
    {
        _inventoryDetailsByPartId = new Dictionary<string, Model_InventoriedDunnage>(
            StringComparer.OrdinalIgnoreCase
        );

        try
        {
            var result = await _dunnageService.GetAllInventoriedPartsAsync();
            if (result?.IsSuccess != true || result.Data is null)
            {
                return;
            }

            foreach (
                var details in result.Data.Where(details =>
                    string.IsNullOrWhiteSpace(details.PartId) is false
                )
            )
            {
                _inventoryDetailsByPartId[details.PartId] = details;
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(
                $"ImagePartSearch: Failed to load inventory details for filtering. Error: {ex.Message}",
                "ImagePartSearch"
            );
        }
    }

    /// <summary>
    /// Reports how many cards the responsive grid can show, so a page always holds exactly one
    /// grid's worth of parts. The first visible card is kept in view across the change.
    /// </summary>
    public void SetGridPageSize(int pageSize)
    {
        var normalizedPageSize = Math.Max(1, pageSize);
        if (normalizedPageSize == _gridPageSize)
        {
            return;
        }

        var firstVisibleIndex = (CurrentPage - 1) * _gridPageSize;
        _gridPageSize = normalizedPageSize;
        RecalculatePages(firstVisibleIndex);
    }

    public void GoToPageIndex(int pageIndex)
    {
        var targetPage = pageIndex + 1;
        if (targetPage >= 1 && targetPage <= TotalPages && targetPage != CurrentPage)
        {
            CurrentPage = targetPage;
            SelectedPageIndex = CurrentPage - 1;
            UpdateDisplayedPage();
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<Model_DunnagePart> filteredParts = _allParts;

        if (ShowPartsWithoutImages is false)
        {
            filteredParts = filteredParts.Where(static part =>
                string.IsNullOrWhiteSpace(part.ImagePath) is false
            );
        }

        var filterTokens = Helper_SearchTokens.Split(FilterText, SearchTokenDelimiter);
        if (filterTokens.Length > 0)
        {
            filteredParts = filteredParts.Where(part =>
                filterTokens.All(token => MatchesFilter(part, token))
            );
        }

        _filteredParts = filteredParts.ToList();
        RecalculatePages(0);
    }

    private void RecalculatePages(int firstVisibleIndex)
    {
        TotalPages = Math.Max(1, (int)Math.Ceiling(_filteredParts.Count / (double)_gridPageSize));
        CurrentPage = Math.Clamp((firstVisibleIndex / _gridPageSize) + 1, 1, TotalPages);
        SelectedPageIndex = CurrentPage - 1;
        UpdateDisplayedPage();
    }

    private void UpdateDisplayedPage()
    {
        var pageItems = _filteredParts
            .Skip((CurrentPage - 1) * _gridPageSize)
            .Take(_gridPageSize)
            .ToList();

        DisplayedParts = new ObservableCollection<Model_DunnagePart>(pageItems);
        EmptyStateMessage = BuildEmptyStateMessage();
        OnPropertyChanged(nameof(HasNoResults));
    }

    /// <summary>
    /// Matches the filter against every searchable part value: part ID, type, home location,
    /// saved quantity type, the ten user defined variables, and the stored inventory type and
    /// additional notes.
    /// </summary>
    private bool MatchesFilter(Model_DunnagePart part, string filter)
    {
        if (
            ContainsText(part.PartId, filter)
            || ContainsText(part.DunnageTypeName, filter)
            || ContainsText(part.HomeLocation, filter)
            || ContainsText(part.QuantityType, filter)
        )
        {
            return true;
        }

        for (var slot = 1; slot <= MaxUdcSlots; slot++)
        {
            if (ContainsText(part.GetUdcValue(slot), filter))
            {
                return true;
            }
        }

        if (_inventoryDetailsByPartId.TryGetValue(part.PartId, out var details) is false)
        {
            return false;
        }

        return ContainsText(details.InventoryMethod, filter) || ContainsText(details.Notes, filter);
    }

    private static bool ContainsText(string? value, string filter) =>
        string.IsNullOrWhiteSpace(value) is false
        && value.Contains(filter, StringComparison.OrdinalIgnoreCase);

    private string BuildEmptyStateMessage()
    {
        if (_allParts.Count == 0)
        {
            return ShowPartsWithoutImages
                ? "No non-inventoried parts found."
                : "No non-inventoried parts currently have image paths configured.";
        }

        return "No non-inventoried parts matched the current filter.";
    }
}
