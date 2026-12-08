# Contract: print settings service

`IService_SharedPrintSettings`, in `Module_Shared/Contracts`, implemented by `Service_SharedPrintSettings`. One store, keyed by print type and operator (FR-036, FR-037).

## Shape

```csharp
public interface IService_SharedPrintSettings
{
    Task<Model_PrintSetup> GetAsync(string printTypeKey);
    Task<Model_Dao_Result> SaveAsync(string printTypeKey, Model_PrintSetup setup);
    Task<Model_Dao_Result> ApplyDefaultsAsync(string printTypeKey);
    Task<Model_Dao_Result> MigrateLegacySetupsAsync();
}
```

`GetAsync` is total: an unreadable, missing or older-version payload returns a setup built from the catalogue's defaults and never throws, and printing proceeds (FR-045). `ApplyDefaultsAsync` is what `Use printer defaults` calls: it clears the printer-specific fields and leaves the print type's own defaults.

## Storage

- Settings core, per user, through `IService_SettingsCoreFacade.GetSettingAsync` and `SetSettingAsync`.
- Category `Printing`, key `{printTypeKey}.PrintSetup`, where the key is `normal-labels`, `mini-labels` or `normal-print-paper`.
- Writes reach MySQL through `sp_SettingsCore_User_Upsert` and reads through `sp_SettingsCore_User_GetByCategory`. **No new stored procedure** (FR-046).
- Local mirror `print-setups.local.json`, one entry per operator and print type, written by `Helper_SharedPrintSetupMirror`. The mirror is a cache; the settings core is the source of truth (FR-037).
- Migration guard `Printing.Migration.Completed`, seeded as a fourth row under the same `Printing` category by the settings manifest task (T026) and written through the same facade. Without it the one-time migration would run on every read.

## Behaviour the contract guarantees

- **Most recent wins.** Both copies carry `SavedAt`; the newer one is used and written back to both (FR-038).
- **A saved setup applies to the next job** of that print type without the operator re-entering it (FR-039).
- **A setup describes a printer and never writes the printer's own defaults** (FR-040).
- **`mini labels` ignores a saved tray**, even when one was saved against it (FR-035).
- **The label-keyed face stays.** `IService_LabelPrintSettings` resolves a label key to its print type through `LabelCatalog` and delegates here, so label surfaces keep the contract the spec pins and there is still one store.

## Migration

`MigrateLegacySetupsAsync` runs once per operator against the existing category `LabelPrinting` with its `<LabelKey>.PrintSetup` keys. Each label maps to a print type; a target that already holds a more recent value wins and the older one is logged as superseded. Nothing is deleted: the old rows are the record of what moved, and removing the overlay's own rows is a separately approved follow-up (FR-044, FR-049).

## What the tests code against

`MethodName_ShouldResult_WhenCondition` with `TEST-` data: a newer mirror value beating an older stored one and being written back; an unreadable payload yielding defaults; a stored tray ignored for `mini-labels`; a migration that keeps the newer of two candidates and writes nothing when the target is newer; a save with no signed-in operator succeeding as a no-op.
