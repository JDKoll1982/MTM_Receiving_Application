# Feature Specification: Convention Cleanup 3 — Dead Code Removal

**Spec series**: 3 of 10 in the `convention-violations.json` remediation run
**Source findings**: `unused-type` (9), `unused-member` (6), `cycle` (1) from `cleanup-findings.json`
**Run order**: after [009-file-scoped-namespaces](../009-convention-file-scoped-namespaces/spec.md),
before [011-async-void](../011-convention-async-void/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A converter or interface in the tree can be used (Priority: P1)

A developer searching for "how do we turn an enum into a Visibility" finds
`Converter_EnumToVisibility` and can wire it up. Today it exists, is public, and no XAML, code,
or test references it — so it reads as available, costs a resource key's worth of confusion, and
is a trap: a maintainer may spend an afternoon wiring a converter the app never needed.

**Why this priority**: an unreferenced public type is worse than a missing one. It asserts an
intentional API that does not exist, and the scan found eight of them.

**Independent Test**: for each deleted type, `rg <TypeName>` over `*.cs`, `*.xaml`, and
`*.csproj` returns nothing.

**Acceptance Scenarios**:

1. **Given** `Module_Core/Converters/Converter_EnumToVisibility.cs` is referenced nowhere and is
   not declared in any `ResourceDictionary`, **When** it is removed, **Then** the build succeeds
   and no resource lookup fails at runtime.
2. **Given** `Module_Volvo/Interfaces/IDao_VolvoPart.cs` declares an interface that
   `Dao_VolvoPart` does not implement and nothing injects, **When** it is removed, **Then**
   `Module_Volvo` still builds and the DI container still resolves `Dao_VolvoPart`.
3. **Given** `Module_Settings.Core/Views/View_Settings_Database.xaml` is never navigated to and
   never registered, **When** it and its view model are removed, **Then** the settings
   navigation hub and the title table no longer name it.

---

### User Story 2 - A private helper that nothing calls is gone (Priority: P2)

`ViewModel_Receiving_EditMode` carries 41 lines of `TryLoadFromDefaultLabelDataAsync` that no
command calls, and `CanReprintFromHistory` that no command's `CanExecute` points at. A reader
assumes both are live. After this work, every private member in the analyse scope has a caller.

**Why this priority**: dead privates are invisible to a compile-time tool (they compile) and
invisible to a reviewer (they look like the code around them). They are pure reading cost.

**Independent Test**: for each removed member, `rg <MemberName>` returns at most the comment that
mentions it, and the build succeeds.

**Acceptance Scenarios**:

1. **Given** `ViewModel_Receiving_EditMode.CanReprintFromHistory` (`:2351`) has no caller,
   **When** removed, **Then** the file builds and no `[RelayCommand(CanExecute = ...)]` breaks.
2. **Given** `ViewModel_Settings_Receiving_UserPreferences.ReplaceVendorVariableMappings`
   (`:358`) has no caller, **When** removed, **Then** the load-and-save path still populates
   `VendorVariableMappings` through whatever call site the live code uses.
3. **Given** `View_Settings_Volvo_WorkflowHub` declares `OnStep2Clicked` through
   `OnStep6Clicked` but the XAML wires only `OnStep0Clicked` and `OnStep1Clicked`, **When** the
   orphans are removed, **Then** the two live cards still navigate.

---

### Edge Cases

- A type used only by a test is **not** dead; tests are excluded from the analysis, so search the
  test project before deleting any type.
- A MediatR handler looks unreferenced because dispatch is by interface at runtime. `Handle` is
  never called by name. Confirm by searching for the **command or query type** it handles, not
  the handler type.
- A converter reached only through a `ResourceDictionary` `x:Key` is referenced by type name in
  the dictionary element; a search for the type name finds it. A converter keyed in a `.xaml`
  under `Module_Core/Themes/` or `App.xaml` must be left alone.
- A view reached only by a `Type`-typed `switch` arm or a `Services.GetService<T>()` still
  resolves; check for the type as an expression, not only as a `new`.
- A private method kept for a future feature is still dead code today; if it must stay, it gets
  a `//` comment saying which feature, and it is recorded here as a deliberate deviation.
- Deleting a view means deleting its `.xaml`, its `.xaml.cs`, and any `.csproj` `<Page>` /
  `<ContentDialog>` entry that names it.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: The eight confirmed dead types are removed with their `.xaml` and `.xaml.cs` pairs
  where they are views:
  `Converter_EnumToVisibility`, `Converter_LoadNumberToOneBased`,
  `IDao_VolvoPart`, `IDao_VolvoShipment`, `IDao_VolvoShipmentLine`,
  `View_Reporting_PreviewDialog`, `View_Settings_Database` (+ `ViewModel_Settings_Database`),
  `View_Settings_Logging` (+ `ViewModel_Settings_Logging`).
- **FR-002**: `RemovePartFromShipmentCommandHandler` is **kept**. It is reported unused but is
  dispatched through `IMediator.Send` from `ViewModel_Volvo_ShipmentEntry.cs:664`; the finding is
  false and is recorded as such.
- **FR-003**: The six reported unused members are removed, plus the four sibling orphan handlers
  `OnStep2Clicked`–`OnStep5Clicked` that the scan under-reported in the same file.
- **FR-004**: Every stale string key that named a removed view is removed from the title table in
  `Module_Settings.Core/Views/View_Settings_CoreWindow.xaml.cs` (`"View_Settings_Database"` at
  `:398`, `"View_Settings_Logging"` at `:406`).
- **FR-005**: No DI registration is left pointing at a removed type. The DI file is
  `Infrastructure/DependencyInjection/ModuleServicesExtensions.cs`; the two settings views were
  never registered, and `View_Reporting_PreviewPage` (the live preview page, registered at `:467`)
  is **not** removed.
- **FR-006**: The cycle finding (`App ↔ MainWindow ↔ Dialog_FuzzySearchPicker ↔
  Helper_UI_ContentDialogTheme …`, 101 types, low confidence) is **triaged, not fixed**: the
  edges are static access, `typeof`, and attributes, and no construction order is blocked. The
  triage conclusion is written into `research.md`.
- **FR-007**: The dead-code rule — search the test project and search for the command type, not
  the handler type — is written into
  `.github/instructions/architecture/dotnet-architecture-good-practices.instructions.md` and
  recorded in the change log.

### Key Entities

- **Dead type**: a type with no reference in `*.cs`, `*.xaml`, or the `.csproj`.
- **Dead member**: a private member with no reading or calling site in the analyse scope.
- **False dead finding**: a type reachable only through runtime dispatch (MediatR, a `Type`
  switch, or a resource dictionary).

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the dependency scan reports 0 `unused-type` and 0 `unused-member`
  findings against the eight types and ten members named here.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and 0 new
  warnings.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the pre-change baseline.
- **SC-004**: The app starts and the Settings hub opens every card it offers, with no
  `XamlParseException` and no `InvalidOperationException` from the container.
- **SC-005**: `git diff --stat` shows a net deletion; no removed line is replaced by a new
  implementation of the same behaviour.

## Assumptions

- The dependency scan's "never referenced" claim is verified by a direct `rg` before each
  deletion; the scan is the work list, not the verdict.
- `View_Reporting_PreviewDialog` is superseded by `View_Reporting_PreviewPage`, which is
  registered and instantiated at `View_Reporting_Main.xaml.cs:31`.
- The two `Module_Settings.Core` orphan views are 500–800 byte stubs; nothing in the settings
  hub links to them (`rg "Logging Settings|Database Settings"` finds only the stale title table
  rows).

## Verbatim Constraints

- MediatR resolves `IRequestHandler<TRequest, TResponse>` from the container by interface. A
  handler type name never appears at a call site. Search for the request type instead.
- CommunityToolkit's `[ObservableProperty]` generates members at build time, so a field deleted
  here can remove a property XAML binds. No `[ObservableProperty]` field is deleted by this spec.
