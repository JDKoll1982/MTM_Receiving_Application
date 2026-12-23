using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Input;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers.UI;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Views.Controls;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

public sealed partial class View_Dunnage_QuantityEntryView : UserControl
{
    public ViewModel_Dunnage_QuantityEntry ViewModel { get; }
    private readonly IService_Focus _focusService;

    public View_Dunnage_QuantityEntryView()
    {
        ViewModel = App.GetService<ViewModel_Dunnage_QuantityEntry>();
        _focusService = App.GetService<IService_Focus>();
        InitializeComponent();

        CurrentPartSummaryCard.ImageTapped += OnCurrentPartImageTapped;
        ViewModel.PropertyChanged += OnViewModelPropertyChanged;
        ViewModel.RequestCommitInputs = CommitPendingInputs;

        // XAML cannot express a decimal literal for a custom dependency property, so the load
        // count bounds are set here: at least one load, and no more than the old box allowed.
        NumberOfLoadsBox.Minimum = 1m;
        NumberOfLoadsBox.Maximum = 99m;

        _focusService.AttachFocusOnVisibility(this);
        SyncNumberOfLoadsText();
    }

    private void OnCurrentPartImageTapped(object? sender, EventArgs e)
    {
        Helper_UI_ImageLightbox.Show(ViewModel.CurrentVisualAbsolutePath);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        ViewModel.LoadContextData();

        // The focus service lands on the first input it finds; queue this afterwards so the
        // load count box is the field the operator starts in.
        _ = DispatcherQueue?.TryEnqueue(() => NumberOfLoadsBox.FocusInputAndSelectAll());
    }

    private void OnViewModelPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(ViewModel_Dunnage_QuantityEntry.NumberOfLoads))
        {
            SyncNumberOfLoadsText();
        }
    }

    /// <summary>Mirrors the view model's load count into the box without disturbing live typing.</summary>
    private void SyncNumberOfLoadsText()
    {
        var text = Helper_SharedMathExpression.ToInputText(ViewModel.NumberOfLoads);
        if (string.Equals(NumberOfLoadsBox.Text, text, StringComparison.Ordinal) is false)
        {
            NumberOfLoadsBox.Text = text;
        }
    }

    /// <summary>
    /// Pushes whatever is typed in the loads and quantity boxes into the view model, so a shell
    /// shortcut that advances without moving focus cannot save a stale value.
    /// </summary>
    public void CommitPendingInputs()
    {
        NumberOfLoadsBox.CommitPendingValue();

        foreach (
            var box in FindQuantityBoxes(this)
                .Where(box => ReferenceEquals(box, NumberOfLoadsBox) is false)
                .ToList()
        )
        {
            box.CommitPendingValue();
        }
    }

    /// <summary>
    /// Mirrors a typed whole number into its load as it is typed, so a keyboard shortcut that
    /// leaves the box without moving focus still saves what the operator typed.
    /// </summary>
    private void LoadQuantityBox_TextChanged(object sender, EventArgs e)
    {
        if (
            sender is not Control_Shared_MathQuantityTextBox box
            || box.DataContext is not Model_DunnageLoad load
        )
        {
            return;
        }

        var typed = ParseWholeNumber(box.Text);
        if (typed is null)
        {
            // Expressions and partial entries still commit on Enter, '=' or focus loss.
            return;
        }

        if (load.Quantity != typed.Value)
        {
            load.Quantity = typed.Value;
        }
    }

    private static IEnumerable<Control_Shared_MathQuantityTextBox> FindQuantityBoxes(
        DependencyObject root
    )
    {
        var childCount = VisualTreeHelper.GetChildrenCount(root);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(root, index);
            if (child is Control_Shared_MathQuantityTextBox box)
            {
                yield return box;
                continue;
            }

            foreach (var nested in FindQuantityBoxes(child))
            {
                yield return nested;
            }
        }
    }

    private void NumberOfLoadsBox_ValueCommitted(object sender, EventArgs e)
    {
        if (sender is not Control_Shared_MathQuantityTextBox box)
        {
            return;
        }

        var requested = ParseWholeNumber(box.Text);
        if (requested is null || requested < 1)
        {
            // Nothing usable was typed, so keep the load count and put its number back.
            SyncNumberOfLoadsText();
            return;
        }

        if (ViewModel.NumberOfLoads != requested.Value)
        {
            ViewModel.NumberOfLoads = requested.Value;
        }
    }

    private void LoadQuantityBox_ValueCommitted(object sender, EventArgs e)
    {
        if (sender is not Control_Shared_MathQuantityTextBox box)
        {
            return;
        }

        if (box.DataContext is not Model_DunnageLoad load)
        {
            return;
        }

        var committed = ParseWholeNumber(box.Text);
        if (committed is null)
        {
            // An entry the box could not reduce must not clear the row it belongs to.
            box.Text = Helper_SharedMathExpression.ToInputText(load.QuantityWholeNumber);
            return;
        }

        load.Quantity = committed.Value;
    }

    /// <summary>Tab or Enter advances to the next field instead of being swallowed by the box.</summary>
    private void QuantityBox_NavigationRequested(object sender, EventArgs e)
    {
        if (IsLoaded is false)
        {
            return;
        }

        var searchRoot = XamlRoot?.Content ?? (DependencyObject)this;
        var options = new FindNextElementOptions { SearchRoot = searchRoot };
        FocusManager.TryMoveFocus(FocusNavigationDirection.Next, options);
    }

    private static int? ParseWholeNumber(string? text)
    {
        return int.TryParse(text, NumberStyles.None, CultureInfo.InvariantCulture, out var value)
            ? value
            : null;
    }
}
