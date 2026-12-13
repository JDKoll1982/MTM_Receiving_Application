using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Enums;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Helpers;
using MTM_Receiving_Application.Module_Dunnage.Models;
using MTM_Receiving_Application.Module_Shared.ViewModels;

namespace MTM_Receiving_Application.Module_Dunnage.ViewModels;

/// <summary>
/// ViewModel for the Dunnage part information modal.
/// </summary>
public partial class ViewModel_Dunnage_PartInfoModal : ViewModel_Shared_Base
{
    private readonly IService_MySQL_Dunnage _dunnageService;

    public ViewModel_Dunnage_PartInfoModal(
        IService_MySQL_Dunnage dunnageService,
        IService_ErrorHandler errorHandler,
        IService_LoggingUtility logger,
        IService_Notification notificationService
    )
        : base(errorHandler, logger, notificationService)
    {
        _dunnageService = dunnageService;
    }

    [ObservableProperty]
    public partial string Heading { get; set; } = "Non-Inventoried Part Details";

    [ObservableProperty]
    public partial string PartId { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string DunnageTypeName { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string HomeLocation { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string InventoryType { get; set; } = "Not inventoried";

    [ObservableProperty]
    public partial string LoadType { get; set; } = "Not configured";

    [ObservableProperty]
    public partial string ImagePath { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CreatedBy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string CreatedDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ModifiedBy { get; set; } = string.Empty;

    [ObservableProperty]
    public partial string ModifiedDate { get; set; } = string.Empty;

    [ObservableProperty]
    public partial ObservableCollection<Model_DunnageDisplayField> SpecValues { get; set; } = new();

    [ObservableProperty]
    public partial ImageSource? ImageSource { get; set; }

    public bool HasImage => ImageSource is not null;

    public async Task InitializeAsync(Model_DunnagePart part)
    {
        ArgumentNullException.ThrowIfNull(part);

        try
        {
            IsBusy = true;
            Heading = $"Part Details - {part.PartId}";
            PartId = part.PartId;
            DunnageTypeName = part.DunnageTypeName;
            HomeLocation = part.HomeLocation;
            ImagePath = part.ImagePath ?? string.Empty;
            ImageSource = part.ImageSource;
            OnPropertyChanged(nameof(HasImage));
            CreatedBy = part.CreatedBy;
            CreatedDate = part.CreatedDate.ToString("g", CultureInfo.CurrentCulture);
            ModifiedBy = string.IsNullOrWhiteSpace(part.ModifiedBy)
                ? "Never modified"
                : part.ModifiedBy;
            ModifiedDate = part.ModifiedDate.HasValue
                ? part.ModifiedDate.Value.ToString("g", CultureInfo.CurrentCulture)
                : "Never modified";
            LoadType = "Not configured";

            var inventoryResult = await _dunnageService.GetInventoryDetailsAsync(part.PartId);
            if (inventoryResult.IsSuccess && inventoryResult.Data is not null)
            {
                InventoryType = string.IsNullOrWhiteSpace(inventoryResult.Data.InventoryMethod)
                    ? "Not inventoried"
                    : inventoryResult.Data.InventoryMethod!;
            }
            else
            {
                InventoryType = "Not inventoried";
            }

            var customFieldsResult = await _dunnageService.GetCustomFieldsByTypeAsync(part.TypeId);
            var customFields =
                customFieldsResult.IsSuccess && customFieldsResult.Data != null
                    ? customFieldsResult.Data
                    : new List<Model_CustomFieldDefinition>();

            var udcValues = Helper_Dunnage_PartSpecs.ExtractUdc(part);
            var specFields = customFields
                .OrderBy(field => field.DisplayOrder)
                .Select(field => new Model_DunnageDisplayField
                {
                    Label = field.FieldName,
                    Value =
                        Helper_Dunnage_PartSpecs.GetValueForSlot(udcValues, field.DisplayOrder)
                        ?? string.Empty,
                })
                .Where(field => string.IsNullOrWhiteSpace(field.Value) is false)
                .ToList();

            SpecValues = new ObservableCollection<Model_DunnageDisplayField>(specFields);
        }
        catch (Exception ex)
        {
            _errorHandler.HandleException(
                ex,
                Enum_ErrorSeverity.Medium,
                nameof(InitializeAsync),
                nameof(ViewModel_Dunnage_PartInfoModal)
            );
        }
        finally
        {
            IsBusy = false;
        }
    }
}
