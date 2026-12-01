# Implementation Plan: Convention Cleanup 2 — File-Scoped Namespaces

## Summary

One whitespace-only conversion per file across 107 files. Grouped by module so each build is a
narrow slice, and ordered shell-first because `MainWindow` is the most-read file in the solution.
The only real risks are (a) a partial class split across files where only one file converts, and
(b) a `using` that only resolved because it sat inside the namespace block.

## Project Structure

| Area | Files | Notes |
| --- | --- | --- |
| `MainWindow.xaml.cs`, `MainWindow.Search.cs` | 2 | partial class — must convert together |
| `Module_Core/` | 52 | Behaviors 4, Contracts/Services 11, Contracts/ViewModels 1, Converters 10, Data 1, Helpers 2, Models 12, Services 11 |
| `Module_Receiving/` | 41 | Contracts 5, Models 10, Services 6, ViewModels 9, Views 11 |
| `Module_Dunnage/` | 7 | Contracts 2, Enums 1, Services 2, Views 2 |
| `Module_Shared/` | 5 | ViewModels 2, Views 3 |

Already file-scoped and out of scope: every `Module_Settings.*`, `Module_Volvo`,
`Module_Reconciliation`, `Module_Reporting`, `Module_Reprint`, `Module_Scanner`,
`Module_ShipRec_Tools`, `MTM_Database_Deployment`, and `Infrastructure/` file.

## Call paths

No call path changes. The conversion is a lexical rewrite:

```csharp
// before
namespace MTM_Receiving_Application.Module_Core.Behaviors
{
    public class AuditBehavior : IPipelineBehavior<,>
    {
        public async Task Handle(...) { ... }
    }
}

// after
namespace MTM_Receiving_Application.Module_Core.Behaviors;

public class AuditBehavior : IPipelineBehavior<,>
{
    public async Task Handle(...) { ... }
}
```

## States

| Surface | Before | After |
| --- | --- | --- |
| Namespace declaration | `namespace X { … }` | `namespace X;` |
| Body indentation | two levels inside a type | one level inside a type |
| Fully-qualified type names | unchanged | unchanged |
| `x:Class` in paired `.xaml` | unchanged | unchanged |

## Screens

No screen change. The `.xaml.cs` files listed (11 in `Module_Receiving/Views`, 2 in
`Module_Dunnage/Views`, 3 in `Module_Shared/Views`) convert their namespace only; the paired
`.xaml` `x:Class` string is identical before and after.

## Constitution Check

- **MVVM flow** — untouched; no type moves between layers.
- **`x:Bind` only** — no XAML edit; `x:Class` namespaces are unchanged.
- **Stored procedures only for MySQL writes** — no data-access edit beyond indentation.
- **DAO result pattern** — untouched.
- **`Async` suffix** — untouched.
- **Documentation duty** — FR-007 writes the rule into the instruction file.

### Complexity Tracking

No complexity added. `research.md` records any file that cannot convert, so the deviation list is
an artifact rather than folklore.
