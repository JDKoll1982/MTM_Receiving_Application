using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Settings.Core.ViewModels;

/// <summary>
/// ViewModel for the per-user multi-term search separator setting.
/// </summary>
public partial class ViewModel_Settings_SearchPreferences : ViewModel_Shared_Base
{
    private readonly IService_SearchTokenService _searchTokens;

    private bool _isInitializing;

    [ObservableProperty]
    public partial string SelectedDelimiter { get; set; } =
        Helper_SearchTokens.DefaultDelimiter.ToString();

    public IReadOnlyList<string> DelimiterOptions => _searchTokens.DelimiterOptions;

    public string ExampleText =>
        $"12/01/2026{SelectedDelimiter}Dalco{SelectedDelimiter}MMC0000228";

    public string SummaryText =>
        $"Search terms separated by \"{SelectedDelimiter}\" must all match. For example, \"12/01/2026{SelectedDelimiter}Dalco\" finds rows from that date whose vendor contains Dalco.";

    public ViewModel_Settings_SearchPreferences(
        IService_SearchTokenService searchTokens,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _searchTokens =
            searchTokens
            ?? throw new System.ArgumentNullException(nameof(searchTokens));
        Title = "Search Preferences";
        ShowStatus(
            "Choose the character that separates multiple search terms.",
            InfoBarSeverity.Informational
        );
        _ = InitializeAsync();
    }

    partial void OnSelectedDelimiterChanged(string value)
    {
        OnPropertyChanged(nameof(ExampleText));
        OnPropertyChanged(nameof(SummaryText));

        if (_isInitializing || string.IsNullOrEmpty(value))
        {
            return;
        }

        _ = SaveDelimiterAsync(value);
    }

    private async Task InitializeAsync()
    {
        try
        {
            _isInitializing = true;
            await _searchTokens.InitializeAsync();
            SelectedDelimiter = _searchTokens.Delimiter.ToString();
        }
        finally
        {
            _isInitializing = false;
        }
    }

    private async Task SaveDelimiterAsync(string value)
    {
        var delimiter = Helper_SearchTokens.NormalizeDelimiter(value);
        var saved = await _searchTokens.SaveDelimiterAsync(delimiter);
        ShowStatus(
            saved
                ? $"Search separator saved as \"{delimiter}\". Searches use it immediately."
                : "Could not save the search separator.",
            saved ? InfoBarSeverity.Success : InfoBarSeverity.Error
        );
    }
}
