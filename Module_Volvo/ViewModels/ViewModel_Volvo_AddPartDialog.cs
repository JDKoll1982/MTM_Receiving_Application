using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CommunityToolkit.Mvvm.ComponentModel;
using MTM_Receiving_Application.Module_Volvo.Models;

namespace MTM_Receiving_Application.Module_Volvo.ViewModels;

public partial class ViewModel_Volvo_AddPartDialog : ObservableObject
{
    private List<Model_VolvoPart> _allParts = new();

    [ObservableProperty]
    public partial string SearchText { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_VolvoPart> FilteredParts { get; set; } = new();

    [ObservableProperty]
    public partial Model_VolvoPart? SelectedPart { get; set; }

    [ObservableProperty]
    public partial string ReceivedSkidsText { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(HasErrorMessage))]
    public partial string ErrorMessage { get; set; } = string.Empty;

    public bool HasErrorMessage => !string.IsNullOrWhiteSpace(ErrorMessage);

    public void Initialize(IEnumerable<Model_VolvoPart> parts)
    {
        ArgumentNullException.ThrowIfNull(parts);

        _allParts = parts
            .OrderBy(part => part.PartNumber, StringComparer.OrdinalIgnoreCase)
            .ToList();
        FilteredParts = new ObservableCollection<Model_VolvoPart>(_allParts);
        SelectedPart = null;
        SearchText = string.Empty;
        ReceivedSkidsText = string.Empty;
        ErrorMessage = string.Empty;
    }

    public bool TryValidate(out Model_VolvoPart? selectedPart, out int skidCount)
    {
        selectedPart = SelectedPart;

        if (selectedPart is null)
        {
            skidCount = 0;
            ErrorMessage = "Please select a part from the list.";
            return false;
        }

        if (!int.TryParse(ReceivedSkidsText.Trim(), out skidCount) || skidCount <= 0)
        {
            ErrorMessage = "Received skid count must be a whole number greater than 0.";
            return false;
        }

        ErrorMessage = string.Empty;
        return true;
    }

    public void SetError(string message)
    {
        ErrorMessage = message;
    }

    partial void OnSearchTextChanged(string value)
    {
        var searchText = value?.Trim() ?? string.Empty;
        var filtered = string.IsNullOrWhiteSpace(searchText)
            ? _allParts
            : _allParts
                .Where(part =>
                    part.PartNumber.Contains(searchText, StringComparison.OrdinalIgnoreCase)
                )
                .ToList();

        FilteredParts = new ObservableCollection<Model_VolvoPart>(filtered);

        if (
            SelectedPart is not null
            && !FilteredParts.Any(part => part.PartNumber == SelectedPart.PartNumber)
        )
        {
            SelectedPart = null;
        }
    }
}
