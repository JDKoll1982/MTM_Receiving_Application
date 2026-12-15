using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Core.Models.Master;
using MTM_Receiving_Application.Module_Core.Models.Reprint;
using MTM_Receiving_Application.Module_Dunnage.Models;

namespace MTM_Receiving_Application.Module_Dunnage.Contracts;
/// <summary>
/// Service for dunnage database operations.
/// Wraps DAOs with business logic validation and error handling.
/// </summary>
public interface IService_MySQL_Dunnage
{
    // ==================== Type Operations (7 methods) ====================

    public Task<Model_Dao_Result<List<Model_DunnageType>>> GetAllTypesAsync();
    public Task<Model_Dao_Result<Model_DunnageType>> GetTypeByIdAsync(int typeId);
    public Task<Model_Dao_Result<int>> InsertTypeAsync(
        string typeName,
        string icon,
        string? imagePath = null
    );
    public Task<Model_Dao_Result> InsertTypeAsync(Model_DunnageType type);
    public Task<Model_Dao_Result> UpdateTypeAsync(Model_DunnageType type);
    public Task<Model_Dao_Result> DeleteTypeAsync(int typeId);
    public Task<Model_Dao_Result<int>> CheckDuplicateTypeNameAsync(string typeName);

    // ==================== Part Operations (7 methods) ====================

    public Task<Model_Dao_Result<List<Model_DunnagePart>>> GetAllPartsAsync();
    public Task<Model_Dao_Result<List<Model_DunnagePart>>> GetPartsByTypeAsync(int typeId);
    public Task<Model_Dao_Result<Model_DunnagePart>> GetPartByIdAsync(string partId);
    public Task<Model_Dao_Result> InsertPartAsync(Model_DunnagePart part);
    public Task<Model_Dao_Result> InsertPartWithInventoryAsync(
        Model_DunnagePart part,
        string inventoryMethod,
        string inventoryNotes = ""
    );
    public Task<Model_Dao_Result> UpdatePartAsync(Model_DunnagePart part);
    public Task<Model_Dao_Result> UpdatePartWithInventoryAndReferencesAsync(
        Model_DunnagePart part,
        string originalPartId,
        string inventoryMethod,
        string inventoryNotes = ""
    );
    public Task<Model_Dao_Result<List<Model_DunnageQuantityType>>> GetQuantityTypesAsync();
    public Task<Model_Dao_Result> SaveQuantityTypeIfMissingAsync(string quantityType);
    public Task<Model_Dao_Result> DeletePartAsync(string partId);
    public Task<Model_Dao_Result<string>> ChangePartTypeAsync(
        Model_DunnagePart part,
        int newTypeId,
        IReadOnlyDictionary<string, string?> providedValues
    );
    public Task<Model_Dao_Result<List<Model_DunnagePart>>> SearchPartsAsync(
        string searchText,
        int? typeId = null
    );

    /// <summary>
    /// Saves the waitlist item flag and waitlist name for a set of dunnage parts.
    /// </summary>
    /// <param name="changes">The parts whose waitlist settings should be written.</param>
    /// <returns>Success, or the validation or database failure that stopped the save.</returns>
    public Task<Model_Dao_Result> SaveWaitlistNamesAsync(
        IReadOnlyList<Model_DunnagePart> changes
    );

    // ==================== Load Operations (6 methods) ====================

    /// <summary>
    /// Saves the receipt. Loads whose part needs a printed label go into the <c>dunnage_label_data</c>
    /// queue; loads whose part is on the no-label list are written straight to history.
    /// </summary>
    public Task<Model_Dao_Result> SaveLoadsAsync(List<Model_DunnageLoad> loads);

    /// <summary>The part numbers that need no printed label, read from <c>dunnage_no_label_parts</c>.</summary>
    public Task<Model_Dao_Result<List<string>>> GetNoLabelPartIdsAsync();

    /// <summary>Sets whether one part needs a printed label, as chosen on the part screens.</summary>
    public Task<Model_Dao_Result> SetPartNoLabelAsync(
        string partId,
        bool needsNoLabel,
        string user
    );

    public Task<Model_Dao_Result<List<Model_DunnageLoad>>> GetActiveLabelDataAsync();
    public Task<bool> HasActiveLabelDataAsync();
    public Task<Model_Dao_Result<int>> ClearLabelDataAsync(
        string archivedBy,
        int employeeNumber,
        bool clearAllRows
    );
    public Task<Model_Dao_Result<List<Model_DunnageLoad>>> GetLoadsByDateRangeAsync(
        DateTime start,
        DateTime end
    );
    public Task<Model_Dao_Result<List<Model_DunnageLoad>>> GetAllLoadsAsync();
    public Task<Model_Dao_Result<Model_DunnageLoad>> GetLoadByIdAsync(string loadUuid);
    public Task<Model_Dao_Result> UpdateLoadAsync(Model_DunnageLoad load);
    public Task<Model_Dao_Result> UpdateHistoryLoadsAsync(List<Model_DunnageLoad> loads);
    public Task<Model_Dao_Result> UpdateActiveLabelLoadsAsync(List<Model_DunnageLoad> loads);
    public Task<Model_Dao_Result> DeleteActiveLabelLoadAsync(string loadUuid);
    public Task<Model_Dao_Result> DeleteLoadAsync(string loadUuid);

    // ==================== Reprint Operations ====================

    public Task<Model_Dao_Result<List<Model_ReprintHistoryRow>>> GetReprintHistoryAsync(
        Model_ReprintHistoryFilter filter
    );
    public Task<Model_Dao_Result<int>> InsertFromHistoryAsync(string loadUuid);

    // ==================== Inventory Operations (6 methods) ====================

    public Task<bool> IsPartInventoriedAsync(string partId);
    public Task<Model_Dao_Result<Model_InventoriedDunnage>> GetInventoryDetailsAsync(
        string partId
    );
    public Task<Model_Dao_Result<List<Model_InventoriedDunnage>>> GetAllInventoriedPartsAsync();
    public Task<Model_Dao_Result> AddToInventoriedListAsync(Model_InventoriedDunnage item);
    public Task<Model_Dao_Result> RemoveFromInventoriedListAsync(string partId);
    public Task<Model_Dao_Result> UpdateInventoriedPartAsync(Model_InventoriedDunnage item);

    // Overloads for ViewModel compatibility
    public Task<Model_Dao_Result<List<Model_InventoriedDunnage>>> GetInventoriedPartsAsync();
    public Task<Model_Dao_Result> UpdateInventoriedPartAsync(
        int id,
        string partId,
        string inventoryMethod,
        string notes,
        string username
    );
    public Task<Model_Dao_Result> DeleteInventoriedPartAsync(int id);

    // ==================== Impact Analysis (5 methods) ====================

    public Task<Model_Dao_Result<int>> GetPartCountByTypeIdAsync(int typeId);
    public Task<Model_Dao_Result<int>> GetTransactionCountByPartIdAsync(string partId);
    public Task<Model_Dao_Result<int>> GetTransactionCountByTypeIdAsync(int typeId);
    public Task<Model_Dao_Result<Model_DunnagePartDeleteImpact>> GetPartDeleteImpactAsync(
        string partId
    );
    public Task<Model_Dao_Result<Model_DunnageTypeDeleteImpact>> GetTypeDeleteImpactAsync(
        int typeId
    );

    // Aliases for compatibility (spec 010-dunnage-complete)
    public Task<Model_Dao_Result<int>> GetPartCountByTypeAsync(int typeId) =>
        GetPartCountByTypeIdAsync(typeId);
    public Task<Model_Dao_Result<int>> GetTransactionCountByTypeAsync(int typeId) =>
        GetTransactionCountByTypeIdAsync(typeId);
    public Task<Model_Dao_Result<int>> GetTransactionCountByPartAsync(string partId) =>
        GetTransactionCountByPartIdAsync(partId);

    // ==================== Custom Field Operations (3 methods) ====================

    public Task<Model_Dao_Result> InsertCustomFieldAsync(
        int typeId,
        Model_CustomFieldDefinition field
    );
    public Task<Model_Dao_Result> UpdateCustomFieldAsync(
        int fieldId,
        Model_CustomFieldDefinition field
    );
    public Task<Model_Dao_Result<List<Model_CustomFieldDefinition>>> GetCustomFieldsByTypeAsync(
        int typeId
    );
    public Task<Model_Dao_Result> DeleteCustomFieldAsync(int fieldId);
    public Task<Model_Dao_Result> InsertCustomFieldChoiceAsync(
        int customFieldId,
        string choice,
        int sortOrder
    );
    public Task<Model_Dao_Result> DeleteCustomFieldChoicesAsync(int customFieldId);
    public Task<Model_Dao_Result<List<Model_DunnageCustomFieldChoice>>>
        GetCustomFieldChoicesAsync(int customFieldId);

    // ==================== User Preference Operations (2 methods) ====================

    public Task<Model_Dao_Result> UpsertUserPreferenceAsync(string key, string value);
    public Task<Model_Dao_Result<List<Model_IconDefinition>>> GetRecentlyUsedIconsAsync(
        int count
    );

    // ==================== Non-PO Entry Operations (3 methods) ====================

    public Task<Model_Dao_Result<List<Model_DunnageNonPOEntry>>> GetNonPOEntriesAsync();
    public Task<Model_Dao_Result> SaveNonPOEntryAsync(string value, string createdBy);
    public Task<Model_Dao_Result> DeleteNonPOEntryAsync(int id);
    public Task<Model_Dao_Result<string?>> GetNonPOPartDefaultAsync(string partId);
    public Task<Model_Dao_Result> SaveNonPOPartDefaultAsync(
        string partId,
        string value,
        string updatedBy
    );

    /// <summary>
    /// Reads dunnage history for the shared master label dialog.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <param name="partId">Part number to narrow to, or null for every part.</param>
    /// <returns>The matching rows, or the failure that stopped the read.</returns>
    public Task<Model_Dao_Result<List<Model_MasterLabelSourceRow>>> GetMasterLabelHistoryAsync(
        DateOnly from,
        DateOnly to,
        string? partId
    );

    /// <summary>
    /// Lists the distinct part numbers held by the live queue and the archive for a date range.
    /// </summary>
    /// <param name="from">First day to include.</param>
    /// <param name="to">Last day to include.</param>
    /// <returns>The distinct part numbers, or the failure that stopped the read.</returns>
    public Task<Model_Dao_Result<List<string>>> GetMasterLabelPartSuggestionsAsync(
        DateOnly from,
        DateOnly to
    );
}
