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
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Settings.Dunnage.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Dunnage.ViewModels;

public partial class ViewModel_Settings_Dunnage_WaitlistNames : ViewModel_Shared_Base
{
    private readonly IService_MySQL_Dunnage _dunnageService;
    private readonly IService_SearchTokenService? _searchTokenService;
    private readonly HashSet<string> _hiddenCategories = new(StringComparer.OrdinalIgnoreCase);
    private string? _categoryFilter;

    private char SearchTokenDelimiter =>
        _searchTokenService?.Delimiter ?? Helper_SearchTokens.DefaultDelimiter;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilteredEmpty))]
    [NotifyPropertyChangedFor(nameof(EmptyStateText))]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial bool WaitlistItemsOnly { get; set; }

    [ObservableProperty]
    public partial Model_Settings_Dunnage_WaitlistNameRow? ContextRow { get; set; }

    partial void OnWaitlistItemsOnlyChanged(bool value) => ApplyFilter();

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilteredEmpty))]
    [NotifyPropertyChangedFor(nameof(EmptyStateText))]
    [NotifyPropertyChangedFor(nameof(TotalCountText))]
    public partial ObservableCollection<Model_Settings_Dunnage_WaitlistNameRow> Rows
    {
        get;
        set;
    } = [];

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsFilteredEmpty))]
    [NotifyPropertyChangedFor(nameof(EmptyStateText))]
    public partial ObservableCollection<Model_Settings_Dunnage_WaitlistNameRow> FilteredRows
    {
        get;
        set;
    } = [];

    public bool IsFilteredEmpty => FilteredRows.Count == 0;

    public bool HasCategoryFilters =>
        string.IsNullOrWhiteSpace(_categoryFilter) is false || _hiddenCategories.Count > 0;

    public bool HasActiveFilters =>
        HasCategoryFilters || WaitlistItemsOnly || string.IsNullOrWhiteSpace(SearchText) is false;

    public string ActiveFilterSummary
    {
        get
        {
            var parts = new List<string>();
            if (string.IsNullOrWhiteSpace(_categoryFilter) is false)
            {
                parts.Add($"Category: {_categoryFilter}");
            }

            if (_hiddenCategories.Count > 0)
            {
                parts.Add(
                    $"Hidden: {string.Join(", ", _hiddenCategories.OrderBy(name => name, StringComparer.OrdinalIgnoreCase))}"
                );
            }

            if (WaitlistItemsOnly)
            {
                parts.Add("Waitlist items only");
            }

            if (string.IsNullOrWhiteSpace(SearchText) is false)
            {
                parts.Add($"Search: \"{SearchText}\"");
            }

            return string.Join(" · ", parts);
        }
    }

    public string EmptyStateText =>
        Rows.Count == 0
            ? "No dunnage parts are available yet."
            : HasCategoryFilters || WaitlistItemsOnly
                ? "No dunnage parts match the current filters."
                : "No dunnage parts match your search.";

    public string TotalCountText =>
        HasActiveFilters ? $"{FilteredRows.Count} of {Rows.Count} part(s)" : $"{Rows.Count} part(s)";

    public ViewModel_Settings_Dunnage_WaitlistNames(
        IService_MySQL_Dunnage dunnageService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService,
        IService_SearchTokenService? searchTokenService = null
    )
        : base(errorHandler, logger, notificationService)
    {
        _dunnageService =
            dunnageService ?? throw new ArgumentNullException(nameof(dunnageService));
        _searchTokenService = searchTokenService;
        Title = "Waitlist Names";
        _ = LoadAsync();
    }

    partial void OnSearchTextChanged(string value) => ApplyFilter();

    [RelayCommand]
    private void CheckCategory(Model_Settings_Dunnage_WaitlistNameRow? row)
    {
        if (ResolveContextRow(row) is not { } target)
        {
            return;
        }

        var changed = 0;
        foreach (var item in Rows.Where(item => SameCategory(item.Category, target.Category)))
        {
            if (item.WaitlistItem is false)
            {
                item.WaitlistItem = true;
                changed++;
            }
        }

        ApplyFilter();
        ShowStatus(
            changed == 0
                ? $"All parts in {target.Category} are already checked."
                : $"Checked {changed} part(s) in {target.Category}.",
            InfoBarSeverity.Informational
        );
    }

    [RelayCommand]
    private void UncheckCategory(Model_Settings_Dunnage_WaitlistNameRow? row)
    {
        if (ResolveContextRow(row) is not { } target)
        {
            return;
        }

        var changed = 0;
        foreach (var item in Rows.Where(item => SameCategory(item.Category, target.Category)))
        {
            if (item.WaitlistItem)
            {
                item.WaitlistItem = false;
                changed++;
            }
        }

        ApplyFilter();
        ShowStatus(
            changed == 0
                ? $"No parts in {target.Category} are checked."
                : $"Unchecked {changed} part(s) in {target.Category}.",
            InfoBarSeverity.Informational
        );
    }

    [RelayCommand]
    private void ShowOnlyCategory(Model_Settings_Dunnage_WaitlistNameRow? row)
    {
        if (ResolveContextRow(row) is not { } target)
        {
            return;
        }

        _categoryFilter = target.Category;
        _hiddenCategories.Remove(target.Category);
        SearchText = string.Empty;
        ApplyFilter();
        ShowStatus($"Showing only {target.Category}.", InfoBarSeverity.Informational);
    }

    [RelayCommand]
    private void HideCategory(Model_Settings_Dunnage_WaitlistNameRow? row)
    {
        if (ResolveContextRow(row) is not { } target)
        {
            return;
        }

        if (
            string.IsNullOrWhiteSpace(_categoryFilter) is false
            && SameCategory(_categoryFilter, target.Category)
        )
        {
            _categoryFilter = null;
        }

        _hiddenCategories.Add(target.Category);
        ApplyFilter();
        ShowStatus(
            $"Hidden {target.Category}. Use Clear filters to show it again.",
            InfoBarSeverity.Informational
        );
    }

    [RelayCommand]
    private void ShowAllCategories()
    {
        _categoryFilter = null;
        _hiddenCategories.Clear();
        ApplyFilter();
        ShowStatus("Showing all categories.", InfoBarSeverity.Informational);
    }

    [RelayCommand]
    private void CheckAllVisible()
    {
        var changed = 0;
        foreach (var row in FilteredRows)
        {
            if (row.WaitlistItem is false)
            {
                row.WaitlistItem = true;
                changed++;
            }
        }

        ApplyFilter();
        ShowStatus(
            changed == 0
                ? "All visible parts are already checked."
                : $"Checked {changed} visible part(s).",
            InfoBarSeverity.Informational
        );
    }

    [RelayCommand]
    private void UncheckAllVisible()
    {
        var changed = 0;
        foreach (var row in FilteredRows)
        {
            if (row.WaitlistItem)
            {
                row.WaitlistItem = false;
                changed++;
            }
        }

        ApplyFilter();
        ShowStatus(
            changed == 0
                ? "No visible parts are checked."
                : $"Unchecked {changed} visible part(s).",
            InfoBarSeverity.Informational
        );
    }

    [RelayCommand]
    private void ClearFilters()
    {
        _categoryFilter = null;
        _hiddenCategories.Clear();
        WaitlistItemsOnly = false;
        SearchText = string.Empty;
        ApplyFilter();
        ShowStatus("Filters cleared.", InfoBarSeverity.Informational);
    }

    private Model_Settings_Dunnage_WaitlistNameRow? ResolveContextRow(
        Model_Settings_Dunnage_WaitlistNameRow? row
    ) => row ?? ContextRow;

    private static bool SameCategory(string left, string right) =>
        string.Equals(left, right, StringComparison.OrdinalIgnoreCase);

    [RelayCommand]
    public async Task LoadAsync()
    {
        if (IsBusy)
        {
            return;
        }

        IsBusy = true;
        try
        {
            await ReloadAsync();
        }
        finally
        {
            IsBusy = false;
        }
    }

    [RelayCommand]
    private async Task SaveAsync()
    {
        if (IsBusy)
        {
            return;
        }

        var changes = Rows.Where(row => row.IsDirty).ToList();
        if (changes.Count == 0)
        {
            ShowStatus("No changes to save.", InfoBarSeverity.Informational);
            return;
        }

        IsBusy = true;
        try
        {
            var payload = changes
                .Select(row => new Model_DunnagePart
                {
                    Id = row.Id,
                    PartId = row.PartId,
                    DunnageTypeName = row.Category,
                    WaitlistItem = row.WaitlistItem,
                    WaitlistName = row.WaitlistItem ? row.WaitlistName.Trim() : string.Empty,
                })
                .ToList();

            var result = await _dunnageService.SaveWaitlistNamesAsync(payload);
            if (!result.IsSuccess)
            {
                ShowStatus(
                    result.ErrorMessage ?? "Failed to save waitlist names.",
                    InfoBarSeverity.Error
                );
                return;
            }

            await ReloadAsync();
            ShowStatus(
                $"{changes.Count} waitlist name change(s) saved.",
                InfoBarSeverity.Success
            );
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to save waitlist names",
                Enum_ErrorSeverity.Medium,
                ex
            );
        }
        finally
        {
            IsBusy = false;
        }
    }

    private async Task ReloadAsync()
    {
        try
        {
            var result = await _dunnageService.GetAllPartsAsync();
            if (!result.IsSuccess)
            {
                await _errorHandler.HandleDaoErrorAsync(result, "Load waitlist names");
                return;
            }

            var parts = (result.Data ?? [])
                .OrderBy(part => part.DunnageTypeName, StringComparer.OrdinalIgnoreCase)
                .ThenBy(part => part.PartId, StringComparer.OrdinalIgnoreCase);

            Rows = new ObservableCollection<Model_Settings_Dunnage_WaitlistNameRow>(
                parts.Select(part =>
                {
                    var waitlistName = part.WaitlistName?.Trim() ?? string.Empty;
                    return new Model_Settings_Dunnage_WaitlistNameRow
                    {
                        Id = part.Id,
                        Category = part.DunnageTypeName ?? string.Empty,
                        PartId = part.PartId,
                        WaitlistItem = part.WaitlistItem,
                        WaitlistName = waitlistName,
                        OriginalWaitlistItem = part.WaitlistItem,
                        OriginalWaitlistName = waitlistName,
                    };
                })
            );
            ApplyFilter();
        }
        catch (Exception ex)
        {
            await _errorHandler.HandleErrorAsync(
                "Failed to load waitlist names",
                Enum_ErrorSeverity.Medium,
                ex
            );
        }
    }

    private void ApplyFilter()
    {
        IEnumerable<Model_Settings_Dunnage_WaitlistNameRow> matching = Rows;

        if (string.IsNullOrWhiteSpace(_categoryFilter) is false)
        {
            matching = matching.Where(row => SameCategory(row.Category, _categoryFilter));
        }

        if (_hiddenCategories.Count > 0)
        {
            matching = matching.Where(row => _hiddenCategories.Contains(row.Category) is false);
        }

        if (WaitlistItemsOnly)
        {
            matching = matching.Where(row => row.WaitlistItem);
        }

        var tokens = Helper_SearchTokens.Split(SearchText, SearchTokenDelimiter);
        if (tokens.Length > 0)
        {
            matching = matching.Where(row => tokens.All(token => MatchesSearch(row, token)));
        }

        // Replace the collection instead of clearing and refilling it, so the table rebinds once.
        FilteredRows = new ObservableCollection<Model_Settings_Dunnage_WaitlistNameRow>(matching);
        OnPropertyChanged(nameof(TotalCountText));
        OnPropertyChanged(nameof(HasCategoryFilters));
        OnPropertyChanged(nameof(HasActiveFilters));
        OnPropertyChanged(nameof(ActiveFilterSummary));
        OnPropertyChanged(nameof(EmptyStateText));
    }

    private static bool MatchesSearch(Model_Settings_Dunnage_WaitlistNameRow row, string token) =>
        row.Category.Contains(token, StringComparison.OrdinalIgnoreCase)
        || row.PartId.Contains(token, StringComparison.OrdinalIgnoreCase)
        || row.WaitlistName.Contains(token, StringComparison.OrdinalIgnoreCase);
}
