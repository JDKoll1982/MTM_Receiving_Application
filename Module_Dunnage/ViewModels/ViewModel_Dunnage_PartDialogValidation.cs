using CommunityToolkit.Mvvm.ComponentModel;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

public partial class ViewModel_Dunnage_PartDialogValidation : ObservableObject
{
    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsValid))]
    public partial string PartId { get; set; } = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsValid))]
    public partial int TypeId { get; set; }

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsValid))]
    public partial string InventoryType { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ValidationMessage { get; set; } = string.Empty;

    public bool IsValid =>
        string.IsNullOrWhiteSpace(PartId) is false
        && TypeId > 0
        && string.IsNullOrWhiteSpace(InventoryType) is false;

    public void Update(string? partId, int typeId, string? inventoryType)
    {
        PartId = partId?.Trim() ?? string.Empty;
        TypeId = typeId;
        InventoryType = inventoryType?.Trim() ?? string.Empty;
        RefreshValidationMessage();
    }

    public bool ValidateForSubmit()
    {
        RefreshValidationMessage();
        return IsValid;
    }

    private void RefreshValidationMessage()
    {
        if (string.IsNullOrWhiteSpace(PartId))
        {
            ValidationMessage = "Part ID is required.";
            return;
        }

        if (TypeId <= 0)
        {
            ValidationMessage = "A non-inventoried type is required.";
            return;
        }

        if (string.IsNullOrWhiteSpace(InventoryType))
        {
            ValidationMessage = "Inventory Type is required.";
            return;
        }

        ValidationMessage = string.Empty;
    }
}
