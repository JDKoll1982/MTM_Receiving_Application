# Feature Specification: Convention Cleanup 6 — Test Method Names

**Spec series**: 6 of 10 in the `convention-violations.json` remediation run
**Source findings**: `naming.test-method` (455 violations across 121 files)
**Run order**: after [012-codebehind-thinning](../012-convention-codebehind-thinning/spec.md),
before [014-type-ramp](../014-convention-type-ramp/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - A failing test names itself (Priority: P1)

A CI run prints `Service_ReconciliationAllocatorTests.AllocateShouldNeverDriveABucketBelowZero`
today, or `Service_Tool_MaterialAvailabilityBoardTests.Overlay_ShouldShowTheCapacityBar` — and the
reader has to open the file to learn **what input** produced the failure. After this work the same
failure prints `Allocate_ShouldNeverDriveABucketBelowZero_WhenTheBucketWouldGoNegative`, which
states the method, the expectation, and the scenario in that order.

**Why this priority**: 455 of the test project's methods cannot be read at a glance, and the test
name is the only thing a build log preserves. This is the cheapest possible improvement to
debuggability — it changes no behaviour at all.

**Independent Test**: `rg -n "public (async )?(Task|void) \w+\(" MTM_Receiving_Application.Tests --glob "*.cs"`
matches only names with exactly two underscores separating three non-empty parts, or a name
carrying `[Fact]`/`[Theory]` plus the `Method_Should_When` shape.

**Acceptance Scenarios**:

1. **Given** `AllocateShouldNeverDriveABucketBelowZero` at
   `Service_ReconciliationAllocatorTests.cs:117`, **When** renamed, **Then** it reads
   `Allocate_ShouldNeverDriveABucketBelowZero_WhenTheBucketWouldGoNegative` — the scenario taken
   from the test body, not invented.
2. **Given** `Overlay_ShouldShowTheCapacityBar` (two parts, no scenario), **When** renamed,
   **Then** the `_When…` part names the state the arrange block sets up.
3. **Given** a `[Theory]` with `[InlineData]`, **When** renamed, **Then** the name still describes
   the shared expectation and the data rows carry the scenario variation.

---

### User Story 2 - The rename proves it changed nothing (Priority: P1)

A reviewer sees a diff of 455 changed method names and no other change. The test run before and
after reports the same pass count, and no `[Fact]`, `[Theory]`, `[Trait]`, or assertion moved.

**Why this priority**: a rename touching 455 methods is a diff nobody can read line by line. The
proof has to be mechanical: same pass count, and `git diff -w --ignore-blank-lines` shows only
signature lines.

**Independent Test**: the baseline and post-change test counts are equal, and the diff contains no
line that is not a method declaration.

**Acceptance Scenarios**:

1. **Given** the baseline suite reports *N* passing tests, **When** the rename completes,
   **Then** the suite reports *N* passing tests, because a method rename does not change discovery.
2. **Given** a renamed method appears in a `[Trait("Name", …)]` or a `DisplayName`, **When** the
   method is renamed, **Then** the trait string is updated in the same task.

---

### Edge Cases

- **`[InlineData]` display names.** xUnit builds a test's display name from the method name plus
  the data row. Renaming the method changes the reported name; that is intended, and no
  `[Trait]`-based dashboard depends on the old spelling — verified by searching
  `MTM_Receiving_Application.Tests/**` and any `*.runsettings` or CI filter file for a method name.
- **A method referenced by name in a filter.** `dotnet test --filter FullyQualifiedName~…` in a
  script or doc would break. Search `*.ps1`, `*.yml`, `*.md` for each old name before renaming.
- **A helper method that is not a test.** `private static` helpers in the same file are not in the
  455; leave their names alone unless the scan reported them.
- **A one-part name already reads as three facts** (`GetDayShouldExcludeReprintsAndReportTheCount`)
  still converts; the scenario is `_WhenTheDayHasBothCurrentAndHistoryRows` if the body says so.
- **Two methods in one file that would collapse to the same new name** must be distinguished by the
  scenario; check the file for collisions after each batch.
- **Async tests** keep the `Async` suffix only if the method already had it; the rule is about the
  three parts, and `Method_ShouldResult_WhenConditionAsync` is invalid because the suffix attaches
  to the method token, not the end.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: All 455 methods named by `naming.test-method` are renamed to
  `Method_ShouldResult_WhenCondition` — three underscore-separated parts, in that order.
- **FR-002**: The scenario part is taken from the test body's arrange block. A rename that invents
  a scenario the test does not set up is a defect, not a fix.
- **FR-003**: No `[Fact]`, `[Theory]`, `[InlineData]`, `[MemberData]`, `[Trait]`, `using`, or
  assertion line changes. Only the method declaration line and any `nameof(...)` that names it.
- **FR-004**: The pre-change and post-change test counts are equal.
- **FR-005**: Any `[Trait]`, `DisplayName`, `.runsettings` filter, CI `--filter` argument, or
  documentation reference that spells an old method name is updated in the same task.
- **FR-006**: Two tests in the same file never end up with the same name; xUnit would still run
  both, but the report becomes ambiguous.
- **FR-007**: The naming rule is already in
  `.github/instructions/testing/testing-strategy.instructions.md`; this spec verifies it states the
  three-part shape explicitly and adds the scenario-from-arrange rule, then records the change in
  the test project's change note.

### Key Entities

- **Three-part name**: `Method_ShouldResult_WhenCondition`, each part non-empty.
- **Scenario**: the state the arrange block establishes — the `_When…` part.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `naming.test-method` violations.
- **SC-002**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  reports the same pass count as the pre-change baseline.
- **SC-003**: `git diff --stat` touches only `*.cs` files under
  `MTM_Receiving_Application.Tests/`, plus the documentation files named in FR-007.
- **SC-004**: No file gains or loses a `[Fact]` or `[Theory]`; the attribute count per file is
  identical before and after.
- **SC-005**: Ten renamed methods sampled across five files read correctly as a build-log line
  without opening the file.

## Assumptions

- No external system filters on a test method name; the search in FR-005 is the check.
- The 455 rows are the complete list; the scan's 3-part rule matches the repo's documented
  convention, so no row is a false positive.
- Renaming is mechanical once the scenario is read, so a file's tests can be batched, but each
  name still needs its body read — a blind `Method_Should` → `Method_Should_When` insertion is not
  acceptable.

## Verbatim Constraints

- The repo's documented convention is `MethodName_ShouldResult_WhenCondition`
  (`.github/copilot-instructions.md`, Testing Rules). This spec enforces that exact shape.
- xUnit derives a test's display name from the method name; the reported name changes and that is
  the point. Any dashboard that pinned the old string is updated in FR-005.
