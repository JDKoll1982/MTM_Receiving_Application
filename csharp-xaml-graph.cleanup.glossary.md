<!-- csharp-xaml-graph: generated glossary; edits are replaced on the next update. -->

# C#/XAML Dependency Graph glossary — cleanup findings

This is the dictionary for the **cleanup findings** the C#/XAML Dependency Graph extension reports. Read it before acting on a `cleanup-findings.*` export, or on the `findings` array of a dependency-graph export.

A cleanup finding judges the graph — how types depend on each other — not the text. The conventions glossary judges the text; the two are kept apart so neither count dilutes the other.

## How a finding appears in an export

`cleanup-findings.json` carries `counts` (this file), `modelTotals` (the whole analysed workspace, so a small export is not mistaken for a quiet codebase), `findings[]` and only the `edges` its findings cite.

| Export | Where | What it carries |
| --- | --- | --- |
| `cleanup-findings.json` | `findings[]` | `id`, `kind`, `severity`, `title`, `detail`, `nodeIds`, `edgeIds` (a cycle), `location` (`file`, `line`), and `suppressed` / `suppressionReason` when a documented exception covers it |
| `cleanup-findings.json` | `counts` | `cycles`, `deadBindings`, `unboundViews`, `unusedTypes`, `unusedMembers` |
| `cleanup-findings.csv` | columns | `kind`, `severity`, `title`, `detail`, `file`, `line`, `types` |
| `cleanup-findings.md` | sections | counts per kind, then one row per finding |
| `dependency-graph*.json` | `findings`, `cleanup` | the same findings and counts over what that file covers |

A **suppressed** finding stays in the report with the reason the repository recorded: the extension reports it rather than hiding it, so silence never stands in for a decision. The `kind` is the stable id; the title is a sentence about the particular type or line.

## Kinds

### `cycle` — Types that depend on each other in a loop

- **What it means**: Two or more types reach each other in a circle, so each one depends on the other to exist or to work.
- **How it is decided**: A strongly connected component of the dependency graph across construction edges (`injects`, `constructs`, `composes`, `resolves`, `getservice`, `field`), binding edges (`binds`) and plain type references (`reference`), computed over the types that were drawn. Inheritance and template rows are excluded, because neither makes one type need another to be built. A type that depends on itself is a cycle of one.
- **How to read it**: `nodeIds` names the members of the loop and `edgeIds` names the edges that close it — which is why a findings report carries those edges even when their kind is switched off on the canvas. The severity says what the loop is made of: `high` when the construction edges inside the group form a loop of their own, so no member can be built first; `medium` when the loop closes through a plain reference and nothing is blocked; `low` when only low-confidence references (static access, `typeof`, an attribute) hold the group together, which is a tangle to unpick rather than a build failure. A group larger than 30 members is reported with the first 30, and the finding says so.

### `dead-binding` — An x:Bind path that cannot resolve

- **What it means**: A compiled `x:Bind` path names a member the bound type does not declare, so the binding fails silently at run time.
- **How it is decided**: Every `x:Bind` root and path segment is resolved against the members the bound type declares or inherits: the view itself for a page-level binding, and the template's own `x:DataType` for a binding inside a `DataTemplate`. Members the MVVM generators add (`[RelayCommand] Save` → `SaveCommand`, `[ObservableProperty] _x` → `X`) and positional record parameters count as declared. `{Binding}` and `{TemplateBinding}` are parsed and counted but never judged: they resolve against a run-time `DataContext` the extension does not model.
- **How to read it**: `high` when the root member itself is missing; `medium` when a later segment of the path is missing, or when a template row type lacks the root. `nodeIds` names the type that should have supplied the member (with the view, for a template row), and `location` is the line in the `.xaml` file that holds the binding.

### `unbound-view` — A view that binds a view model it never holds

- **What it means**: A view's markup binds `ViewModel.*` but the view declares no `ViewModel` member, so every one of those bindings is dead.
- **How it is decided**: A view node whose XAML binds a path rooted at `ViewModel`, where the view class declares neither a property nor a field named `ViewModel`.
- **How to read it**: Always `high`. `nodeIds` names the view and `location` is the first line of its XAML file, because the failure is about the view rather than about one binding.

### `unused-type` — A declared type nothing refers to

- **What it means**: A declared type is never referenced, so nothing in the analysed workspace needs it.
- **How it is decided**: A type with no incoming graph edge, not named in a `typeof`, not mentioned anywhere in the analysed text beyond its own declaration, not an application entry point, and not registered with the container. For a view, being hosted as an element in another view's markup (`<views:SetUpPanel />`) also counts as usage. An extension-method holder is credited to its methods. Test projects are excluded from the analysis, so a type exercised only by its tests is reported here.
- **How to read it**: Always `medium`. The title follows the type: `Unused view:`, `Unused class:`, `Unused record:` and so on. `nodeIds` names the type and `location` is its declaration. Treat it as a question to check rather than a delete verdict: a type used only by tests, by reflection or from markup outside the analysed set is a legitimate survivor.

### `unused-member` — A private member nothing reads or calls

- **What it means**: A private member's name occurs only where it is declared, so nothing in the analysed workspace reads or calls it.
- **How it is decided**: A private method, field or property whose identifier occurs once across the analysed text — at the declaration. Overrides, partial methods, generated members (`[RelayCommand]`, `[ObservableProperty]`), `[Conditional]` methods, property accessors, an entry-point `Main`, readonly fields, and members that markup binds to or handles are all excluded.
- **How to read it**: Always `low`. The title names the kind of member (`Unused method:`, `Unused field:`, `Unused property:`) and `location` is the member's own file and line, not the type's first file. A member of an unused type is reported once as the type, not again per member.

