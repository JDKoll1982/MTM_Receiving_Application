using System;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Core.Services;
using MTM_Receiving_Application.Module_Core.Services.Startup;
using MTM_Receiving_Application.Module_Core.Services.UI;
using MTM_Receiving_Application.Module_Dunnage.Contracts;
using MTM_Receiving_Application.Module_Dunnage.Data;
using MTM_Receiving_Application.Module_Dunnage.Services;
using MTM_Receiving_Application.Module_Dunnage.ViewModels;
using MTM_Receiving_Application.Module_LabelPrinting.Contracts;
using MTM_Receiving_Application.Module_LabelPrinting.Services;
using MTM_Receiving_Application.Module_Receiving.Contracts;
using MTM_Receiving_Application.Module_Receiving.Data;
using MTM_Receiving_Application.Module_Receiving.Services;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using MTM_Receiving_Application.Module_Reporting.Contracts;
using MTM_Receiving_Application.Module_Reporting.Data;
using MTM_Receiving_Application.Module_Reporting.Services;
using MTM_Receiving_Application.Module_Reporting.ViewModels;
using MTM_Receiving_Application.Module_Settings.Core.Contracts.Services;
using MTM_Receiving_Application.Module_Settings.Core.Data;
using MTM_Receiving_Application.Module_Settings.Core.Interfaces;
using MTM_Receiving_Application.Module_Settings.Core.Services;
using MTM_Receiving_Application.Module_Settings.Core.ViewModels;
using MTM_Receiving_Application.Module_Shared.Contracts.Lookup;
using MTM_Receiving_Application.Module_Shared.Services.Lookup;
using MTM_Receiving_Application.Module_Shared.ViewModels;
using MTM_Receiving_Application.Module_Scanner.Contracts;
using MTM_Receiving_Application.Module_Scanner.Data;
using MTM_Receiving_Application.Module_Scanner.Services;
using MTM_Receiving_Application.Module_Scanner.ViewModels;
using MTM_Receiving_Application.Module_ShipRec_Tools.Contracts;
using MTM_Receiving_Application.Module_ShipRec_Tools.Data;
using MTM_Receiving_Application.Module_ShipRec_Tools.Services;
using MTM_Receiving_Application.Module_ShipRec_Tools.ViewModels;
using MTM_Receiving_Application.Module_Volvo.Contracts;
using MTM_Receiving_Application.Module_Volvo.Data;
using MTM_Receiving_Application.Module_Volvo.Services;

namespace MTM_Receiving_Application.Infrastructure.DependencyInjection;

/// <summary>
/// Extension methods for registering all application module services.
/// Organizes service registration by feature module (Receiving, Dunnage, Volvo, Reporting, Settings, Shared).
/// </summary>
public static class ModuleServicesExtensions
{
    /// <summary>
    /// Registers all module services with the dependency injection container.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddModuleServices(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        services.AddReceivingModule(configuration);
        services.AddLabelPrintingModule();
        services.AddScannerModule(configuration);
        services.AddDunnageModule(configuration);
        // MODULE_OUTSIDESERVICE_DISABLED: Outside Service is temporarily removed from startup registration.
        services.AddVolvoModule(configuration);
        services.AddReportingModule(configuration);
        services.AddSettingsModule(configuration);
        services.AddSharedModule(configuration);
        services.AddShipRecToolsModule(configuration);
        services.AddReprintModule();
        services.AddReconciliationModule(configuration);

        return services;
    }

    /// <summary>
    /// Registers the label printing module: the facade the workflows call. Each label lives in its own
    /// sub-module under <c>Module_LabelPrinting\Labels</c> and is reached through this one seam.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <returns>The service collection for chaining.</returns>
    private static IServiceCollection AddLabelPrintingModule(this IServiceCollection services)
    {
        services.AddSingleton<IService_LabelPrintSettings, Service_LabelPrintSettings>();
        services.AddSingleton<IService_LabelPrinting, Service_LabelPrinting>();
        services.AddSingleton<IService_LabelRack, Service_LabelRack>();
        services.AddTransient<IService_LabelHomeLocation, Service_LabelHomeLocation>();
        services.AddTransient<IService_LabelDieLocation, Service_LabelDieLocation>();
        services.AddTransient<
            IService_LabelPrinting_PrintDocuments,
            Service_LabelPrinting_PrintDocuments
        >();

        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.ViewModels.ViewModel_LabelPrinting_OtherLabels>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.ViewModels.ViewModel_LabelPrinting_RackLabel>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.ViewModels.ViewModel_LabelPrinting_HomeLocation>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.ViewModels.ViewModel_LabelPrinting_DieLocation>();

        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.Views.View_LabelPrinting_OtherLabels>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.Views.View_LabelPrinting_RackLabel>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.Views.View_LabelPrinting_HomeLocation>();
        services.AddTransient<MTM_Receiving_Application.Module_LabelPrinting.Views.View_LabelPrinting_DieLocation>();

        return services;
    }

    /// <summary>
    /// Registers the Receiving Validator module: its two DAOs, its collaborators, its
    /// services, its view models, its views and its settings page (FR-061, R-DI-01,
    /// R-DI-02).
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configuration">The application configuration.</param>
    private static IServiceCollection AddReconciliationModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        var inforVisualConnectionString =
            configuration.GetConnectionString("InforVisual")
            ?? throw new InvalidOperationException("InforVisual connection string not found");

        // Data access (Singleton, stateless)
        services.AddSingleton(provider => new Module_Reconciliation.Data.Dao_ReconciliationReceivingRows(
            mySqlConnectionString,
            provider.GetService<IService_LoggingUtility>()
        ));
        services.AddSingleton(provider => new Module_Reconciliation.Data.Dao_ReconciliationInforVisual(
            inforVisualConnectionString,
            provider.GetService<IService_LoggingUtility>(),
            provider.GetRequiredService<MTM_Receiving_Application.Module_Core.Data.InforVisual.Cache.Interface_InforVisualQueryGateway>()
        ));

        // Collaborators and services (Singleton, they hold no per-day state)
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationSettings, Module_Reconciliation.Services.Service_ReconciliationSettings>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationNonPurchaseOrderResolver, Module_Reconciliation.Services.Service_ReconciliationNonPurchaseOrderResolver>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationGroupResolver, Module_Reconciliation.Services.Service_ReconciliationGroupResolver>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationMovementSelector, Module_Reconciliation.Services.Service_ReconciliationMovementSelector>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationBucketBuilder, Module_Reconciliation.Services.Service_ReconciliationBucketBuilder>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationAllocator, Module_Reconciliation.Services.Service_ReconciliationAllocator>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationQuantityProof, Module_Reconciliation.Services.Service_ReconciliationQuantityProof>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationDayReader, Module_Reconciliation.Services.Service_ReconciliationDayReader>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationPreview, Module_Reconciliation.Services.Service_ReconciliationPreviewOrchestrator>();
        services.AddSingleton<Module_Reconciliation.Contracts.IService_ReconciliationWriteService, Module_Reconciliation.Services.Service_ReconciliationWriteService>();
        services.AddSingleton<Module_Reconciliation.Navigation.ReconciliationHeaderTitleProvider>();

        // View models and views (Transient, per navigation)
        services.AddTransient<Module_Reconciliation.ViewModels.ViewModel_Reconciliation_Launcher>();
        services.AddTransient<Module_Reconciliation.ViewModels.ViewModel_ReconciliationMain>();
        services.AddTransient<Module_Reconciliation.ViewModels.ViewModel_ReconciliationNeedsAttention>();
        services.AddTransient<Module_Reconciliation.Views.View_Reconciliation_Launcher>();
        services.AddTransient<Module_Reconciliation.Views.View_ReconciliationMain>();
        services.AddTransient<Module_Reconciliation.Views.View_ReconciliationNeedsAttentionWindow>();

        // Settings page
        services.AddTransient<Module_Settings.Reconciliation.ViewModels.ViewModel_Settings_Reconciliation_Main>();
        services.AddTransient<Module_Settings.Reconciliation.Views.View_Settings_Reconciliation_Main>();

        return services;
    }

    /// <summary>
    /// Registers the Reprint Labels module: the dedicated per-module reprint contracts/services
    /// consumed by the Reprint pages, plus the Reprint view models and views.
    /// </summary>
    private static IServiceCollection AddReprintModule(this IServiceCollection services)
    {
        // The batch handoff is a session-wide holder, so it is a singleton: a second save replaces
        // the first, and the app restart empties it.
        services.AddSingleton<
            MTM_Receiving_Application.Module_Core.Contracts.Services.IService_ReprintBatchHandoff,
            MTM_Receiving_Application.Module_Core.Services.Service_ReprintBatchHandoff
        >();
        services.AddSingleton<
            MTM_Receiving_Application.Module_Receiving.Contracts.IService_Reprint_Receiving,
            MTM_Receiving_Application.Module_Receiving.Services.Service_Reprint_Receiving
        >();
        services.AddSingleton<
            MTM_Receiving_Application.Module_Dunnage.Contracts.IService_Reprint_Dunnage,
            MTM_Receiving_Application.Module_Dunnage.Services.Service_Reprint_Dunnage
        >();
        services.AddSingleton<
            MTM_Receiving_Application.Module_Volvo.Contracts.IService_Reprint_Volvo,
            MTM_Receiving_Application.Module_Volvo.Services.Service_Reprint_Volvo
        >();

        services.AddTransient<MTM_Receiving_Application.Module_Reprint.ViewModels.ViewModel_Reprint_Main>();
        services.AddTransient<MTM_Receiving_Application.Module_Reprint.ViewModels.ViewModel_Reprint_Receiving>();
        services.AddTransient<MTM_Receiving_Application.Module_Reprint.ViewModels.ViewModel_Reprint_Dunnage>();
        services.AddTransient<MTM_Receiving_Application.Module_Reprint.ViewModels.ViewModel_Reprint_Volvo>();

        services.AddTransient<MTM_Receiving_Application.Module_Reprint.Views.View_Reprint_Main>();

        return services;
    }

    /// <summary>
    /// Registers Scanner module services, view models, and views.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    private static IServiceCollection AddScannerModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        services.AddSingleton(_ => new Dao_ScannerBatchSession(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ScannerBatchItem(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ScannerProfile(mySqlConnectionString));

        services.AddSingleton<IService_ScannerNavigation, Service_ScannerNavigation>();
        services.AddSingleton<IService_ScannerWorkflow, Service_ScannerWorkflow>();
        services.AddSingleton<IService_ScannerValidation, Service_ScannerValidation>();
        services.AddSingleton<IService_ScannerInputEngine, Service_ScannerInputEngine>();
        services.AddSingleton<IService_ScannerHotkey, Service_ScannerHotkey>();
        services.AddSingleton<IService_ScannerExecution, Service_ScannerExecution>();
        services.AddSingleton<IService_ScannerAccessPolicy, Service_ScannerAccessPolicy>();

        services.AddTransient<ViewModel_Scanner_Main>();
        services.AddTransient<ViewModel_Scanner_Workbench>();
        services.AddTransient<ViewModel_Scanner_Settings>();

        services.AddTransient<Module_Scanner.Views.View_Scanner_Main>();
        services.AddTransient<Module_Scanner.Views.View_Scanner_Workbench>();
        services.AddTransient<Module_Scanner.Views.View_Scanner_Settings>();

        return services;
    }

    /// <summary>
    /// Registers Receiving module services, DAOs, and ViewModels.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <exception cref="InvalidOperationException"></exception>
    private static IServiceCollection AddReceivingModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // DAOs (Singleton - Stateless data access objects)
        services.AddSingleton(_ => new Dao_ReceivingLoad(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ReceivingLabelData(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ReceivingLine(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_PackageTypePreference(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_QualityHold(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ReceivingNonPOEntry(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ReceivingVendorVariable(mySqlConnectionString));

        // Services (Singleton - Stateless business logic)
        services.AddSingleton<IService_MySQL_Receiving, Service_MySQL_Receiving>();
        services.AddSingleton<IService_MySQL_ReceivingLine, Service_MySQL_ReceivingLine>();
        services.AddSingleton<IService_MySQL_PackagePreferences>(
            _ => new Service_MySQL_PackagePreferences(mySqlConnectionString)
        );
        services.AddSingleton<IService_MySQL_QualityHold, Service_MySQL_QualityHold>();
        services.AddSingleton<IService_MySQL_ReceivingVendorVariable, Service_MySQL_ReceivingVendorVariable>();
        services.AddSingleton<IService_QualityHoldWarning, Service_QualityHoldWarning>();
        services.AddSingleton<IService_SessionManager>(sp =>
        {
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_SessionManager(logger);
        });
        services.AddSingleton<IService_ReceivingLabelData>(sp =>
        {
            var sessionManager = sp.GetRequiredService<IService_UserSessionManager>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            var settingsCore = sp.GetRequiredService<IService_SettingsCoreFacade>();
            return new Service_ReceivingLabelData(sessionManager, logger, settingsCore);
        });
        services.AddSingleton<IService_ReceivingValidation, Service_ReceivingValidation>();
        services.AddSingleton<
            IService_ReceivingPackageEstimate,
            Service_ReceivingPackageEstimate
        >();
        services.AddSingleton<IService_ReceivingWorkflow, Service_ReceivingWorkflow>();
        services.AddSingleton<
            IService_ReceivingLocationReconciliation,
            Service_ReceivingLocationReconciliation
        >();
        services.AddTransient<IService_Pagination, Service_Pagination>();

        // Settings
        services.AddSingleton<
            Module_Receiving.Contracts.IService_ReceivingSettings,
            Module_Receiving.Services.Service_ReceivingSettings
        >();
        services.AddSingleton<
            Module_Receiving.Contracts.IService_ReceivingLabelPathResolver,
            Module_Receiving.Services.Service_ReceivingLabelPathResolver
        >();
        services.AddSingleton<IService_ReceivingShortcuts, Service_ReceivingShortcuts>();

        // ViewModels (Transient - Per-view instances with state)
        services.AddTransient<ViewModel_Receiving_Workflow>();
        services.AddTransient<ViewModel_Receiving_ManualEntry>();
        services.AddTransient<ViewModel_Receiving_EditMode>();
        services.AddTransient<ViewModel_Receiving_POEntry>();
        services.AddTransient<ViewModel_Receiving_ReceiverSelection>();
        services.AddTransient<ViewModel_Receiving_PartSelection>();
        services.AddTransient<ViewModel_Receiving_LoadEntry>();
        services.AddTransient<ViewModel_Receiving_WeightQuantity>();
        services.AddTransient<ViewModel_Receiving_HeatLot>();
        services.AddTransient<ViewModel_Receiving_PackageType>();
        services.AddTransient<ViewModel_Receiving_Review>();
        services.AddTransient<ViewModel_Receiving_LotCodeCards>();

        // Views (Transient - Per-navigation instances)
        services.AddTransient<Module_Receiving.Views.View_Receiving_Workflow>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_ManualEntry>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_EditMode>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_POEntry>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_ReceiverSelection>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_PartSelection>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_LoadEntry>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_WeightQuantity>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_HeatLot>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_PackageType>();
        services.AddTransient<Module_Receiving.Views.View_Receiving_Review>();

        // A window cannot be shown twice, so the card window is built fresh, with a fresh view model, for
        // each run.
        services.AddTransient<Func<Module_Receiving.Views.View_Receiving_LotCodeCardsWindow>>(provider =>
            () =>
                new Module_Receiving.Views.View_Receiving_LotCodeCardsWindow(
                    provider.GetRequiredService<ViewModel_Receiving_LotCodeCards>()
                )
        );

        return services;
    }

    /// <summary>
    /// Registers Dunnage module services, DAOs, and ViewModels.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <exception cref="InvalidOperationException"></exception>
    private static IServiceCollection AddDunnageModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // DAOs (Singleton - Stateless data access)
        services.AddSingleton(_ => new Dao_DunnageLoad(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageLabelData(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageType(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnagePart(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageQuantityType(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_InventoriedDunnage(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageCustomField(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageUserPreference(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageNonPOEntry(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_DunnageNoLabelPart(mySqlConnectionString));

        // Services
        services.AddTransient<IService_MySQL_Dunnage, Service_MySQL_Dunnage>();
        services.AddSingleton<IService_DunnageImageStorage, Service_DunnageImageStorage>();
        services.AddSingleton<IService_DunnageSettings, Service_DunnageSettings>();
        services.AddSingleton<
            Module_Dunnage.Contracts.IService_DunnageUserLabelSettings,
            Module_Dunnage.Services.Service_DunnageUserLabelSettings
        >();
        services.AddSingleton<IService_DunnageShortcuts, Service_DunnageShortcuts>();
        services.AddSingleton<IService_DunnageWorkflow, Service_DunnageWorkflow>();

        // ViewModels (Transient)
        services.AddTransient<ViewModel_Dunnage_WorkFlowViewModel>();
        services.AddTransient<ViewModel_dunnage_typeselection>();
        services.AddTransient<ViewModel_Dunnage_PartSelection>();
        services.AddTransient<ViewModel_Dunnage_QuantityEntry>();
        services.AddTransient<ViewModel_Dunnage_DetailsEntry>();
        services.AddTransient<ViewModel_Dunnage_Review>();
        services.AddTransient<ViewModel_Dunnage_EditMode>();
        services.AddTransient<ViewModel_Dunnage_QuickAddTypeDialog>();
        services.AddTransient<ViewModel_Dunnage_ImagePartSearchDialog>();
        services.AddTransient<ViewModel_Dunnage_PartInfoModal>();
        services.AddTransient<ViewModel_Dunnage_MiniPartLabels>();
        services.AddTransient<Func<Module_Dunnage.Views.View_Dunnage_MiniPartLabelsWindow>>(provider =>
            () =>
                new Module_Dunnage.Views.View_Dunnage_MiniPartLabelsWindow(
                    provider.GetRequiredService<ViewModel_Dunnage_MiniPartLabels>()
                )
        );

        // Views (Transient - Per-navigation instances)
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_WorkflowView>();
        services.AddTransient<Module_Dunnage.Views.View_dunnage_typeselectionView>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_PartSelectionView>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_QuantityEntryView>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_DetailsEntryView>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_ReviewView>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_EditModeView>();

        // Dialogs (Transient - Created on demand)
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_Dialog_AddMultipleRowsDialog>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_Dialog_NonPOEntry>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_QuickAddTypeDialog>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_QuickAddPartDialog>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_Dialog_ImagePartSearch>();
        services.AddTransient<Module_Dunnage.Views.View_Dunnage_Dialog_PartInfoModal>();

        return services;
    }

    /// <summary>
    /// Registers Volvo module services, DAOs, and ViewModels.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <exception cref="InvalidOperationException"></exception>
    private static IServiceCollection AddVolvoModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // DAOs (Singleton)
        services.AddSingleton(_ => new Dao_VolvoShipment(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_VolvoShipmentLine(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_VolvoPart(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_VolvoPartComponent(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_VolvoSettings(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_VolvoRecipientSettings(mySqlConnectionString));
        services.AddSingleton<IDao_VolvoLabelHistory>(_ => new Dao_VolvoLabelHistory(
            mySqlConnectionString
        ));
        services.AddSingleton<IDao_VolvoGeneratedLabelData>(_ => new Dao_VolvoGeneratedLabelData(
            mySqlConnectionString
        ));

        // Services (Singleton)
        services.AddSingleton<IService_VolvoAuthorization>(sp =>
        {
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            var sessionManager = sp.GetRequiredService<IService_UserSessionManager>();
            var userPrivileges = sp.GetRequiredService<IService_UserPrivileges>();
            return new Service_VolvoAuthorization(logger, sessionManager, userPrivileges);
        });
        services.AddSingleton<IService_VolvoRecipientSettings, Service_VolvoRecipientSettings>();
        services.AddSingleton<IService_VolvoSettings, Service_VolvoSettings>();

        // ViewModels (Transient)
        services.AddTransient<Module_Volvo.ViewModels.ViewModel_Volvo_ShipmentEntry>();
        services.AddTransient<Module_Volvo.ViewModels.ViewModel_Volvo_History>();
        services.AddTransient<Module_Volvo.ViewModels.ViewModel_Volvo_EmailPreviewDialog>();
        services.AddTransient<Module_Volvo.ViewModels.ViewModel_Volvo_ShipmentHistoryDetailDialog>();
        services.AddTransient<Module_Volvo.ViewModels.ViewModel_Volvo_GeneratedLabelDataDialog>();

        // Views (Transient - Per-navigation instances)
        services.AddTransient<Module_Volvo.Views.View_Volvo_ShipmentEntry>();
        services.AddTransient<Module_Volvo.Views.View_Volvo_History>();
        services.AddTransient<Module_Volvo.Views.View_Volvo_EmailPreviewDialog>();
        services.AddTransient<Module_Volvo.Views.View_Volvo_ShipmentHistoryDetailDialog>();
        services.AddTransient<Module_Volvo.Views.View_Volvo_ShipmentHistoryDetailWindow>();
        services.AddTransient<Module_Volvo.Views.View_Volvo_GeneratedLabelDataDialog>();

        // Dialogs (Transient - Created on demand)
        services.AddTransient<Module_Volvo.Views.VolvoShipmentEditDialog>();

        return services;
    }

    /// <summary>
    /// Registers Reporting module services, DAOs, and ViewModels.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <exception cref="InvalidOperationException"></exception>
    private static IServiceCollection AddReportingModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // DAOs (Singleton)
        services.AddSingleton(_ => new Dao_Reporting(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_ReportingRecipientSettings(mySqlConnectionString));

        // Services (Singleton)
        services.AddSingleton<IService_ReportingDunnageImages, Service_ReportingDunnageImages>();
        services.AddSingleton<IService_Reporting>(sp =>
        {
            var dao = sp.GetRequiredService<Dao_Reporting>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            var receivingSettings = sp.GetRequiredService<IService_ReceivingSettings>();
            var dunnageImages = sp.GetRequiredService<IService_ReportingDunnageImages>();
            return new Service_Reporting(dao, logger, receivingSettings, dunnageImages);
        });
        services.AddSingleton<IService_ReportingClipboard, Service_ReportingClipboard>();
        services.AddSingleton<IService_ReportingSettings, Service_ReportingSettings>();
        services.AddSingleton<IService_ReportingPdf, Service_ReportingPdf>();
        services.AddSingleton<IService_ReportingOutput, Service_ReportingOutput>();
        services.AddSingleton<
            IService_ReportingRecipientSettings,
            Service_ReportingRecipientSettings
        >();

        // ViewModels (Singleton - Preserve report selection state across preview navigation)
        services.AddSingleton<ViewModel_Reporting_Main>();

        // Views (Transient - Per-navigation instances)
        services.AddTransient<Module_Reporting.Views.View_Reporting_Main>();
        services.AddTransient<Module_Reporting.Views.View_Reporting_PreviewPage>();

        return services;
    }

    /// <summary>
    /// Registers Settings module services, DAOs, and ViewModels.
    /// Includes core settings infrastructure and all feature-specific settings pages.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    /// <exception cref="InvalidOperationException"></exception>
    private static IServiceCollection AddSettingsModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // Settings Core DAOs (Singleton)
        services.AddSingleton(_ => new Dao_SettingsCoreSystem(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_SettingsCoreUser(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_SettingsCoreAudit(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_SettingsCoreRoles(mySqlConnectionString));
        services.AddSingleton(_ => new Dao_SettingsCoreUserRoles(mySqlConnectionString));
        // Settings Core Services (Singleton - Application-wide settings infrastructure)
        services.AddSingleton<ISettingsManifestProvider, Service_SettingsManifestProvider>();
        services.AddSingleton<ISettingsMetadataRegistry, Service_SettingsMetadataRegistry>();
        services.AddSingleton<ISettingsCache, Service_SettingsCache>();
        services.AddSingleton<ISettingsRowSnapshot, Service_SettingsRowSnapshot>();
        services.AddSingleton<ISettingsEncryptionService, Service_SettingsEncryptionService>();
        services.AddSingleton<IService_SettingsCoreFacade, Service_SettingsCoreFacade>();
        services.AddSingleton<IService_ViewModelRegistry, Service_ViewModelRegistry>();
        services.AddSingleton<IService_SettingsPagination, Service_SettingsPagination>();
        services.AddSingleton<IService_UserPreferences, Service_UserPreferences>();
        services.AddSingleton<IService_SettingsErrorHandler, Service_SettingsErrorHandler>();
        services.AddSingleton<IService_SettingsUserLabelButtons, Service_SettingsUserLabelButtons>();
        services.AddSingleton<IService_SettingsUserDirectory, Service_SettingsUserDirectory>();
        services.AddSingleton<
            IService_SettingsLabelPathResolver,
            Service_SettingsLabelPathResolver
        >();
        services.AddSingleton<IService_SettingsUserValues, Service_SettingsUserValues>();

        // Per-user LabelView template paths, used by each module's Label Files settings page
        services.AddSingleton<
            Module_Receiving.Contracts.IService_ReceivingUserLabelSettings,
            Module_Receiving.Services.Service_ReceivingUserLabelSettings
        >();
        services.AddSingleton<
            Module_Volvo.Contracts.IService_VolvoUserLabelSettings,
            Module_Volvo.Services.Service_VolvoUserLabelSettings
        >();

        // Database Config: per-PC MySQL target selection for testing
        services.AddSingleton<IService_DatabaseTargetManager, Service_DatabaseTargetManager>();

        // Receiving welded part numbers (shares settings_weldedcoils with the Extra Tools tool)
        services.AddSingleton(_ => new Module_Settings.Receiving.Data.Dao_Settings_ReceivingWeldedParts(
            mySqlConnectionString
        ));
        services.AddSingleton<
            Module_Settings.Receiving.Contracts.IService_Settings_ReceivingWeldedParts
        >(sp =>
        {
            var dao = sp.GetRequiredService<
                Module_Settings.Receiving.Data.Dao_Settings_ReceivingWeldedParts
            >();
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Module_Settings.Receiving.Services.Service_Settings_ReceivingWeldedParts(
                dao,
                inforVisual,
                logger
            );
        });

        // Settings ViewModels (Transient - Per-settings-page instances)
        RegisterSettingsViewModels(services);

        return services;
    }

    /// <summary>
    /// Registers all settings ViewModels for navigation hubs and feature pages.
    /// </summary>
    /// <param name="services"></param>
    private static void RegisterSettingsViewModels(IServiceCollection services)
    {
        // Core Settings
        services.AddTransient<ViewModel_SettingsWindow>();
        services.AddTransient<ViewModel_Settings_System>();
        services.AddTransient<ViewModel_Settings_Users>();
        services.AddTransient<ViewModel_Settings_Theme>();
        services.AddTransient<ViewModel_Settings_SearchPreferences>();
        services.AddTransient<ViewModel_Settings_SharedPaths>();
        services.AddTransient<ViewModel_Settings_LabelViewExecutable>();
        services.AddTransient<ViewModel_Settings_MaterialAvailabilityBoardFields>();
        services.AddTransient<ViewModel_Settings_LotMarking>();
        services.AddTransient<ViewModel_Settings_DatabaseConfig>();
        services.AddTransient<ViewModel_Settings_ScannerAccess>();
        services.AddTransient<ViewModel_Settings_Printing>();

        // Navigation Hubs
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_CategoryHub>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_CategoryHub>();
        services.AddTransient<Module_Settings.Reporting.ViewModels.ViewModel_Settings_Reporting_NavigationHub>();
        services.AddTransient<Module_Settings.Volvo.ViewModels.ViewModel_Settings_Volvo_NavigationHub>();
        services.AddTransient<Module_Settings.Reporting.ViewModels.ViewModel_Settings_Reporting_EmailRecipients>();
        services.AddTransient<Module_Settings.Reporting.ViewModels.ViewModel_Settings_Reporting_PdfOutput>();
        services.AddTransient<Module_Settings.Volvo.ViewModels.ViewModel_Settings_Volvo_EmailRecipients>();

        // Receiving Settings Pages
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_EntryDefaults>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_ValidationRules>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_PartFormatting>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_WorkflowDefaults>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_KeyboardShortcuts>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_VendorVariables>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_WeldedParts>();
        services.AddTransient<Module_Settings.Receiving.ViewModels.ViewModel_Settings_Receiving_LabelPaths>();

        // Dunnage Settings Pages
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_PersonalDefaults>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_ImageAssets>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_ImagePresentation>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_WorkflowVisuals>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_KeyboardShortcuts>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_LabelPaths>();
        services.AddTransient<Module_Settings.Dunnage.ViewModels.ViewModel_Settings_Dunnage_WaitlistNames>();

        // Reporting Settings Pages
        services.AddTransient<Module_Settings.Reporting.Views.View_Settings_Reporting_EmailRecipients>();
        services.AddTransient<Module_Settings.Reporting.Views.View_Settings_Reporting_PdfOutput>();
        // Volvo Settings Pages
        services.AddTransient<Module_Settings.Volvo.ViewModels.ViewModel_Settings_Volvo_PartCatalog>();
        services.AddTransient<Module_Settings.Volvo.ViewModels.ViewModel_Settings_Volvo_EmailRecipients>();
        services.AddTransient<Module_Settings.Volvo.ViewModels.ViewModel_Settings_Volvo_LabelPaths>();

        // Settings Views (Transient - Per-view instances with constructor DI)
        RegisterSettingsViews(services);
    }

    /// <summary>
    /// Registers all settings Views with dependency injection support.
    /// Views are registered as Transient since they are created fresh for each navigation.
    /// </summary>
    /// <param name="services"></param>
    private static void RegisterSettingsViews(IServiceCollection services)
    {
        // Core Settings Views
        services.AddTransient<Module_Settings.Core.Views.View_Settings_CoreWindow>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_CoreNavigationHub>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_System>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_SharedPaths>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_LabelViewExecutable>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_Users>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_Theme>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_SearchPreferences>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_MaterialAvailabilityBoardFields>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_LotMarking>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_DatabaseConfig>();
        services.AddTransient<Module_Settings.Core.Views.View_Settings_ScannerAccess>();

        // Reporting Settings Views
        services.AddTransient<Module_Settings.Reporting.Views.View_Settings_Reporting_NavigationHub>();
        services.AddTransient<Module_Settings.Reporting.Views.View_Settings_Reporting_EmailRecipients>();
        services.AddTransient<Module_Settings.Reporting.Views.View_Settings_Reporting_PdfOutput>();

        // Dunnage Settings Views
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_CategoryHub>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_PersonalDefaults>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_ImageAssets>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_ImagePresentation>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_WorkflowVisuals>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_KeyboardShortcuts>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_LabelPaths>();
        services.AddTransient<Module_Settings.Dunnage.Views.View_Settings_Dunnage_WaitlistNames>();

        // Receiving Settings Views
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_CategoryHub>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_EntryDefaults>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_ValidationRules>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_PartFormatting>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_WorkflowDefaults>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_KeyboardShortcuts>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_VendorVariables>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_WeldedParts>();
        services.AddTransient<Module_Settings.Receiving.Views.View_Settings_Receiving_LabelPaths>();

        // Volvo Settings Views
        services.AddTransient<Module_Settings.Volvo.Views.View_Settings_Volvo_NavigationHub>();
        services.AddTransient<Module_Settings.Volvo.Views.View_Settings_Volvo_PartCatalog>();
        services.AddTransient<Module_Settings.Volvo.Views.View_Settings_Volvo_EmailRecipients>();
        services.AddTransient<Module_Settings.Volvo.Views.View_Settings_Volvo_LabelPaths>();
    }

    /// <summary>
    /// Registers shared module ViewModels and services used across the application.
    /// </summary>
    /// <param name="services"></param>
    /// <param name="configuration"></param>
    private static IServiceCollection AddSharedModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // Shared master label persistence, shared by Receiving, Dunnage and Volvo.
        services.AddSingleton<IDao_MasterLabelData>(_ => new Module_Core.Data.Dao_MasterLabelData(
            mySqlConnectionString
        ));
        services.AddSingleton<IService_MasterLabelData, Service_MasterLabelData>();
        services.AddSingleton<IService_SettingsLabelPathResolver, Service_SettingsLabelPathResolver>();

        // Startup Service (Transient - Per-startup execution)
        services.AddTransient<IService_OnStartup_AppLifecycle, Service_OnStartup_AppLifecycle>();

        // Shared typed lookup workflow (cross-module reusable Infor Visual validation pipeline)
        services.AddSingleton<ISharedLookupStrategy, Strategy_SharedPartNumberLookup>();
        services.AddSingleton<ISharedLookupStrategy, Strategy_SharedLocationLookup>();
        services.AddSingleton<IService_SharedLookupWorkflow, Service_SharedLookupWorkflow>();

        // Shared location-range expansion (used by Scanner and ShipRec Tools range searches)
        services.AddSingleton<IService_SharedLocationRange, Service_SharedLocationRange>();

        // Shared print stack: one settings store, one printer-capability owner, one validator and one
        // job logger for every print surface (FR-046).
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintSettings, Module_Shared.Services.Service_SharedPrintSettings>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrinterCapabilities, Module_Shared.Services.Service_SharedPrinterCapabilities>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedProgressStatus, Module_Shared.Services.Service_SharedProgressStatus>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintPreviewLauncher, Module_Shared.Services.Service_SharedPrintPreviewLauncher>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedHtmlPrinter, Module_Shared.Services.Service_SharedHtmlPrinter>();

        // The one print window a print control opens: a shell that shows the page the requester needs.
        services.AddSingleton<Module_Shared.Services.Service_SharedPrintJobValidator>();
        services.AddSingleton<Module_Shared.Services.Service_SharedPrintJobLogger>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintTestPage, Module_Shared.Services.Service_SharedPrintTestPage>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintExcelExporter, Module_Shared.Services.Service_SharedPrintExcelExporter>();
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintPdf, Module_Shared.Services.Service_SharedPrintPdf>();

        // The startup check the shell runs before the first print: which print types still have no printer.
        services.AddSingleton<Module_Shared.Contracts.IService_SharedPrintSetupReadiness, Module_Shared.Services.Service_SharedPrintSetupReadiness>();

        // The shared custom tooltip: a themed tooltip card in place of the platform default.
        services.AddSingleton<Module_Shared.Contracts.IService_SharedTooltip, Module_Shared.Services.Service_SharedTooltip>();

        // Shared ViewModels (Transient)
        services.AddTransient<ViewModel_Shared_MainWindow>();
        services.AddTransient<ViewModel_Shared_InforVisualCacheNotice>();
        services.AddTransient<ViewModel_Shared_VersionStatus>();
        services.AddTransient<ViewModel_Shared_SplashScreen>();
        services.AddTransient<ViewModel_Shared_SharedTerminalLogin>();
        services.AddTransient<ViewModel_Shared_NewUserSetup>();
        services.AddTransient<ViewModel_Shared_HelpDialog>();
        services.AddTransient<ViewModel_Shared_ShellActionBar>();
        services.AddTransient<ViewModel_Shared_MasterLabelDialog>();
        services.AddTransient<ViewModel_Shared_PrintSavedLabels>();

        // Shared Views
        // MainWindow (Singleton - Only one main window instance)
        services.AddSingleton<MainWindow>();

        // Splash Screen (Transient - Created once per application startup)
        services.AddTransient<Module_Shared.Views.View_Shared_SplashScreenWindow>();

        // Shared Dialogs (Transient - Created on demand)
        services.AddTransient<Module_Shared.Views.View_Shared_HelpDialog>();
        services.AddTransient<Module_Shared.Views.View_Shared_SharedTerminalLoginDialog>();
        services.AddTransient<Module_Shared.Views.View_Shared_NewUserSetupDialog>();
        services.AddTransient<Module_Shared.Views.View_Shared_IconSelectorWindow>();
        services.AddTransient<Module_Shared.Views.View_Shared_MasterLabelDialog>();
        services.AddTransient<Func<Module_Shared.Views.View_Shared_MasterLabelDialog>>(provider =>
            () =>
                new Module_Shared.Views.View_Shared_MasterLabelDialog(
                    provider.GetRequiredService<ViewModel_Shared_MasterLabelDialog>()
                )
        );

        // A window cannot be shown twice, so a surface that opens on every press takes a factory and builds
        // a fresh window, with a fresh view model, each time.
        services.AddTransient<Func<Module_Shared.Views.View_Shared_PrintSavedLabelsDialog>>(provider =>
            () =>
                new Module_Shared.Views.View_Shared_PrintSavedLabelsDialog(
                    provider.GetRequiredService<ViewModel_Shared_PrintSavedLabels>()
                )
        );

        return services;
    }

    /// <summary>
    /// Registers ShipRec Tools module services, DAOs, ViewModels, and Views.
    /// Uses the InforVisual connection string for read-only Infor Visual queries.
    /// </summary>
    /// <param name="services">The service collection to add services to.</param>
    /// <param name="configuration">The application configuration.</param>
    private static IServiceCollection AddShipRecToolsModule(
        this IServiceCollection services,
        IConfiguration configuration
    )
    {
        var mySqlConnectionString =
            configuration.GetConnectionString("MySql")
            ?? throw new InvalidOperationException("MySql connection string not found");

        // Welded Coils tool: DAO, service, ViewModel, and View.
        services.AddSingleton(_ => new Dao_Tool_WeldedCoil(mySqlConnectionString));
        services.AddSingleton<IService_Tool_WeldedCoils>(sp =>
        {
            var dao = sp.GetRequiredService<Dao_Tool_WeldedCoil>();
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_WeldedCoils(dao, inforVisual, logger);
        });

        // Heat / Lot Management tool: DAO and service.
        services.AddSingleton(_ => new Dao_Tool_LotMarking(mySqlConnectionString));
        services.AddSingleton<IService_Tool_LotMarking>(sp =>
        {
            var dao = sp.GetRequiredService<Dao_Tool_LotMarking>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            var settings = sp.GetRequiredService<IService_ShipRecToolsSettings>();
            var searchTokenService = sp.GetRequiredService<IService_SearchTokenService>();
            return new Service_Tool_LotMarking(dao, logger, settings, searchTokenService);
        });

        // Services (Singleton)
        services.AddSingleton<IService_ShipRecTools_Navigation, Service_ShipRecTools_Navigation>();
        services.AddSingleton<IService_Tool_OutsideServiceHistory>(sp =>
        {
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_OutsideServiceHistory(inforVisual, logger);
        });
        // Material Availability Board: read-only Infor Visual data plus MySQL receipt counts.
        services.AddSingleton(_ => new Dao_Tool_MaterialAvailabilityReceipts(mySqlConnectionString));
        services.AddSingleton<IService_Tool_MaterialAvailabilityBoard>(sp =>
        {
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            var receiptsDao = sp.GetRequiredService<Dao_Tool_MaterialAvailabilityReceipts>();
            return new Service_Tool_MaterialAvailabilityBoard(inforVisual, logger, receiptsDao);
        });
        services.AddSingleton<IService_Tool_POLineSpecSearch>(sp =>
        {
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_POLineSpecSearch(inforVisual, logger);
        });
        services.AddSingleton<IService_Tool_DunnageBook>(sp =>
        {
            var dunnage = sp.GetRequiredService<IService_MySQL_Dunnage>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_DunnageBook(dunnage, logger);
        });
        services.AddSingleton<IService_Tool_ReceivingAnalytics>(sp =>
        {
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_ReceivingAnalytics(inforVisual, logger);
        });
        services.AddSingleton(_ => new Dao_Tool_ReceivingAnalyticsApp(mySqlConnectionString));
        services.AddSingleton<IService_Tool_ReceivingAnalyticsApp>(sp =>
        {
            var dao = sp.GetRequiredService<Dao_Tool_ReceivingAnalyticsApp>();
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_ReceivingAnalyticsApp(dao, inforVisual, logger);
        });
        services.AddSingleton<IService_Tool_DeliverySchedule>(sp =>
        {
            var inforVisual = sp.GetRequiredService<IService_InforVisual>();
            var logger = sp.GetRequiredService<IService_LoggingUtility>();
            return new Service_Tool_DeliverySchedule(inforVisual, logger);
        });
        services.AddSingleton<IService_ShipRecToolsSettings, Service_ShipRecToolsSettings>();

        // ViewModels (Transient - Per-navigation instances)
        services.AddTransient<ViewModel_ShipRecTools_Main>();
        services.AddTransient<ViewModel_ShipRecTools_ToolSelection>();
        services.AddTransient<ViewModel_Tool_OutsideServiceHistory>();
        services.AddTransient<ViewModel_Tool_MaterialAvailabilityBoard>();
        services.AddTransient<ViewModel_Tool_POLineSpecSearch>();
        services.AddTransient<ViewModel_Tool_DunnageBook>();
        services.AddTransient<ViewModel_Tool_WeldedCoils>();
        services.AddTransient<ViewModel_Tool_ReceivingAnalytics>();
        services.AddTransient<ViewModel_Tool_ReceivingAnalyticsApp>();
        services.AddTransient<ViewModel_Tool_ReceivingAnalyticsTopDays>();
        services.AddTransient<ViewModel_Tool_DeliverySchedule>();
        services.AddTransient<ViewModel_Tool_LotMarking>();

        // Views (Transient - Per-navigation instances)
        services.AddTransient<Module_ShipRec_Tools.Views.View_ShipRecTools_Main>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_ShipRecTools_ToolSelection>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_OutsideServiceHistory>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_MaterialAvailabilityBoard>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_POLineSpecSearch>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_DunnageBook>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_WeldedCoils>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_ReceivingAnalytics>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_ReceivingAnalyticsApp>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_ReceivingAnalyticsTopDays>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_DeliverySchedule>();
        services.AddTransient<Module_ShipRec_Tools.Views.View_Tool_LotMarking>();

        return services;
    }
}
