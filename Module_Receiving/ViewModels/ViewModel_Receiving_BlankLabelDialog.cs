using System;
using System.Collections.Generic;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_LabelPrinting.Services;

namespace MTM_Receiving_Application.Module_Receiving.ViewModels;

/// <summary>
/// The small selection window behind the Receiving button panel's Print Blank Label command.
/// </summary>
public partial class ViewModel_Receiving_BlankLabelDialog : ObservableObject
{
    public IReadOnlyList<string> BlankLabelTypeOptions { get; } =
        Helper_BlankLabelCatalog.SuggestedTypeNames;

    public double MaximumLabels => Helper_BlankLabelCatalog.MaximumLabels;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintEnabled))]
    public partial string BlankLabelType { get; set; } =
        Helper_BlankLabelCatalog.DefaultTypeName;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsPrintEnabled))]
    [NotifyPropertyChangedFor(nameof(NumberOfLabels))]
    public partial double NumberOfLabelsValue { get; set; } = 1;

    public int NumberOfLabels =>
        Helper_BlankLabelCatalog.ClampLabelCount(
            (int)Math.Round(NumberOfLabelsValue, MidpointRounding.AwayFromZero)
        );

    public bool IsPrintEnabled =>
        !string.IsNullOrWhiteSpace(BlankLabelType) && NumberOfLabelsValue >= 1;
}
