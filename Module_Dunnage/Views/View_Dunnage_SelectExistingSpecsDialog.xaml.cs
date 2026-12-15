using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using Microsoft.UI.Xaml.Controls;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;

namespace MTM_Receiving_Application.Module_Dunnage.Views;

public sealed partial class View_Dunnage_SelectExistingSpecsDialog : ContentDialog
{
    private readonly List<Model_DunnageSpecTemplateOption> _allOptions;
    private readonly char _tokenDelimiter;

    public Model_DunnageSpecTemplateOption? SelectedTemplate { get; private set; }

    public View_Dunnage_SelectExistingSpecsDialog(
        List<Model_DunnageSpecTemplateOption> options,
        char tokenDelimiter = Helper_SearchTokens.DefaultDelimiter
    )
    {
        InitializeComponent();
        Helper_UI_ContentDialogTheme.ApplyTheme(this);

        _allOptions = options;
        _tokenDelimiter = tokenDelimiter;
        TemplatesListView.ItemsSource = new ObservableCollection<Model_DunnageSpecTemplateOption>(
            options
        );
    }

    
    private void SearchTextBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        var tokens = Helper_SearchTokens.Split(SearchTextBox.Text, _tokenDelimiter);
        var filtered =
            tokens.Length == 0
                ? _allOptions
                : _allOptions
                    .Where(option => tokens.All(token => MatchesSearch(option, token)))
                    .ToList();

        TemplatesListView.ItemsSource = new ObservableCollection<Model_DunnageSpecTemplateOption>(
            filtered
        );
    }

    private static bool MatchesSearch(Model_DunnageSpecTemplateOption option, string token) =>
        option.PartId.Contains(token, StringComparison.OrdinalIgnoreCase)
        || option.HomeLocation.Contains(token, StringComparison.OrdinalIgnoreCase)
        || option.SpecSummary.Contains(token, StringComparison.OrdinalIgnoreCase)
        || option.Notes.Contains(token, StringComparison.OrdinalIgnoreCase);

    private void TemplatesListView_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        SelectedTemplate = TemplatesListView.SelectedItem as Model_DunnageSpecTemplateOption;
        IsPrimaryButtonEnabled = SelectedTemplate is not null;
    }
}
