# Research: File-Scoped Namespace Conversion

**Date**: 2026-12-01
**Input**: `convention-violations.json` rule `layout.file-scoped-namespace` (107 rows)

## Finding 1 — the offending pattern is uniform

Every one of the 107 rows carries the same detail: "A block-scoped `namespace` declaration; the
file-scoped form (`namespace X;`) is the convention." The scan reports the namespace line number,
which is the only line that changes meaning.

Representative rows:

| File | Line | Namespace |
| --- | --- | --- |
| `MainWindow.Search.cs` | 11 | `MTM_Receiving_Application` |
| `MainWindow.xaml.cs` | 32 | `MTM_Receiving_Application` |
| `Module_Core/Behaviors/AuditBehavior.cs` | 7 | `MTM_Receiving_Application.Module_Core.Behaviors` |
| `Module_Core/Behaviors/Behavior_TextBoxCharacterCasing.cs` | 6 | `MTM_Receiving_Application.Module_Core.Behaviors` |
| `Module_Dunnage/Contracts/IService_MySQL_Dunnage.cs` | — | `MTM_Receiving_Application.Module_Dunnage.Contracts` |
| `Module_Shared/Views/View_Shared_SplashScreenWindow.xaml.cs` | — | `MTM_Receiving_Application.Module_Shared.Views` |

## Finding 2 — 70% of the debt is two modules

`Module_Core` (52) and `Module_Receiving` (41) hold 93 of the 107 files. The remaining 14 are
`Module_Dunnage` (7), `Module_Shared` (5), and the two `MainWindow` partials. Fixing the two
large modules clears the bulk of the work; the tail is small enough to be one wave.

## Finding 3 — the module boundary is already the conversion boundary

Modules already written file-scoped — `Module_Settings.*`, `Module_Volvo`,
`Module_Reconciliation`, `Module_Reporting`, `Module_Reprint`, `Module_Scanner`,
`Module_ShipRec_Tools`, `MTM_Database_Deployment`, `Infrastructure/` — show the target shape in
the same solution. `Module_Core/Models/InforVisual/Model_InforVisualConnection.cs:1` is a working
example:

```csharp
namespace MTM_Receiving_Application.Module_Core.Models.InforVisual;

using MTM_Receiving_Application.Module_Core.Defaults;
```

Note the `using` sits **after** the file-scoped namespace in that file. Both orders are legal, but
the repo's existing file-scoped files put `using` after the namespace in some files and before it
in others, so a conversion must preserve each file's own arrangement rather than impose one.

## Finding 4 — partial groups that must convert together

| Partial group | Files |
| --- | --- |
| `MainWindow` | `MainWindow.xaml.cs`, `MainWindow.Search.cs` (and any other `MainWindow.*.cs` present) |

No `ViewModel_*` or `View_*` appears twice in the list, so each of those is a single-file type.

## Finding 5 — a namespace line already converted in the same file is a false hit

One file in the `naming.static-field-s` list (`MainWindow.Search.cs`) is also in this list, which
is expected: the two rules look at different lines and both are true. There is no overlap that
invalidates either finding.

## Accepted deviations

To be filled during implementation. A file goes here only if it fails one of:

- it declares two or more namespace blocks;
- a `using` inside the namespace block does not compile when hoisted;
- it is a generated file that the build regenerates.

Record the file, the line, and the reason. An empty list is the expected outcome.

## Tooling

- Preferred: `dotnet format` namespace/whitespace fix, or the IDE "Convert to file-scoped
  namespace" refactoring applied per file.
- Fallback: hand edit the namespace line, remove the closing brace, and de-indent the body.
- Do not run a solution-wide formatter; it would reformat unrelated code and destroy the
  whitespace-only diff that SC-004 depends on.

## Accepted deviations

None. All 107 files declared exactly one namespace block with the opening brace on its own line,
no `using` inside the block, and a four-space body indent, so every file converted cleanly.
