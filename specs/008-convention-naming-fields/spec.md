# Feature Specification: Convention Cleanup 1 — Private Field Names

**Spec series**: 1 of 10 in the `convention-violations.json` remediation run
**Source findings**: `naming.static-field-s` (149 violations, 93 files), `naming.private-field-underscore` (34 violations, 1 file)
**Run order**: must complete before [009-file-scoped-namespaces](../009-convention-file-scoped-namespaces/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A static field reads as a static field (Priority: P1)

A developer opening any file in the solution sees one rule applied without exception: a private
static field starts with `s_`. Reading `s_defaultBrush` in a converter tells them immediately
that the value is shared, not per-instance, without scrolling to the declaration.

**Why this priority**: 149 violations across 93 files is the largest C# naming debt in the scan,
and one half of it (`_navRoutes`, `_settingsRoutes`) actively misleads — the `_` prefix says
"instance field", but the `static` keyword says otherwise.

**Independent Test**: `rg -n "private static (readonly )?\w+ [A-Z_]"` over `*.cs` returns no
production or test declaration.

**Acceptance Scenarios**:

1. **Given** `MainWindow.Search.cs:86` declares `private static readonly ... _navRoutes`,
   **When** the rename completes, **Then** the field is `s_navRoutes` and every reference in
   the same file compiles.
2. **Given** `App.xaml.cs:36` declares `private static ... ShutdownTimeout` with no prefix,
   **When** the rename completes, **Then** the field is `s_shutdownTimeout`.
3. **Given** a field is `public static` or `internal static`, **When** the scan re-runs,
   **Then** it is not renamed — only private statics take the `s_` prefix.

---

### User Story 2 - A Toolkit observable field matches the rest of the solution (Priority: P2)

`MTM_Database_Deployment/ViewModels/ViewModel_DatabaseDeployment.cs` declares 34
`[ObservableProperty]` backing fields with no prefix. Every other view model in the solution
uses `_camelCase`. After this work the one outlier file matches them.

**Why this priority**: it is one file and mechanical, but a reader comparing two view models
should not have to work out why the same construct is spelled two ways.

**Independent Test**: open any sibling view model and `ViewModel_DatabaseDeployment`; both
declare `[ObservableProperty] private` fields as `_camelCase`.

**Acceptance Scenarios**:

1. **Given** `ViewModel_DatabaseDeployment.cs:32` declares
   `[ObservableProperty] private string preferredServer`, **When** renamed, **Then** the field
   is `_preferredServer` and the generated property is still `PreferredServer`.
2. **Given** the CommunityToolkit source generator strips a leading underscore, **When** the
   rename lands, **Then** every `{x:Bind}` and every `nameof(...)` that names the generated
   property still resolves.

---

### Edge Cases

- A private static field already named `s_*` must be left alone; the scan reports only the
  fields it found, so use the report as the work list rather than a fresh regex sweep.
- A `private static` member that is also `const` is a constant, not a field — `const` members
  are `PascalCase` and out of scope.
- A private static field whose name is referenced from a string literal, a XAML resource key,
  or a `nameof()` must keep resolving after the rename.
- A `[ObservableProperty]` field that would collide with an existing property name in the same
  file must be checked before renaming.
- Two fields in one file that differ only by prefix (`_navRoutes` and `navRoutes`) must not
  collapse into the same new name.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: Every private static field in the 149 reported locations is renamed to
  `s_` + camelCase. The complete work list is `convention-violations.json` filtered to
  `rule == "naming.static-field-s"`.
- **FR-002**: Every private instance field in the 34 reported locations — all of them in
  `MTM_Database_Deployment/ViewModels/ViewModel_DatabaseDeployment.cs` — is renamed to
  `_` + camelCase.
- **FR-003**: No public, protected, internal, `const`, or `static readonly` member exposed
  outside its declaring type is renamed.
- **FR-004**: No generated `[ObservableProperty]` property name changes; the source generator
  must emit the same public surface before and after.
- **FR-005**: XAML in `MainWindow.xaml`, its `MainWindow.Search.cs` consumers, and every
  converter resource reference still resolves after the rename.
- **FR-006**: The naming rule is written into
  `.github/instructions/languages/csharp.instructions.md` so a future change is checked
  against it, and `Documentation/Changes-and-Decisions/Change-Log.md` records the rule.

### Key Entities

- **Private static field**: a `private static` field on a class or struct; the only member kind
  FR-001 touches.
- **Observable backing field**: a private instance field carrying `[ObservableProperty]`; the
  generator derives the public property from it.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `naming.static-field-s` and
  0 `naming.private-field-underscore` violations.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and no new
  warnings.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the pre-change baseline.
- **SC-004**: `git diff --stat` touches only `.cs` files plus the two documentation files named
  in FR-006 — no `.xaml` change is needed for the rename to compile.

## Assumptions

- The scan's class list is correct about which members are private and static; the build is the
  authority if the two disagree.
- `MTM_Database_Deployment` is a first-class solution project
  (`MTM_Receiving_Application.slnx` lists it), so its 34 violations are in scope and not exempt.
- No external consumer reflects over these field names; the solution has no `GetField`-by-name
  call on a private static field.

## Verbatim Constraints

- `CommunityToolkit.Mvvm` derives a property name from an `[ObservableProperty]` field by
  stripping a leading `_` and capitalising the first letter. Renaming `preferredServer` to
  `_preferredServer` therefore keeps the property `PreferredServer`.
- `dotnet/runtime` coding style names a private static field `s_` + camelCase and reserves `t_`
  for thread-static fields. This work introduces no `t_` field.
