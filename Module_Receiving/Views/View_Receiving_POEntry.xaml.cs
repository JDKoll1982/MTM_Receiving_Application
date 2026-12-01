using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Dialogs;
using MTM_Receiving_Application.Module_Core.Models.InforVisual;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Models;
using MTM_Receiving_Application.Module_Receiving.Settings;
using MTM_Receiving_Application.Module_Shared.Models.Lookup;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Windows.System;

namespace MTM_Receiving_Application.Module_Receiving.Views;
public sealed partial class View_Receiving_POEntry : UserControl, IReceivingWorkflowFocusable
{
    private static readonly JsonSerializerOptions s_partPaddingJsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
    };

    public ViewModel_Receiving_POEntry ViewModel { get; }
    private readonly IService_Focus _focusService;
    private readonly IService_AdaptiveLayout _adaptiveLayout;
    private readonly IService_ReceivingSettings? _receivingSettings;
    private bool _partPaddingRulesLoaded;

    public View_Receiving_POEntry(
        ViewModel_Receiving_POEntry viewModel,
        IService_Focus focusService,
        IService_AdaptiveLayout adaptiveLayout
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(focusService);
        ArgumentNullException.ThrowIfNull(adaptiveLayout);

        ViewModel = viewModel;
        _focusService = focusService;
        _adaptiveLayout = adaptiveLayout;
        _receivingSettings = ResolveReceivingSettings();
        DataContext = ViewModel;
        this.InitializeComponent();

        ViewModel.PoFieldRefocusRequested += ViewModel_PoFieldRefocusRequested;
        Loaded += View_Receiving_POEntry_Loaded;
        SizeChanged += View_Receiving_POEntry_SizeChanged;
        _ = LoadPartPaddingRulesAsync();
    }

    private void ViewModel_PoFieldRefocusRequested(object? sender, EventArgs e)
    {
        _ = sender;

        if (DispatcherQueue is null)
        {
            return;
        }

        DispatcherQueue.TryEnqueue(
            Microsoft.UI.Dispatching.DispatcherQueuePriority.Low,
            () => _focusService.TrySetFocusAndSelectAll(PoNumberTextBox)
        );
    }

    private void View_Receiving_POEntry_Loaded(object sender, RoutedEventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAdaptiveLayout();
    }

    private void View_Receiving_POEntry_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAdaptiveLayout();
    }

    private void ApplyAdaptiveLayout()
    {
        var state = _adaptiveLayout.ResolveReceivingLayoutState(ActualWidth);
        _ = VisualStateManager.GoToState(this, state, false);
    }

    /// <summary>
    /// Moves focus to the PO entry field whenever guided mode re-enters this step.
    /// </summary>
    public bool FocusForAccess()
    {
        return _focusService.TrySetFocusAndSelectAll(PoNumberTextBox);
    }

    private void PoNumberTextBox_KeyDown(object sender, KeyRoutedEventArgs e)
    {
        if (e.Key != VirtualKey.Enter)
        {
            return;
        }

        e.Handled = true;
        _ = ViewModel.TryAutoLoadPoAsync();
    }

    private void POTextBox_LostFocus(object sender, RoutedEventArgs e)
    {
        // Trigger auto-correction command
        ViewModel.PoTextBoxLostFocusCommand.Execute(null);
        _ = ViewModel.TryAutoLoadPoAsync();
    }

    private async void PartIDLookupControl_ValidationCompleted(
        object sender,
        Model_SharedLookupValidationCompletedEventArgs e
    )
    {
        if (!_partPaddingRulesLoaded)
        {
            await LoadPartPaddingRulesAsync();
            await PartIDLookupControl.ValidateAsync();
            return;
        }

        if (!e.Result.IsValid)
        {
            ViewModel.ShowStatus(
                e.Result.Message,
                MTM_Receiving_Application.Module_Core.Models.Enums.InfoBarSeverity.Warning
            );
            return;
        }

        if (e.Result.UsedFuzzyFallback && e.Result.HasExactMatch is false)
        {
            var selectedResult = await ShowFuzzyPickerAsync(
                e.Result.FormattedValue,
                e.Result.FuzzyCandidates
            );

            if (selectedResult is null)
            {
                PartIDLookupControl.InputValue = string.Empty;
                ViewModel.PartID = string.Empty;
                return;
            }

            var selectedValue = (selectedResult.Key ?? selectedResult.Label ?? string.Empty)
                .Trim();

            if (string.IsNullOrWhiteSpace(selectedValue))
            {
                PartIDLookupControl.InputValue = string.Empty;
                ViewModel.PartID = string.Empty;
                return;
            }

            PartIDLookupControl.InputValue = selectedValue;
            ViewModel.PartID = selectedValue;
        }

        ViewModel.PartTextBoxLostFocusCommand.Execute(null);
    }

    private async Task LoadPartPaddingRulesAsync()
    {
        _partPaddingRulesLoaded = false;
        PartIDLookupControl.PrefixPaddingRules = await ViewModel.LoadPrefixPaddingRulesAsync();
        _partPaddingRulesLoaded = true;
    }

    private async Task<Model_FuzzySearchResult?> ShowFuzzyPickerAsync(
        string searchTerm,
        IReadOnlyList<Model_FuzzySearchResult> items
    )
    {
        if (items.Count == 0)
        {
            return null;
        }

        var xamlRoot = XamlRoot;
        if (xamlRoot is null)
        {
            return null;
        }

        var dialog = new Dialog_FuzzySearchPicker(
            items,
            "Select Part",
            $"No exact part match was found for '{searchTerm}'. Select a similar part to continue."
        )
        {
            XamlRoot = xamlRoot,
        };

        var result = await dialog.ShowAsync();
        if (result != ContentDialogResult.Primary)
        {
            return null;
        }

        return dialog.SelectedResult;
    }

    private static IService_ReceivingSettings? ResolveReceivingSettings()
    {
#pragma warning disable CS0618
        try
        {
            return App.GetService<IService_ReceivingSettings>();
        }
        catch
        {
            return null;
        }
#pragma warning restore CS0618
    }
}
