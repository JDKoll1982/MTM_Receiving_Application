using System;
using System.Threading.Tasks;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Models.Core;
using MTM_Receiving_Application.Module_Shared.Contracts;
using MTM_Receiving_Application.Module_Shared.Helpers;
using MTM_Receiving_Application.Module_Shared.Models.Printing;
using MTM_Receiving_Application.Module_Shared.Settings;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;

namespace MTM_Receiving_Application.Module_Shared.Services;

/// <summary>
/// The one store a print setup lives in, keyed by print type and operator. Writes reach the settings
/// core and a local mirror; on read the newer <see cref="Model_PrintSetup.SavedAt"/> wins and is
/// written back to both. Reads are total, so a missing or unreadable payload returns the print type's
/// defaults and printing proceeds.
/// </summary>
public class Service_SharedPrintSettings : IService_SharedPrintSettings
{
    /// <summary>The settings category every print type's setup is stored under.</summary>
    public const string Category = "Printing";

    /// <summary>The guard key the one-time legacy migration reads and writes.</summary>
    public const string MigrationCompletedKey = "Printing.Migration.Completed";

    private const string LegacyCategory = "LabelPrinting";

    private readonly IService_SettingsCoreFacade _settings;
    private readonly IService_UserSessionManager _sessionManager;
    private readonly IService_LoggingUtility _logger;

    /// <summary>Whether the legacy migration has been tried in this session.</summary>
    private bool _migrationTried;

    /// <summary>Creates the print setup store.</summary>
    /// <param name="settings">The settings core, which keeps the values per user.</param>
    /// <param name="sessionManager">The session, which names the operator.</param>
    /// <param name="logger">The application log.</param>
    public Service_SharedPrintSettings(
        IService_SettingsCoreFacade settings,
        IService_UserSessionManager sessionManager,
        IService_LoggingUtility logger
    )
    {
        ArgumentNullException.ThrowIfNull(settings);
        ArgumentNullException.ThrowIfNull(sessionManager);
        ArgumentNullException.ThrowIfNull(logger);

        _settings = settings;
        _sessionManager = sessionManager;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<Model_PrintSetup> GetAsync(string printTypeKey)
    {
        var (setup, _) = await LoadAsync(printTypeKey);
        return setup;
    }

    /// <inheritdoc />
    public async Task<Model_PrintSetup> GetForJobAsync(
        string printTypeKey,
        bool? preferredLandscape
    )
    {
        var (setup, wasSaved) = await LoadAsync(printTypeKey);

        // Only an unsaved setup defers to the document, and only when it says something. A saved setup
        // is the operator's own choice and outranks the author's preference (FR-007).
        if (!wasSaved && preferredLandscape.HasValue)
        {
            setup.Landscape = preferredLandscape.Value;
        }

        return setup;
    }

    /// <summary>
    /// Reads the setup and says whether it came from storage or from the print type's defaults, which is
    /// what tells a job whether the document's own preference may still apply.
    /// </summary>
    private async Task<(Model_PrintSetup Setup, bool WasSaved)> LoadAsync(string printTypeKey)
    {
        var definition = PrintTypeCatalog.Get(printTypeKey);
        var userId = CurrentUserId();

        if (userId <= 0)
        {
            return (ApplyTrayRule(CreateDefaults(definition), definition), false);
        }

        // The first read of this operator's print settings is where the legacy per-label setups are
        // moved onto the print types those labels now use. It is one attempt per session, the store's
        // own guard makes a second one a no-op, and nothing here can fail the read (FR-044).
        await EnsureMigratedAsync(userId);

        var key = KeyFor(printTypeKey);
        var core = await ReadCoreAsync(key, userId);
        var mirror = await Helper_SharedPrintSetupMirror.ReadAsync(userId, printTypeKey);
        var winner = ResolveWinner(core, mirror);

        if (winner is null)
        {
            return (ApplyTrayRule(CreateDefaults(definition), definition), false);
        }

        await WriteBackBothAsync(userId, printTypeKey, key, core, mirror, winner);

        return (ApplyTrayRule(winner, definition), true);
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result> SaveAsync(string printTypeKey, Model_PrintSetup setup)
    {
        ArgumentNullException.ThrowIfNull(setup);

        var userId = CurrentUserId();

        if (userId <= 0)
        {
            // Without an operator there is nobody to keep the setup for, and printing still worked.
            _logger.LogWarning(
                $"The print setup for '{printTypeKey}' was not saved because no operator is signed in."
            );

            return Model_Dao_Result_Factory.Success();
        }

        return await SaveCoreAsync(userId, printTypeKey, setup);
    }

    /// <summary>
    /// Runs the legacy migration once for this operator, from the first read of their print settings.
    /// The store's guard is what makes it once per operator; the flag here only saves the extra read on
    /// every later load in the same session.
    /// </summary>
    /// <param name="userId">The operator whose setups are being read.</param>
    /// <returns>A task that completes when the migration has been tried.</returns>
    private async Task EnsureMigratedAsync(int userId)
    {
        if (_migrationTried || userId <= 0)
        {
            return;
        }

        _migrationTried = true;

        try
        {
            await MigrateLegacySetupsAsync();
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The legacy print setups were not migrated on first use: {exception.Message}"
            );
        }
    }

    /// <inheritdoc />
    public Task<Model_Dao_Result> ApplyDefaultsAsync(string printTypeKey)
    {
        var definition = PrintTypeCatalog.Get(printTypeKey);

        return SaveAsync(printTypeKey, CreateDefaults(definition));
    }

    /// <inheritdoc />
    public async Task<Model_Dao_Result> MigrateLegacySetupsAsync()
    {
        var userId = CurrentUserId();

        if (userId <= 0)
        {
            _logger.LogWarning(
                "The legacy print setups were not migrated because no operator is signed in."
            );

            return Model_Dao_Result_Factory.Success();
        }

        if (await IsMigrationCompletedAsync(userId))
        {
            return Model_Dao_Result_Factory.Success();
        }

        foreach (var label in LabelCatalog.All)
        {
            await MigrateOneAsync(userId, label);
        }

        await TryMarkMigrationCompletedAsync(userId);

        return Model_Dao_Result_Factory.Success();
    }

    /// <summary>The settings key one print type's setup is kept under.</summary>
    /// <param name="printTypeKey">The print type's stable key.</param>
    /// <returns>The key, with the print type's own key inside it.</returns>
    public static string KeyFor(string printTypeKey) => $"{printTypeKey}.PrintSetup";

    private async Task<Model_Dao_Result> SaveCoreAsync(
        int userId,
        string printTypeKey,
        Model_PrintSetup setup
    )
    {
        var stored = setup.Clone();
        stored.SavedAt = DateTimeOffset.UtcNow;

        var key = KeyFor(printTypeKey);

        Model_Dao_Result coreResult;
        try
        {
            coreResult = await _settings.SetSettingAsync(Category, key, stored.ToJson(), userId);
        }
        catch (Exception exception)
        {
            _logger.LogError(
                $"The print setup for '{printTypeKey}' could not be saved: {exception.Message}",
                exception,
                nameof(Service_SharedPrintSettings)
            );

            coreResult = Model_Dao_Result_Factory.Failure(
                $"The print setup could not be saved: {exception.Message}",
                exception
            );
        }

        if (!coreResult.IsSuccess)
        {
            _logger.LogWarning($"The print setup for '{printTypeKey}' was not saved: {coreResult.ErrorMessage}");
        }

        // The mirror is a cache. It is updated even when the core write failed, so a repair made
        // while the core is unreachable is kept and written back when the core returns.
        await Helper_SharedPrintSetupMirror.WriteAsync(userId, printTypeKey, stored);

        return coreResult;
    }

    private async Task<Model_PrintSetup?> ReadCoreAsync(string key, int userId)
    {
        var json = await TryReadValueAsync(Category, key, userId);

        if (string.IsNullOrWhiteSpace(json))
        {
            return null;
        }

        var setup = Model_PrintSetup.FromJson(json);

        return setup.SavedAt.HasValue || setup.HasStoredSetup ? setup : null;
    }

    private static Model_PrintSetup? ResolveWinner(
        Model_PrintSetup? core,
        Model_PrintSetup? mirror
    )
    {
        if (core is null)
        {
            return mirror;
        }

        if (mirror is null)
        {
            return core;
        }

        return IsNewer(mirror.SavedAt, core.SavedAt) ? mirror : core;
    }

    private async Task WriteBackBothAsync(
        int userId,
        string printTypeKey,
        string key,
        Model_PrintSetup? core,
        Model_PrintSetup? mirror,
        Model_PrintSetup winner
    )
    {
        if (core is null || IsNewer(winner.SavedAt, core.SavedAt))
        {
            await TryWriteCoreAsync(key, userId, winner);
        }

        if (mirror is null || IsNewer(winner.SavedAt, mirror.SavedAt))
        {
            await Helper_SharedPrintSetupMirror.WriteAsync(userId, printTypeKey, winner);
        }
    }

    private async Task TryWriteCoreAsync(string key, int userId, Model_PrintSetup setup)
    {
        try
        {
            var result = await _settings.SetSettingAsync(Category, key, setup.ToJson(), userId);

            if (!result.IsSuccess)
            {
                _logger.LogWarning(
                    $"The print setup '{key}' was not written back to the settings core: {result.ErrorMessage}"
                );
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The print setup '{key}' was not written back to the settings core: {exception.Message}"
            );
        }
    }

    private async Task MigrateOneAsync(int userId, Model_LabelDefinition label)
    {
        var legacyKey = LegacyKeyFor(label.LabelKey);
        var legacyJson = await TryReadValueAsync(LegacyCategory, legacyKey, userId);

        if (string.IsNullOrWhiteSpace(legacyJson))
        {
            return;
        }

        var legacy = Model_PrintSetup.FromJson(legacyJson);

        if (!legacy.HasStoredSetup && !legacy.SavedAt.HasValue)
        {
            return;
        }

        var printTypeKey = label.PrintTypeKey;
        var targetKey = KeyFor(printTypeKey);
        var targetJson = await TryReadValueAsync(Category, targetKey, userId);
        var target = string.IsNullOrWhiteSpace(targetJson) ? null : Model_PrintSetup.FromJson(targetJson);

        if (
            target is not null
            && (target.HasStoredSetup || target.SavedAt.HasValue)
            && !IsNewer(legacy.SavedAt, target.SavedAt)
        )
        {
            _logger.LogWarning(
                $"The legacy '{label.LabelKey}' print setup was not moved because '{printTypeKey}' already holds a newer value."
            );

            return;
        }

        var migrated = legacy.Clone();
        migrated.SavedAt = DateTimeOffset.UtcNow;

        try
        {
            var result = await _settings.SetSettingAsync(Category, targetKey, migrated.ToJson(), userId);

            if (!result.IsSuccess)
            {
                _logger.LogWarning(
                    $"The legacy '{label.LabelKey}' print setup was not moved: {result.ErrorMessage}"
                );
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The legacy '{label.LabelKey}' print setup was not moved: {exception.Message}"
            );
        }
    }

    private async Task<bool> IsMigrationCompletedAsync(int userId)
    {
        try
        {
            var stored = await _settings.GetSettingAsync(Category, MigrationCompletedKey, userId);

            // The guard is a Bool whose default is "false", so a non-empty value is not enough: the
            // seeded "false" would otherwise read as completed and the migration would never run.
            return stored.IsSuccess
                && bool.TryParse(stored.Data?.Value, out var completed)
                && completed;
        }
        catch (Exception exception)
        {
            _logger.LogWarning(
                $"The migration guard could not be read, so the legacy setups are migrated again: {exception.Message}"
            );

            return false;
        }
    }

    private async Task TryMarkMigrationCompletedAsync(int userId)
    {
        try
        {
            var result = await _settings.SetSettingAsync(
                Category,
                MigrationCompletedKey,
                "true",
                userId
            );

            if (!result.IsSuccess)
            {
                _logger.LogWarning($"The migration guard could not be written: {result.ErrorMessage}");
            }
        }
        catch (Exception exception)
        {
            _logger.LogWarning($"The migration guard could not be written: {exception.Message}");
        }
    }

    private async Task<string?> TryReadValueAsync(string category, string key, int userId)
    {
        try
        {
            var stored = await _settings.GetSettingAsync(category, key, userId);

            return stored.IsSuccess ? stored.Data?.Value : null;
        }
        catch (Exception exception)
        {
            _logger.LogWarning($"The setting '{category}:{key}' could not be read: {exception.Message}");

            return null;
        }
    }

    private static bool IsNewer(DateTimeOffset? candidate, DateTimeOffset? incumbent) =>
        candidate.HasValue && (!incumbent.HasValue || candidate.Value > incumbent.Value);

    private static Model_PrintSetup CreateDefaults(Model_PrintTypeDefinition definition) =>
        new()
        {
            PrinterName = string.Empty,
            PaperName = definition.DefaultPaperName,
            Landscape = definition.DefaultLandscape,
            Copies = definition.DefaultCopies,
            PaperSourceName = string.Empty,
            PaperSourceRawKind = 0,
            PaperTypeName = string.Empty,
            PaperTypeRawKind = 0,
            DevModeBase64 = string.Empty,
        };

    private static Model_PrintSetup ApplyTrayRule(
        Model_PrintSetup setup,
        Model_PrintTypeDefinition definition
    )
    {
        if (!definition.UsesTray)
        {
            setup.PaperSourceName = string.Empty;
            setup.PaperSourceRawKind = 0;
            setup.PaperTypeName = string.Empty;
            setup.PaperTypeRawKind = 0;
        }

        return setup;
    }

    private static string LegacyKeyFor(string labelKey) => $"{labelKey}.PrintSetup";

    private int CurrentUserId() => _sessionManager.CurrentSession?.User?.EmployeeNumber ?? 0;
}
