using System;
using System.ComponentModel;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Core.Contracts.ViewModels;
using MTM_Receiving_Application.Module_Core.Models.UI;

namespace MTM_Receiving_Application.Module_Shared.ViewModels;

/// <summary>
/// The shell's bindable projection of the active page's shell actions.
/// </summary>
/// <remarks>
/// The resolved provider's type is only known at run time, so the bar binds to this fixed
/// surface while every value still comes from the page. The projection holds no domain logic: it
/// copies the provider's snapshot and forwards the default-chip ticks back through
/// <see cref="IViewModel_ShellActionProvider.SetDefaultMode"/>.
/// </remarks>
public partial class ViewModel_Shared_ShellActionBar : ObservableObject
{
    private IViewModel_ShellActionProvider? _provider;
    private bool _isProjecting;

    [ObservableProperty]
    public partial bool IsVisible { get; set; }

    [ObservableProperty]
    public partial bool ShowModeGroup { get; set; }

    [ObservableProperty]
    public partial Model_ShellModeAction Guided { get; set; } = Model_ShellModeAction.Hidden;

    [ObservableProperty]
    public partial Model_ShellModeAction ByReceiver { get; set; } = Model_ShellModeAction.Hidden;

    [ObservableProperty]
    public partial Model_ShellModeAction Manual { get; set; } = Model_ShellModeAction.Hidden;

    [ObservableProperty]
    public partial Model_ShellModeAction Edit { get; set; } = Model_ShellModeAction.Hidden;


    [ObservableProperty]
    public partial Model_ShellModeAction ImageSearch { get; set; } = Model_ShellModeAction.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDividerAfterBack))]
    public partial Model_ShellActionSlot Back { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ShowDividerAfterBack))]
    public partial Model_ShellActionSlot Next { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuVisible))]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuEnabled))]
    public partial Model_ShellActionSlot MasterLabel { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuVisible))]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuEnabled))]
    public partial Model_ShellActionSlot PrintSavedLabels { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuVisible))]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuEnabled))]
    public partial Model_ShellActionSlot PrintBlankLabel { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuVisible))]
    [NotifyPropertyChangedFor(nameof(IsPrintMenuEnabled))]
    public partial Model_ShellActionSlot MiniPartLabel { get; set; } = Model_ShellActionSlot.Hidden;

    /// <summary>True when at least one print action is visible, so the Print flyout is shown.</summary>
    public bool IsPrintMenuVisible =>
        PrintBlankLabel.IsVisible
        || PrintSavedLabels.IsVisible
        || MasterLabel.IsVisible
        || MiniPartLabel.IsVisible;

    /// <summary>True when at least one visible print action can run.</summary>
    public bool IsPrintMenuEnabled =>
        (PrintBlankLabel.IsVisible && PrintBlankLabel.IsEnabled)
        || (PrintSavedLabels.IsVisible && PrintSavedLabels.IsEnabled)
        || (MasterLabel.IsVisible && MasterLabel.IsEnabled)
        || (MiniPartLabel.IsVisible && MiniPartLabel.IsEnabled);

    [ObservableProperty]
    public partial Model_ShellActionSlot ClearLabelData { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    public partial Model_ShellActionSlot Help { get; set; } = Model_ShellActionSlot.Hidden;

    [ObservableProperty]
    public partial bool? IsGuidedDefault { get; set; }

    [ObservableProperty]
    public partial bool? IsByReceiverDefault { get; set; }

    [ObservableProperty]
    public partial bool? IsManualDefault { get; set; }

    [ObservableProperty]
    public partial bool? IsEditDefault { get; set; }

    [ObservableProperty]
    public partial bool? IsImageSearchDefault { get; set; }

    /// <summary>
    /// Gets a value indicating whether the divider between Back and Next is shown. Without both
    /// buttons there is nothing to separate.
    /// </summary>
    public bool ShowDividerAfterBack => Back.IsVisible && Next.IsVisible;

    /// <summary>
    /// Enters the mode a chip carries, so the shell needs no list of a module's modes.
    /// </summary>
    /// <param name="mode">The stored mode value the chip carries, such as guided or image-search.</param>
    public void EnterMode(string mode)
    {
        var command = FindMode(mode)?.Command;

        if (command?.CanExecute(null) == true)
        {
            command.Execute(null);
        }
    }

    /// <summary>
    /// Stores the mode a chip carries as the signed-in user's default without changing the page.
    /// </summary>
    /// <param name="mode">The stored mode value the chip carries, such as guided or image-search.</param>
    public void RememberModeAsDefault(string mode)
    {
        if (FindMode(mode) is not { CanBeDefault: true })
        {
            return;
        }

        ApplyDefaultChange(true, mode);
    }

    private Model_ShellModeAction? FindMode(string mode)
    {
        foreach (
            var chip in new[] { Guided, ByReceiver, Manual, Edit, ImageSearch }
        )
        {
            if (chip.IsVisible && string.Equals(chip.Mode, mode, StringComparison.Ordinal))
            {
                return chip;
            }
        }

        return null;
    }

    /// <summary>
    /// Starts following a page's provider and shows its first snapshot.
    /// </summary>
    /// <param name="provider">The provider the active page supplied.</param>
    public void Attach(IViewModel_ShellActionProvider provider)
    {
        Detach();

        _provider = provider;
        provider.PropertyChanged += OnProviderPropertyChanged;
        Project();
    }

    /// <summary>
    /// Stops following the current page and collapses the bar immediately, so the page takes the
    /// full remaining height instead of waiting for a later provider.
    /// </summary>
    public void Detach()
    {
        if (_provider is not null)
        {
            _provider.PropertyChanged -= OnProviderPropertyChanged;
            _provider = null;
        }

        _isProjecting = true;
        try
        {
            IsVisible = false;
            ShowModeGroup = false;
            Guided = Model_ShellModeAction.Hidden;
            ByReceiver = Model_ShellModeAction.Hidden;
            Manual = Model_ShellModeAction.Hidden;
            Edit = Model_ShellModeAction.Hidden;
            ImageSearch = Model_ShellModeAction.Hidden;
            Back = Model_ShellActionSlot.Hidden;
            Next = Model_ShellActionSlot.Hidden;
            ClearLabelData = Model_ShellActionSlot.Hidden;
            MasterLabel = Model_ShellActionSlot.Hidden;
            PrintSavedLabels = Model_ShellActionSlot.Hidden;
            PrintBlankLabel = Model_ShellActionSlot.Hidden;
            MiniPartLabel = Model_ShellActionSlot.Hidden;
            Help = Model_ShellActionSlot.Hidden;
            IsGuidedDefault = false;
            IsByReceiverDefault = false;
            IsManualDefault = false;
            IsEditDefault = false;
            IsImageSearchDefault = false;
        }
        finally
        {
            _isProjecting = false;
        }
    }

    partial void OnIsGuidedDefaultChanged(bool? value) => ApplyDefaultChange(value == true, "guided");

    partial void OnIsByReceiverDefaultChanged(bool? value) =>
        ApplyDefaultChange(value == true, "by-receiver");

    partial void OnIsManualDefaultChanged(bool? value) => ApplyDefaultChange(value == true, "manual");

    partial void OnIsEditDefaultChanged(bool? value) => ApplyDefaultChange(value == true, "edit");

    partial void OnIsImageSearchDefaultChanged(bool? value) =>
        ApplyDefaultChange(value == true, "image-search");

    private void ApplyDefaultChange(bool isTicked, string mode)
    {
        if (_isProjecting || _provider is null)
        {
            return;
        }

        _provider.SetDefaultMode(isTicked ? mode : null);

        // Re-reading the snapshot is what clears the other two boxes, so one place decides.
        Project();
    }

    private void OnProviderPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (string.IsNullOrEmpty(e.PropertyName)
            || e.PropertyName == nameof(IViewModel_ShellActionProvider.ShellActions))
        {
            Project();
        }
    }

    private void Project()
    {
        Model_ShellActionBarState state = _provider?.ShellActions ?? Model_ShellActionBarState.Empty;

        _isProjecting = true;
        try
        {
            ShowModeGroup = state.ShowModeGroup;
            Guided = state.Guided;
            ByReceiver = state.ByReceiver;
            Manual = state.Manual;
            Edit = state.Edit;
            ImageSearch = state.ImageSearch;
            Back = state.Back;
            Next = state.Next;
            ClearLabelData = state.ClearLabelData;
            MasterLabel = state.MasterLabel;
            PrintSavedLabels = state.PrintSavedLabels;
            PrintBlankLabel = state.PrintBlankLabel;
            MiniPartLabel = state.MiniPartLabel;
            Help = state.Help;
            IsGuidedDefault = state.IsGuidedDefault;
            IsByReceiverDefault = state.IsByReceiverDefault;
            IsManualDefault = state.IsManualDefault;
            IsEditDefault = state.IsEditDefault;
            IsImageSearchDefault = state.IsImageSearchDefault;

            IsVisible = _provider is not null && state.IsVisible && HasAnyAction(state);
        }
        finally
        {
            _isProjecting = false;
        }
    }

    private static bool HasAnyAction(Model_ShellActionBarState state) =>
        state.ShowModeGroup
        || state.Back.IsVisible
        || state.Next.IsVisible
        || state.ClearLabelData.IsVisible
        || state.MasterLabel.IsVisible
        || state.PrintSavedLabels.IsVisible
        || state.PrintBlankLabel.IsVisible
        || state.MiniPartLabel.IsVisible
        || state.Help.IsVisible;
}

