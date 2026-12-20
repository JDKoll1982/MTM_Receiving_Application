# Mock Service Admin Tooling & UI Enhancements — Request Brief (for prompt refinement)

Status: **REQUEST ONLY — NOTHING IN THIS DOCUMENT HAS BEEN IMPLEMENTED YET.**
Purpose: this file records what the user asked for, the verified app references and file
locations behind it, and the open questions to settle before any code is written. It is a
working document to hand to Claude (or another reviewer) to sharpen into a better
implementation prompt and add anything the user missed.

Created: 2026-12-20
Requested by: repository owner (MTM Receiving Application)

---

## 1. What the user is asking for (original request, restated)

Across the three MTM applications — MTM Receiving Application, MTM Waitlist, and MTM WIP —
and the shared mock service:

1. **Look at how the mock service is currently implemented and how MTM_WIP and MTM_Waitlist
   (the sibling repositories under `C:\Users\jkoll\source\repos`) use it.**
2. **Admin/developer-only settings panel entry — identical across all three apps — that can
   trigger a "mock update" for all apps at once and for each app individually.**
   - The entry must exist in all three applications.
   - It must be the same experience/wording/placement in each app (same among all 3).
   - It must be restricted to admin and developer users.
   - One action updates everything ("all apps at once"); separate actions update one app at a
     time.
3. **Validate the SQL backup for each database the mock service backs up:**
   - confirm each backup is done efficiently, and
   - confirm it correctly backs up the proper database elements.
4. **Create mockups for beautifying the mock service's UI**, including adding features not yet
   implemented that would assist admins with everyday diagnostic tasks.
5. **Do not implement any of 1–4 yet.** First produce the prompt/brief (this document) so the
   user can have it improved before work starts.

Corollary: no code changes, no database changes, no deployment in this pass. This pass delivers
only this Markdown file.

---

## 2. Repositories and current state

All three repositories are sibling checkouts under `C:\Users\jkoll\source\repos\`.

| Repository | Path | Branch / HEAD at 2026-12-20 | Notes |
| --- | --- | --- | --- |
| MTM Receiving Application | `C:\Users\jkoll\source\repos\MTM_Receiving_Application` | `024-database-full-snapshot-clone`, HEAD `6074562f` + uncommitted Phase 8 cache-notice work | Conventions: `.github/copilot-instructions.md`, `AGENTS.md`. Guard tests: `MTM_Receiving_Application.Tests/Unit/Conventions/ConventionGuardTests.cs`. |
| MTM Waitlist | `C:\Users\jkoll\source\repos\MTM_Waitlist` | `master`, HEAD `1165d44b` + uncommitted log-fix work (2026-12-20) | Owns the mock service and the `MTM_Waitlist.Mock` library. |
| MTM WIP | `C:\Users\jkoll\source\repos\MTM_WIP` | `master`, HEAD `8201656` + a pre-existing unstaged `Directory.Build.props` change | Uses only the read-only `/api/visual` HTTP surface today; no refresh client. |

Shared MySQL server: `172.16.1.104:3306` (hostname `V-MTMFG-5`, MySQL 8.0.46).
Local development server: `127.0.0.1:3306`.

Recent context (2026-12-19/20):
- 45-shape cache catalog deployed to `mtm_mock` on 172.16.1.104 (13 Waitlist-origin shapes +
  31 Receiving shapes + 3 Reconciliation shapes). 91 tables, 92 routines.
- A refresh cycle on the plant host logged `Succeeded=24, Skipped=3, Failed=18`
  (`X:\Software Development\service_daily_2026_12_20.jsonl`). Fixes were made to the Waitlist
  working tree (date serialization, column widths, population SQL, catalog `VendorCode`,
  300 s refresh command timeout, `max_allowed_packet` persisted to 256 MB on 172.16.1.104).
  The service host still needs the republished binary deployed.
- The mock service is installed on the MySQL/Infor Visual host (`172.16.1.104`), not on
  workstations. Workstations call its HTTP API and/or read `mtm_mock` directly.

---

## 3. Verified architecture reference (what exists today)

### 3.1 Mock service host — `MTM_Waitlist\MTM_Waitlist.Mock.Service\`

- **Entry / tray app:** `App.xaml(.cs)`; `Views\ServiceShellWindow.xaml(.cs)` (NavigationView
  with `Status` and `WIP query` destinations; settings gear in the pane footer; title-bar
  search box; WinUI 3, WinUIEx, CommunityToolkit.WinUI.Controls.SettingsControls).
- **HTTP API (waitlist/ops surface)** — `Api\ServiceApiEndpoints.cs`:
  - `POST /api/refresh` body `{ "shapeKeys": [...] }` (omitted/empty = all enabled shapes)
  - `GET /api/status`
  - `POST /api/backup` body `{ "store": "<database>" }`
  - `GET /api/backups?store=<database>`
  - `POST /api/restore` is deliberately **not** routed (restore is a local UI action only).
- **HTTP API (MTM WIP query surface)** — `Api\VisualQueryEndpoints.cs`,
  `Api\VisualQueryContracts.cs`, `Api\VisualQueryFixtures.cs`:
  - `GET /api/visual/connection`, `/api/visual/values/{kind}`, `/api/visual/table/{shape}`,
    `/api/visual/coil-flatstock`, `/api/visual/receiving-analytics`
  - Disabled on the host by env var `MTM_WIP_QUERY_SURFACE=off|false|0|no`.
  - **Important gap:** the payloads are currently **fixture data** (`MOCK-*` values) in
    `VisualQueryFixtures.cs`; they are not yet backed by the `mtm_mock` mirror. The WIP comment
    says filling them from the mirrored cache is a later change.
- **Authorization** — `Api\ServiceOperatorAuthenticationHandler.cs`, `Api\ServiceOperatorRoles.cs`:
  - Caller presents its application user name in header `X-MTM-Mock-User`.
  - Service resolves the permission `permission.cache.refresh_api` for that user name against the
    **mtm_waitlist** store (`mtm_waitlist.core_users_profiles`, `auth_roles_assignments`,
    `auth_roles_catalog`). Fails closed.
  - Roles that hold the permission today (seed data,
    `Database\Seeds\Migrate\seed_permission_role_baselines\create.sql`): `developer`,
    `it_department`, `plant_manager`. The settings-side permission
    `permission.settings.cache_refresh` admits the same three roles (a documented subset rule).
- **Host binding:** `Models\ApiSettings.cs` — default `BindAddress = 0.0.0.0`, `Port = 5760`.
  `Services\ServiceApiHost.cs` builds and binds Kestrel; a bind failure is reported, not fatal.
- **Operations facade:** `Services\ServiceApiOperations.cs` — `RunRefreshAsync`, `GetStatusAsync`,
  `RunBackupAsync`, `ListBackups`.
- **Refresh pipeline:**
  - `Services\RefreshEngine.cs` (per-shape refresh, outcome classification), `Models\RefreshRunOutcome.cs`
    (Pending, Running, Succeeded, SkippedSourceUnreachable, FailedSchemaMismatch, FailedLoad, FailedUnknown),
    `Services\RefreshRunRecordRecorder.cs`, `Services\RefreshRunRecordStore.cs`,
    `Services\RunHistoryStore.cs` (file `run-history.jsonl`), `Models\RefreshRunRecord.cs`,
    `Models\RefreshRunTrigger.cs`.
  - `Services\RefreshShapeCatalogProvider.cs` (validates each shape's artifacts and mirror columns
    from `information_schema`), `Services\VisualShapeMetadataReader.cs`,
    `Services\VisualShapePayloadSource.cs`, `Services\MockMirrorRefreshWriter.cs`.
  - `Services\ServiceCapabilityProbe.cs` / `Contracts\IServiceCapabilityGate.cs` (host capability
    gating; e.g. skips refresh when Infor Visual is unreachable, disables unreachable store backups).
  - `Services\VisualShapeFreshnessReader.cs` (wraps `sp_visual_read_shape_freshness_get`).
- **Backup / restore:**
  - `Models\BackupStore.cs` — fixed set of four stores: `MtmWaitlist`,
    `MtmWipApplicationWinforms`, `MtmReceivingApplication`, `MtmMock`.
  - `Models\BackupStoreExtensions.cs` — maps to database names `mtm_waitlist`,
    `mtm_wip_application_winforms`, `mtm_receiving_application`, `mtm_mock`; also maps each store
    to its own connection-string environment variable.
  - `Models\BackupPolicy.cs` — per-store enable flag, `ScheduleLocalTime` (default 01:00),
    `RetentionCount` (default `ReliabilityCriteria.BackupRetentionCount`), `DestinationDirectory`,
    `LastRunUtc`, `LastOutcome`.
  - `Services\BackupScheduler.cs` — independent per-store schedule, no overlapping run per store.
  - `Services\BackupEngine.cs` — `BuildArguments` (around line 470) currently produces:
    `--defaults-extra-file=<opt>` (when a credentials file is supplied), `--host=<h>`, `--port=<p>`,
    `--user=<u>`, `--single-transaction`, `--routines`, `--databases`, `<database>`,
    `--result-file=<artifactPath>`. (No `--triggers`, `--events`, `--hex-blob`,
    `--set-gtid-purged`, `--quick`, `--no-tablespaces`, `--default-character-set` are passed
    explicitly today — triggers are on by default in mysqldump; events are not.) Safety-snapshot
    naming is `<db>_safety_<utc>.sql`; regular artifact is `<db>_<utc>.sql`.
  - `Services\BackupArtifactStore.cs`, `Models\BackupArtifact.cs`, `Models\BackupArtifactRow.cs`,
    `Models\BackupRunRecord.cs`, `Models\BackupRunOutcome.cs`, `Models\BackupStatusRow.cs`.
  - `Services\RestoreService.cs`, `Models\RestoreOutcome.cs`, `Models\RestoreOutcomeKind.cs`.
  - `Services\MySqlClientOptionFile.cs`, `Services\MySqlConnectionStringResolver.cs`.
- **Service configuration / state:**
  - `Models\ServiceConfiguration.cs` (RefreshInterval default 3 hours, AutoStartAtLogon default
    true, Api, VisualSource, MySqlConnection, Backup policies).
  - `Services\ServiceConfigurationStore.cs`; persisted at
    `%LOCALAPPDATA%\MTM_Waitlist.Mock.Service\service-configuration.json`.
  - App-data root `Services\ServicePaths.cs`: `%LOCALAPPDATA%\MTM_Waitlist.Mock.Service\` with
    `Logs\`, `backups\`, `refresh-run-records.json`, `run-history.jsonl`.
  - `Services\ServiceLog.cs` / `Services\ServiceFileLoggerProvider.cs`: durable daily JSONL log
    `Logs\service_daily_<yyyy_MM_dd>.jsonl`.
- **Service UI pages and view models:**
  - `Views\ServiceStatusPage.xaml(.cs)` + `ViewModels\ServiceStatusViewModel.cs` + row models
    `Models\ServiceSummaryRow.cs`, `Models\ShapeStatusRow.cs`, `Models\BackupStatusRow.cs` —
    summary rows, 45 shape rows (display name, description, enabled, last run, outcome, rows,
    freshness, validation error), backup rows (last run, outcome, artifact count, artifact path,
    next due).
  - `Views\ServiceSettingsPage.xaml(.cs)` + `ViewModels\ServiceSettingsViewModel.cs` +
    `ViewModels\ServiceSettingsGroupViewModel.cs` + `ViewModels\BackupStoreSettingsViewModel.cs`
    — collapsible groups: Refresh, API, Operator access, Visual, MySQL, Backup, Restore.
  - `Views\ServiceWipSurfacePage.xaml(.cs)` + `ViewModels\ServiceWipSurfaceViewModel.cs`.
  - Localization: `Strings\en-us\Resources.resw`.
- **Service tests:** `MTM_Waitlist\MTM_Waitlist.Tests\Module_Mock_Service\` (e.g.
  `ServiceApiTests.cs`, `ServiceApiSecurityTests.cs`, `ServiceApiContractShapeTests.cs`,
  `BackupRestoreTests.cs`, `BackupRetentionTests.cs`, `RefreshEngineTests.cs`,
  `RefreshShapeCatalogProviderTests.cs`, `ShapeAdditionNoDowntimeTests.cs`,
  `VisualQuerySurfaceTests.cs`, `VisualShapePayloadSourceTests.cs`, `ServiceSettingsSearchTests.cs`,
  `ServiceLogTests.cs`, `ServiceOperatorPermissionTests.cs`,
  `ServiceCapabilityEnforcementTests.cs`, `ServiceCapabilityGatingTests.cs`).
- **Deployment:** `MTM_Waitlist\docs\operations\operations-mock-service-deploy-and-run.md`,
  `operations-mock-service-install-script.md`, `deploy\install-mock-service.ps1`,
  `deploy\mock-service-control.ps1`, publish profile
  `Properties\PublishProfiles\win-x64-selfcontained.pubxml`.

### 3.2 Shape catalog — which shapes belong to which application

`MTM_Waitlist\MTM_Waitlist.Mock\Services\VisualReadShapeCatalog.cs` holds 45 `VisualReadShape`
entries. `MTM_Waitlist\MTM_Waitlist.Mock\Models\VisualReadShapeModule.cs` defines the modules:
`ModuleSetup`, `ModuleWaitlist`, `ModuleStartup`, `ModuleReceiving`, `ModuleReconciliation`.

- **MTM Waitlist-relevant shapes (13)** — modules `ModuleSetup`, `ModuleWaitlist`, `ModuleStartup`:
  `work_order_lookup`, `operation_sequences`, `subordinate_parts`, `inventory_locations`,
  `disposition_input`, `employee_by_number`, `part_warehouse_quantities`, `work_order_search`,
  `part_matches`, `part_sequences`, `part_sequence_state`, `die_search`, `work_order_notes`.
- **MTM Receiving Application shapes (31)** — module `ModuleReceiving`:
  `receiving_po_with_parts`, `receiving_po_exists`, `receiving_part_by_number`,
  `receiving_part_description_search`, `receiving_po_unique_parts_on_hand`,
  `receiving_part_id_search`, `receiving_vendor_search`, `receiving_customer_search`,
  `receiving_location_search`, `receiving_locations_in_range`, `receiving_part_exists`,
  `receiving_location_exists`, `receiving_purchase_orders_by_part`,
  `receiving_outside_service_by_part`, `receiving_outside_service_by_vendor`,
  `receiving_outside_service_by_vendor_part`, `receiving_vendor_parts`, `receiving_part_die`,
  `receiving_dies_in_location_range`, `receiving_material_current_stock`,
  `receiving_material_incoming_supply`, `receiving_material_associated_part_runs`,
  `receiving_recent_receivers`, `receiving_location_evidence`, `receiving_delivery_schedule_lines`,
  `receiving_analytics_history`, `receiving_analytics_forecast`, `receiving_analytics_coverage`,
  `receiving_po_line_spec_matches`.
- **MTM Receiving Application — Reconciliation module shapes (3)** — module `ModuleReconciliation`:
  `reconciliation_transfer_movements`, `reconciliation_location_balances`,
  `reconciliation_receiving_receipts`.
- **MTM WIP-relevant shapes: none today.** WIP consumes only the `/api/visual` fixture surface
  (see 3.1). This is a gap to resolve or explicitly scope for the "per app update" requirement.

### 3.3 How MTM Waitlist uses the mock service

- **Refresh client:** `MTM_Waitlist\MTM_Waitlist.Mock\Services\MockServiceRefreshClient.cs`
  (implements `Contracts\IMockServiceRefreshClient.cs`); `POST api/refresh`, header
  `X-MTM-Mock-User`. Options resolved by `Models\MockServiceClientOptions.cs`:
  env `MTM_MOCK_SERVICE_ENDPOINT`, `MTM_MOCK_SERVICE_USER`, then configuration section
  `MockServiceClient` (`Endpoint`, `UserName`), then signed-in user name via `IPersonIdentity`.
  Always called by Waitlist settings with `RequestRefreshAsync(null)` (all shapes).
  Result model `Models\RefreshRequestResult.cs` (Succeeded, per-shape `ShapeOutcomes`, Message).
  Never throws; failures return `Unavailable(...)`.
- **DI registration:** `MTM_Waitlist\MTM_Waitlist.Mock\DependencyInjection\MockServiceRegistrationExtensions.cs`.
- **Settings entry:**
  - Page: `MTM_Waitlist\Module_Settings\Views\DiagnosticsSettingsPage.xaml` —
    `CacheRefreshExpander` (search for `SettingsPage_CacheRefreshExpander`), button
    `SettingsPage_CacheRefresh_RefreshButton` bound to `ViewModel.RequestCacheRefreshCommand`,
    status text `CacheRefreshStatusMessage`, progress ring `IsCacheRefreshing`.
  - Code-behind: `Module_Settings\Views\DiagnosticsSettingsPage.xaml.cs` (uses `SettingsViewModel`).
  - View model: `MTM_Waitlist\MTM_Waitlist.Settings\SettingsHub\ViewModels\SettingsViewModel.cs`
    — `RequestCacheRefreshAsync` (~line 883), `CanRequestCacheRefresh` (~line 714),
    `IsCacheRefreshing`, `CacheRefreshStatusMessage`; navigation visibility
    `SettingsViewModel.Navigation.cs` `IsCacheRefreshPanelVisible` (~line 268);
    permission read in `SettingsViewModel.Permissions.cs` (~line 78);
    `SettingsSearchCatalog.cs` keywords; routes `MTM_Waitlist.Settings\SettingsHub\Models\SettingsRoutes.cs`.
  - Permission keys: `MTM_Waitlist\MTM_Waitlist.Core\Permissions\PermissionKeys.cs`
    (`permission.settings.cache_refresh`, `permission.cache.refresh_api`),
    `PermissionRegistry.cs`, `RoleAuthorization.cs`, `StoredPermissionAnswers.cs`;
    seed role grants `Database\Seeds\Migrate\seed_permission_role_baselines\create.sql`.
  - Tests: `MTM_Waitlist.Tests\Module_Mock\MockServiceRefreshClientTests.cs`,
    `Module_Settings\SettingsViewModelTests.cs`, `Module_Startup\Services\LaunchNoRefreshTests.cs`,
    `Module_Core\Permissions\*` (site audits).
- **Direct mirror usage:** Waitlist app reads cached shapes through `Module_Mock` /
  `MTM_Waitlist.Mock` (freshness reader, read-status provider, `ReadStatusIndicator`).

### 3.4 How MTM WIP uses the mock service

- **Read-only HTTP client:** `MTM_WIP\MTM_WIP.Data\Visual\ServiceDataVisualQueryClient.cs`
  implements `IService_Data_VisualDatabase` over `api/visual/...` (connection, values, table,
  coil-flatstock, receiving-analytics).
- **Source selection:** `MTM_WIP\MTM_WIP.Data\Visual\ServiceDataVisualSource.cs` — live Visual is
  probed first and the answer is remembered per process (`SelectedSource`); the query surface is
  used only when live Visual fails. No configuration prefers the mock.
- **Options:** `MTM_WIP\MTM_WIP.Core\Models\OptionsDataVisualQuery.cs` — env
  `MTM_WIP_VISUAL_QUERY_ENDPOINT`, `MTM_WIP_VISUAL_QUERY_USER`, `MTM_WIP_VISUAL_QUERY_ENABLED`,
  configuration section `VisualQuery`; default endpoint `http://127.0.0.1:5760/`.
- **Registration:** `MTM_WIP\MTM_WIP.Data\RegistrationData.cs` `AddVisualReaders(...)` (~lines
  125–180) adds `ServiceDataVisualQueryClient` only when `query.IsUsable`, and always adds
  `ServiceDataVisualSource`. The HTTP client adds `X-MTM-Mock-User` from `query.UserName`.
- **WIP settings layout and permission model:**
  - `MTM_WIP\MTM_WIP.Core\Models\Enum_Role.cs` — `Administrator = 1`, `ReadOnly = 2`,
    `Normal = 3`, `Developer = 4`.
  - `MTM_WIP\MTM_WIP.Module_Settings\Enums\Enum_SettingsCategory.cs` and
    `Models\Model_SettingsCategoryCatalog.cs` — each category declares allowed roles, e.g.
    `Database`, `UserManagement`, `LotCodes`, `DefaultLocations` are Administrator + Developer;
    Appearance/About are everyone; master data is Administrator + Developer + Normal.
    `Service_SettingsPageHost.cs` builds category pages by type.
    Views: `MTM_WIP\MTM_WIP.Module_Settings\Views\View_*.xaml`; view models in
    `...\ViewModels\ViewModel_*.cs`; `View_Page_Settings_Home.xaml`.
  - `MTM_WIP\MTM_WIP.Module_DeveloperTools` — Administrator + Developer only; hub plus eight
    tool pages; permissions registered in `Registration_DeveloperTools.cs`
    (`AddDeveloperToolsPermissions`, `DeveloperRoles`), routes in `AddDeveloperToolsRoutes`; hub
    navigation item in `AddDeveloperToolsServices` (`Developer tools` footer item).
  - Navigation/permission: `MTM_WIP\MTM_WIP.Core\Navigation\Model_PermissionTable.cs`,
    `INavigationService.cs`, `Model_NavigationItem.cs`.
- **No mock refresh trigger exists in WIP today.** No `api/refresh` call, no
  `MTM_MOCK_SERVICE_ENDPOINT` handling, no cache-update settings entry.

### 3.5 How MTM Receiving Application uses the mock service

- **No mock-service HTTP client exists in Receiving today.** It reads cached shapes directly from
  `mtm_mock`.
- **Cache fallback implementation (Module_Core):**
  `Module_Core\Data\InforVisual\Cache\` —
  `InforVisualCacheShapeCatalog.cs` (the 32 Receiving/Reconciliation shape keys),
  `Service_InforVisualMirrorReader.cs` / `Interface_InforVisualMirrorReader.cs` (MySql.Data,
  calls `sp_visual_<shape>_get`), `Service_InforVisualMirrorFreshnessReader.cs` /
  `Interface_InforVisualMirrorFreshnessReader.cs`, `Service_InforVisualMirrorConnectionProvider.cs`
  (env `MTM_MOCK_DB_CONNECTION_STRING`, else `ConnectionStrings:MySql` with database rewritten to
  `mtm_mock`), `Service_InforVisualConnectivityProbe.cs`, `Service_InforVisualReachabilityDetector.cs`,
  `Service_InforVisualProbeHost.cs`, `Service_InforVisualQueryGateway.cs`,
  `Service_InforVisualCachedDataStatusProvider.cs`, `Service_InforVisualErrorClassifier.cs`.
- **Shell cached-data notice:** `Module_Shared\ViewModels\ViewModel_Shared_InforVisualCacheNotice.cs`
  and `MainWindow.xaml` `CachedDataInfoBar`; DI in
  `Infrastructure\DependencyInjection\CoreServiceExtensions.cs`
  (`RegisterInforVisualServices`).
- **Settings structure and gating:**
  - Hub page `Module_Settings.Core\Views\View_Settings_CoreNavigationHub.xaml(.cs)`; each entry
    visibility gated by `IService_UserPrivileges.HasPermissionLevel(Enum_SettingsPermissionLevel.Admin)`
    (Admin = roles `Admin` or `Developer`; Developer = role `Developer`) —
    `Module_Core\Services\Authentication\Service_UserPrivileges.cs` (see ~line 23 and 164–171),
    `Module_Settings.Core\Enums\Enum_SettingsPermissionLevel.cs`.
  - Settings definitions/manifest: `Module_Settings.Core\Defaults\settings.manifest.json`
    (`permissionLevel` User / Supervisor / Admin / Developer), loaded by
    `Service_SettingsManifestProvider.cs`; writes gated by
    `Services\SetSettingCommandHandler.cs` (`HasPermissionAsync`).
  - View models: `Module_Settings.Core\ViewModels\ViewModel_SettingsWindow.cs`,
    `ViewModel_SettingsNavigationHubBase.cs`, `ViewModel_Settings_System.cs` (shows
    `CanManageSystemSettings`), `ViewModel_Settings_Users.cs`, etc.
  - Views: `Module_Settings.Core\Views\View_Settings_*.xaml`; module-specific settings under
    `Module_Settings.Dunnage`, `Module_Settings.Receiving`, `Module_Settings.Reconciliation`,
    `Module_Settings.Reporting`, `Module_Settings.Volvo`.
  - Settings routes/nav entries: `MainWindow.xaml.cs` (`CreateSettingsNavigationItems`,
    `CoreSettingsHub` → `View_Settings_CoreNavigationHub`, around lines 560+); DI registrations in
    `Infrastructure\DependencyInjection\ModuleServicesExtensions.cs` and
    `Infrastructure\DependencyInjection\CoreServiceExtensions.cs`.
- **Receiving conventions and guardrails:** `.github/copilot-instructions.md`, `AGENTS.md`,
  `MTM_Receiving_Application.Tests\Unit\Conventions\ConventionGuardTests.cs` (type-ramp font
  sizes, spacing ladder, theme-resource colours, file-scoped namespaces, field naming,
  `Method_ShouldResult_WhenCondition` test names, `Async` suffix, no `async void` in view models,
  `[ObservableProperty]` partial properties, collection-expression array casts for WinRT).
  Settings instruction: `.github/instructions/architecture/settings-management-system.instructions.md`.

### 3.6 Database facts for backup validation (as of 2026-12-19/20)

MySQL server `172.16.1.104:3306` (`V-MTMFG-5`, 8.0.46). `max_allowed_packet` was persisted to
268435456 on 2026-12-20.

| Store enum | Database | Base tables | Views | Routines | Triggers | Events |
| --- | --- | ---: | ---: | ---: | ---: | ---: |
| `MtmWaitlist` | `mtm_waitlist` | 28 | 2 | 110 | 2 | 0 |
| `MtmWipApplicationWinforms` | `mtm_wip_application_winforms` | 35 | 0 | 187 | 0 | 0 |
| `MtmReceivingApplication` | `mtm_receiving_application` | 54 | 5 | 262 | 3 | 0 |
| `MtmMock` | `mtm_mock` | 91 | 0 | 92 | 0 | 0 |

Counts were measured before the last `mtm_mock` redeploy and should be re-measured during the
backup validation task.

---

## 4. Task 1 — Admin/Developer "mock update" settings entry in all 3 apps

### Goal what the user wants

A settings panel entry, **the same in all three applications**, visible only to Admin/Developer
users, that lets the user trigger a mock update:

- **All apps at once** (one action), and
- **Each app individually** (one action per app: Waitlist, WIP, Receiving — and decide how
  Receiving's Reconciliation shapes are presented).

### Constraints and questions to settle before building

- **What "mock update" means:** today the only trigger endpoint is the mock service's
  `POST /api/refresh` with a `shapeKeys` list (null/empty = all enabled shapes). "Update all apps"
  likely means refresh all 45 shapes (or the union of shapes each app uses). "Update one app"
  likely means refresh only the shape keys that belong to that app's group (section 3.2). Confirm.
- **MTM WIP has no mirror-backed shapes today.** Its `/api/visual` surface returns fixtures. Decide
  whether: (a) WIP gets real mirror shapes first, (b) the WIP button refreshes nothing/changes
  status only, or (c) WIP is excluded from the per-app buttons but covered by "all". Do not
  silently present a no-op as a successful update.
- **Same entry across three different settings systems.** Waitlist has a Diagnostics settings page
  with an existing Cache Refresh expander. WIP has settings categories (role-gated) plus a
  Developer Tools module. Receiving has `Module_Settings.Core` hub pages with
  `Enum_SettingsPermissionLevel` gating. Decide on one consistent title, description, placement
  label, button labels (e.g. "Refresh mock data — All apps", "Waitlist", "WIP", "Receiving"),
  and result/status presentation. The entry should behave the same even if hosted in each app's
  existing settings shell.
- **Permissions differ per app.** Waitlist uses permission keys (`permission.settings.cache_refresh`,
  `permission.cache.refresh_api`) and roles `developer`, `it_department`, `plant_manager`. WIP uses
  `Enum_Role` (`Administrator`, `Developer` for admin-level pages). Receiving uses
  `Enum_SettingsPermissionLevel.Admin` = roles `Admin` or `Developer`, and `Developer` = role
  `Developer`. The user said "admin/developer only" — confirm whether `it_department` /
  `plant_manager` should also see the Waitlist entry (they hold the current permission) or whether
  the new entry is strictly Administrator/Developer in all three.
- **Service-side authorization for non-Waitlist callers.** The mock service authorizes
  `X-MTM-Mock-User` against the **mtm_waitlist** permission store (`permission.cache.refresh_api`).
  WIP and Receiving users may not exist there. Decide the identity mapping/policy (e.g. all
  three apps present the signed-in user name; ensure the admin/dev accounts exist in the Waitlist
  store with the permission; or issue the call through a shared credential mechanism — note the
  service deliberately has no shared credential today).
- **Client plumbing needed:** Waitlist already has `MockServiceRefreshClient` +
  `MockServiceClientOptions` (`MTM_MOCK_SERVICE_ENDPOINT`, `MTM_MOCK_SERVICE_USER`, section
  `MockServiceClient`). Receiving and WIP have no refresh client. Decide whether to:
  - add an equivalent client/options in Receiving and WIP (and share a library where practical),
  - or have one app proxy for the others (probably not appropriate).
  Note WIP already has `MTM_WIP_VISUAL_QUERY_*` env vars; Receiving has none for the service yet;
  Waitlist uses `MTM_MOCK_SERVICE_*`.
- **Feedback in the UI:** the refresh response carries per-shape outcomes. Decide how much to show
  per app (e.g. summary "N shapes refreshed, M not refreshed" plus a details list of non-success
  outcomes) and whether failures are surfaced with the existing status/notification pattern.
- **Long-running work:** full refresh can take minutes (largest shapes measured tens of seconds
  to ~2 minutes). The HTTP client currently times out at 10 seconds in
  `MockServiceRefreshClient` (`s_sharedClient`), while the service runs refreshes synchronously
  through `RunRefreshAsync`. Decide how a UI trigger handles this (async wait with progress,
  background request, longer timeout, or a "request queued" submission). This affects all three
  apps equally.
- **Backups vs refresh:** "mock update" is assumed to mean refresh the mirror cache, not trigger
  database backups. Confirm. If backups should also be triggerable from the same entry, say so.

### Likely touch points (for the later implementation)

- Mock service: `Api\ServiceApiEndpoints.cs` (existing `/api/refresh` shape subset support),
  `Services\ServiceApiOperations.cs`, `Models\VisualReadShapeModule.cs`, catalog
  `VisualReadShapeCatalog.cs`.
- Waitlist: `Module_Settings\Views\DiagnosticsSettingsPage.xaml(.cs)`,
  `MTM_Waitlist.Settings\SettingsHub\ViewModels\SettingsViewModel*.cs`,
  `MTM_Waitlist.Mock\Services\MockServiceRefreshClient.cs`,
  `MTM_Waitlist.Mock\Models\MockServiceClientOptions.cs`,
  `MTM_Waitlist.Core\Permissions\PermissionKeys.cs` / `PermissionRegistry.cs`.
- WIP: `MTM_WIP.Data\Visual\ServiceDataVisualQueryClient.cs` (add a refresh client or a new client
  for `/api/refresh`), `MTM_WIP.Data\RegistrationData.cs`,
  `MTM_WIP.Module_Settings` category/page/view model, `MTM_WIP.Module_DeveloperTools` (hub item
  pattern), `MTM_WIP.Core\Models\Enum_Role.cs`, `Model_PermissionTable.cs`.
- Receiving: new refresh client under `Module_Core\Data\InforVisual\Cache\` (or
  `Module_Core\Services\Database`), DI in `Infrastructure\DependencyInjection\CoreServiceExtensions.cs`,
  settings entry in `Module_Settings.Core` (manifest entry or a dedicated page/card, route in
  `MainWindow.xaml.cs`, view model, view, permission gate using `Enum_SettingsPermissionLevel`).

---

## 5. Task 2 — Validate SQL backup efficiency and correctness

### Goal what the user wants

For **each database the mock service backs up** (`mtm_waitlist`,
`mtm_wip_application_winforms`, `mtm_receiving_application`, `mtm_mock`):

- validate that the backup runs **efficiently**, and
- validate that it **correctly backs up the proper database elements**.

This is a validation/audit task first; any fixes would be a follow-up after the audit findings
are reviewed.

### What to inspect

- `Services\BackupEngine.cs` (`BuildArguments`, dump execution, timeout, exit code and file-size
  success checks, partial-file cleanup, artifact naming, safety snapshots).
- `Services\BackupScheduler.cs` (per-store scheduling, overlap prevention, capability gate).
- `Models\BackupPolicy.cs`, `Models\BackupStore.cs`, `Models\BackupStoreExtensions.cs`,
  `Models\BackupStoreExtensions.cs` connection-string env vars and
  `Services\MySqlConnectionStringResolver.cs` (does each store resolve the right database/host?).
- `Services\BackupArtifactStore.cs`, `RunHistoryStore.cs`, `Models\BackupArtifact.cs`,
  `Models\BackupRunRecord.cs` (retention, artifact tracking, outcome history).
- `Services\RestoreService.cs` (is a produced artifact actually restorable?).
- `Services\MySqlClientOptionFile.cs` (credential handling, option file cleanup).
- UI/API surfaces for backup status: `ViewModels\BackupStoreSettingsViewModel.cs`,
  `Views\ServiceSettingsPage.xaml` (Restore/Backup groups), `Views\ServiceStatusPage.xaml`
  backups section, `Api\ServiceApiEndpoints.cs` `/api/backup` + `/api/backups`.
- Tests: `MTM_Waitlist.Tests\Module_Mock_Service\BackupRestoreTests.cs`,
  `BackupRetentionTests.cs`, and any backup assertions in `ServiceApiTests.cs`.

### Specific checks to perform

- **Correct database and elements:** confirm the dump targets exactly the intended database and
  includes tables, views, routines (procedures/functions), triggers, and events (today
  `--routines` is passed, triggers are default-on, `--events` is not passed; verify whether any
  store has events), plus `--databases` (which emits `CREATE DATABASE`/`USE`). Check definers
  (`root@%` vs `root@localhost`) and whether a restore on another host works. Check
  `--default-character-set`, `--hex-blob`, `--set-gtid-purged`/`--no-tablespaces` behaviour under
  MySQL 8.0.46. Check that all 4 stores map to the right env vars/DBs and that no store is skipped
  silently.
- **Efficiency:** check whether the dump flags produce a consistent, non-blocking snapshot for the
  table engines actually present (`--single-transaction` is passed; check for `--skip-lock-tables`,
  `--quick`, large-packet handling / `--max-allowed-packet`, `--no-tablespaces`), whether dump
  duration and artifact size are reasonable against the measured object counts/sizes, retention/
  pruning behaviour, disk usage, and whether the dump runs on the same host as MySQL (it does:
  service runs on 172.16.1.104).
- **Safety and verification:** confirm a produced artifact imports cleanly into a disposable
  database and matches object inventories/row counts; confirm `RestoreService` rejects non-target
  schemas and uses a verified artifact; confirm secrets never appear in args/logs/state files.
- **Known recent environment change:** `max_allowed_packet` on 172.16.1.104 was persisted to
  256 MB on 2026-12-20 (revert value 64 MB). Does any backup/restore path depend on it?
- **Testing data:** use a disposable MySQL database / the `_test` databases for restore checks;
  never restore over production stores.

---

## 6. Task 3 — Mock service UI mockups (beautify + new admin diagnostic features)

### Goal what the user wants

Create **mockups** (designs, not implemented code) for:

1. Beautifying the mock service's UI, and
2. Adding features **not yet implemented** that would assist admins in everyday diagnostic tasks.

### Current service UI reference

- Shell: `MTM_Waitlist\MTM_Waitlist.Mock.Service\Views\ServiceShellWindow.xaml(.cs)` — WinUI 3
  NavigationView with `Status` and `WIP query` pages, settings gear, title-bar search.
- Status page: `Views\ServiceStatusPage.xaml(.cs)`, `ViewModels\ServiceStatusViewModel.cs`,
  row models `Models\ServiceSummaryRow.cs`, `ShapeStatusRow.cs`, `BackupStatusRow.cs`. Shows
  summary rows, 45 shape rows (display name, description, enabled/disabled badge, last run,
  outcome, rows, freshness, validation error), backup rows (last run, outcome, artifact count,
  artifact path, next due).
- Settings page: `Views\ServiceSettingsPage.xaml(.cs)`, `ViewModels\ServiceSettingsViewModel.cs`,
  `ServiceSettingsGroupViewModel.cs`, `BackupStoreSettingsViewModel.cs` — collapsible groups:
  Refresh, API, Operator access, Visual, MySQL, Backup, Restore.
- WIP query surface page: `Views\ServiceWipSurfacePage.xaml(.cs)`,
  `ViewModels\ServiceWipSurfaceViewModel.cs`.
- Strings: `Strings\en-us\Resources.resw`.
- Controls in use: WinUI 3, WinUIEx, CommunityToolkit.WinUI.Controls.SettingsControls,
  CommunityToolkit.Mvvm; no DevWinUI package in the mock service project today.
- Service data available to surface (via `GET /api/status`, `GET /api/backups`,
  `RefreshRunRecordStore`, `RunHistoryStore`, `ServiceLog` daily JSONL):
  shape metadata/validation/freshness/last-run outcomes, backup artifacts/policies/outcomes,
  run history, capability snapshot, service configuration, logs.

### Candidate diagnostic features to include in the mockups (to be refined with the user)

These are starting ideas only; the user wants the mockups to propose unimplemented admin
diagnostics. Add or remove with the user's input:

- At-a-glance health header: service version/uptime, Infor Visual reachability, MySQL
  reachability, API listening address, last refresh cycle result, next scheduled refresh, next
  backup per store.
- Refresh controls: "Refresh all", per-app/per-group refresh, per-shape refresh; live progress
  and per-shape outcome list; last successful refresh per shape; seed-only vs refreshed badges.
- Shape diagnostics: group/filter by app/module, filter by outcome (failed, skipped, schema
  mismatch, validation error), search (existing title-bar search), row counts, duration, error
  detail expansion, copy error, quick link to the shape's files/population script.
- Backup diagnostics: per-store last run, duration, artifact size, count vs retention, next due,
  destination folder, "run now", "open folder", verify/restore-from-artifact with confirmation,
  outcome history.
- Logs: tail/grep of the current day's `service_daily_*.jsonl`, severity filter, jump to log
  folder, export diagnostics bundle.
- Connectivity/tools: test Infor Visual connection, test MySQL, test API from localhost, show
  effective env-var/config resolution (without secrets), show shape catalog health/validation.
- Refresh schedule & configuration summary (readable view; links to the relevant settings group).
- Accessibility/layout polish: consistent spacing/typography, clear section headers, empty
  states, severity colours, responsive window sizing, dark/light theme handling.

### Format of the mockups

The user said "create mockups … by adding features not yet implemented". Decide the expected
format and where to store them, e.g.:

- Markdown wireframe/copy deck under `docs/` (or `docs/updates/`), or
- HTML/CSS static mockups, or
- generated PNG concept images (note: `ui-beautify-prompt` skill in this repository writes a
  Gemini image-editing prompt under `docs/prompts/` from a screenshot).

Do not implement the features in code until mockups are reviewed and approved.

---

## 7. Explicit instruction for this pass

- **Do not implement anything described in sections 1, 4, 5, or 6 yet.**
- This pass only records the request, the references, and the open questions in this file so it
  can be refined before implementation.
- No code edits, no database changes, no deployments, no commits during this pass.

---

## 8. Open questions / gaps for the user to clarify

1. What exactly should "mock update" do: call `POST /api/refresh` with the app's shape subset
   vs. all shapes? Should it also trigger backups or anything else?
2. Confirm the app-to-shape grouping, especially how Reconciliation (3 shapes, part of the
   Receiving application) appears in the per-app buttons.
3. MTM WIP has no mirrored shapes today (its `/api/visual` surface returns `MOCK-*` fixtures).
   How should WIP's individual mock update behave, and should WIP get real cache shapes first?
4. Should the entry be strictly Administrator + Developer in all three apps, or follow each app's
   existing permission model (Waitlist also grants `it_department` and `plant_manager` today)?
5. How should the three apps identify themselves to the mock service for authorization
   (`X-MTM-Mock-User` must resolve `permission.cache.refresh_api` in the `mtm_waitlist` store)?
6. Where should the uniform entry live in each app (Waitlist Diagnostics page; WIP settings
   category vs Developer Tools; Receiving `Module_Settings.Core` page/card)? What should it be
   titled and how should results be shown?
7. How should long-running refreshes be handled by the UI (the Waitlist HTTP client times out at
   10 seconds; a full refresh can take minutes).
8. For the backup audit: is the expected output an audit report (findings + recommendations), and
   are fixes to be implemented in a later approved pass?
9. For mockups: desired format (Markdown wireframes, HTML, PNG images) and save location; and
   which of the candidate diagnostic features in section 6 are in scope.
10. Any naming preferences ("mock update" vs "cache refresh" vs "refresh mock data") so all three
    apps and the service use the same language.

---

## 9. Repository conventions to honour when this becomes an implementation prompt

- **MTM Receiving Application:** `.github/copilot-instructions.md`, `AGENTS.md`;
  MVVM (View → ViewModel → Service → DAO), no ViewModel → DAO calls, `x:Bind` only, no business
  logic in `.xaml.cs`, MySQL writes via stored procedures only, Infor Visual read-only,
  `Async` suffix, `[ObservableProperty]` partial properties, collection-expression casts for
  WinRT, `ConventionGuardTests` rules (type ramp, spacing ladder, theme resources, test naming).
  Settings guidance: `.github/instructions/architecture/settings-management-system.instructions.md`.
- **MTM Waitlist:** follow its constitution/ruleset files (`.github`, `Database\Database-Ruleset.md`
  where SQL is involved); permissions are data-driven through `PermissionKeys` /
  `PermissionRegistry`; service logs/state live under `%LOCALAPPDATA%\MTM_Waitlist.Mock.Service`.
- **MTM WIP:** roles via `Enum_Role` + `Model_PermissionTable`; settings categories and their
  roles live in `Model_SettingsCategoryCatalog`; developer tools are Administrator + Developer.
- **All three:** never commit secrets; do not deploy or run destructive SQL without explicit
  approval; the mock service's shared `mtm_mock` schema belongs to `MTM_Waitlist`; the Receiving
  snapshot-clone tool must never target `mtm_mock`.
- **Validation commands:** Waitlist `dotnet build MTM_Waitlist.sln` and
  `dotnet test MTM_Waitlist.Tests/MTM_Waitlist.Tests.csproj`; Receiving
  `dotnet build MTM_Receiving_Application.csproj` and
  `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`;
  WIP `dotnet build MTM_WIP.sln` and `dotnet test MTM_WIP.Tests/MTM_WIP.Tests.csproj`.
