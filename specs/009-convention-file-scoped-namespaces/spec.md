# Feature Specification: Convention Cleanup 2 — File-Scoped Namespaces

**Spec series**: 2 of 10 in the `convention-violations.json` remediation run
**Source findings**: `layout.file-scoped-namespace` (107 violations, 107 files)
**Run order**: after [008-naming-fields](../008-convention-naming-fields/spec.md), before
[010-dead-code-removal](../010-convention-dead-code-removal/spec.md)

## User Scenarios & Testing *(mandatory)*

### User Story 1 - Every file opens on its namespace, not on a wrapper (Priority: P1)

A developer opens `Module_Core/Behaviors/AuditBehavior.cs` and the first statement is
`namespace MTM_Receiving_Application.Module_Core.Behaviors;`. The whole file body sits one
indent level left of where it sits today, and a 400-line class no longer ends in a column-0
brace that owns nothing but the namespace.

**Why this priority**: 107 files — 39% of the solution's C# files — carry the extra nesting
level. Every future edit inside those files pays the indentation tax, and a diff shows the
whole file moving.

**Independent Test**: `rg -n "^\s+namespace\s" --glob "*.cs"` returns no hit, and
`rg -n "^namespace .*;$" --glob "*.cs"` matches every C# file that declares a namespace.

**Acceptance Scenarios**:

1. **Given** `Module_Core/Behaviors/AuditBehavior.cs:7` declares
   `namespace MTM_Receiving_Application.Module_Core.Behaviors {`, **When** converted,
   **Then** line 7 reads `namespace MTM_Receiving_Application.Module_Core.Behaviors;` and the
   closing namespace brace is gone.
2. **Given** a file has `using` directives inside the namespace block, **When** converted,
   **Then** the usings move above the namespace declaration, keeping the file's existing
   `using` order.
3. **Given** `MainWindow.DeepLink.cs` is a partial-class file in the same type as
   `MainWindow.xaml.cs`, **When** one converts and the other does not, **Then** the build still
   succeeds — but both must convert in the same task so the pair stays consistent.

---

### User Story 2 - The change is a whitespace change, provable by diff (Priority: P1)

A reviewer must be able to read the diff and see only the namespace line and the de-indent.
Nothing else in the file moves.

**Why this priority**: a namespace conversion touches every line of a file's indentation. If any
other edit rides along, the diff becomes unreviewable and a real regression can hide in it.

**Independent Test**: `git diff -w --stat` shows an identical insert/delete count to
`git diff --stat`, and no line outside the de-indent carries a semantic change.

**Acceptance Scenarios**:

1. **Given** a converted file, **When** the reviewer runs `git diff -w`, **Then** the only
   visible change is the namespace declaration and the removal of the closing brace.
2. **Given** a converted file, **When** the build runs, **Then** the assembly's public type names
   are byte-identical to before.

---

### Edge Cases

- A file with two namespace blocks (a nested namespace or a second type in a sibling namespace)
  cannot become file-scoped without splitting; these files keep block scope and are recorded as
  accepted deviations with a reason.
- A file whose `using` directives sit inside the namespace block must have them hoisted; a
  `using` that only resolves inside the namespace may change meaning, so verify the build.
- `global using` directives in `GlobalUsings.cs`-style files are unaffected.
- A `.xaml.cs` file pairs with a `.xaml` whose `x:Class` names the namespace; the namespace
  string itself does not change, so the XAML needs no edit — but confirm on the first file.
- A file with `#nullable` or `#if` directives at the top must keep them above the namespace.
- A partial class spread across files must convert every one of its files or none.

## Requirements *(mandatory)*

### Functional Requirements

- **FR-001**: All 107 files listed by `layout.file-scoped-namespace` in
  `convention-violations.json` declare their namespace with `namespace X;`.
- **FR-002**: Each converted file's body is de-indented one level; no line keeps the extra
  indentation of the removed wrapper.
- **FR-003**: No type, member, attribute, `using`, or preprocessor directive changes semantics.
  The build and the test suite are the proof.
- **FR-004**: Every partial class converts all of its files together. Known partial groups:
  `MainWindow` (`MainWindow.xaml.cs`, `MainWindow.Search.cs`, and any other `MainWindow.*.cs`),
  and any `ViewModel_*` or `View_*` split across `.xaml.cs` and a companion file.
- **FR-005**: No file gains or loses a `using`; directives move position only.
- **FR-006**: Files that cannot convert are recorded in this spec's `research.md` with the reason,
  so the next scan run can be read against a known-deviation list rather than looking dirty.
- **FR-007**: The rule is written into `.github/instructions/languages/csharp.instructions.md`
  and recorded in the change log, so a new file starts file-scoped.

### Key Entities

- **Converted file**: a `.cs` file whose namespace declaration becomes file-scoped.
- **Accepted deviation**: a file that keeps block scope for a stated structural reason.

## Success Criteria *(mandatory)*

### Measurable Outcomes

- **SC-001**: Re-running the convention scan reports 0 `layout.file-scoped-namespace`
  violations, or only the accepted deviations recorded in `research.md`.
- **SC-002**: `dotnet build MTM_Receiving_Application.slnx` succeeds with 0 errors and 0 new
  warnings.
- **SC-003**: `dotnet test MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj`
  passes with the same count as the pre-change baseline.
- **SC-004**: For every converted file, `git diff -w` shows at most the namespace line and the
  removed brace.
- **SC-005**: No `.xaml` file appears in the diff.

## Assumptions

- The project targets a language version that supports file-scoped namespaces (C# 10+); the repo
  targets C# 13 / .NET 10, so the feature is available.
- `dotnet format` or an IDE refactor can perform the conversion; if a hand edit is used, the
  reviewer checks the de-indent rather than trusting it.
- No generated file is in the list; `obj/` and `bin/` are excluded from the scan.

## Verbatim Constraints

- File-scoped namespaces allow exactly one namespace declaration per file. A file with two
  namespace blocks cannot convert and is not a defect.
- A file-scoped namespace must be declared before any member; `using` directives may precede it
  and must stay above it.
