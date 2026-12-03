<!-- csharp-xaml-graph: generated glossary; edits are replaced on the next update. -->

# C#/XAML Dependency Graph glossary — risks

This is the dictionary for the **risk spots** the C#/XAML Dependency Graph extension reports in its logic workflows. Read it before acting on a risks export, or on the `riskSpots` array of a sequence export.

The catalogue holds 7 rules. Each one leaves a failure alone when something else in the code already answers it — an empty catch inside a retry loop, a cancelled wait, a step nested in another handler, or a statement after the `try` that states the default — so "no risk" means "no unexplained risk" rather than "no `try`".

## How a risk appears in an export

| Export | Where | What it carries |
| --- | --- | --- |
| `<sequence>-risks.json` | top-level array | `rule` (the id), `file`, `line`, `step`, `subject`, `detail` — one row per spot the rules found on that sequence |
| `<sequence>-risks.csv` | columns | `rule`, `file`, `line`, `step`, `subject`, `detail` |
| `<sequence>-risks.md` | list | `` `rule` at file:line — detail `` |
| `<sequence>.json` | `riskSpots[]` | the same spots with the id in `ruleId` and the owning step in `stepId`; a step also lists its spots in `riskIds` |
| `repo-risks.json` | `riskSpots[]` | `rule`, `title`, `severity`, `file`, `line`, `subject`, `detail`, plus `filesScanned`, `truncated` and `totalRisks` — every spot in the checkout, not just one sequence |
| `repo-risks.csv` | columns | `rule`, `severity`, `file`, `line`, `subject`, `detail` |

The same spot is written as `rule` in the report formats and as `ruleId` in the sequence export. `step` is the label of the drawn step that contains the line, or empty when no drawn method does; `subject` is only set by `workflow.unenforced-convention`, where it names the published convention behind the finding.

## How to read the severity

`high`, `medium` and `low` are fixed per rule in the catalogue. `high` marks a failure that can be lost or a method the runtime cannot observe; `medium` marks a failure that has somewhere to go but does not get there, or a documented convention the code does not follow.

## Rules

### `workflow.swallowed-catch` — A catch that does nothing hides the failure

- **Category**: Project files
- **Severity**: `high`
- **What it means**: A catch clause that handles nothing lets a failure pass as success.
- **It fires on**: A catch clause whose body declares no statement, where the failure has no outcome outside it: no cancellation, no enclosing loop or handler, and nothing after the try.
- **It points at**: the catch clause
- **Source**:
  - Microsoft Learn — *Best practices for exceptions*: "Catch only the exceptions that you can handle, and handle them." (https://learn.microsoft.com/dotnet/standard/exceptions/best-practices-for-exceptions)

### `workflow.catch-all` — A catch with no type catches everything

- **Category**: Project files
- **Severity**: `high`
- **What it means**: A catch clause that names no exception type and does nothing lets every failure, including a bug, pass as success with nothing recorded.
- **It fires on**: A catch clause with no exception type whose body holds neither a statement nor a comment.
- **It points at**: the catch clause
- **Source**:
  - Microsoft Learn — *CA1031: Do not catch general exception types*: "Do not catch System.Exception or System.SystemException." (https://learn.microsoft.com/dotnet/fundamentals/code-analysis/quality-rules/ca1031)

### `workflow.fire-and-forget` — An async call that is never awaited

- **Category**: Async
- **Severity**: `medium`
- **What it means**: Calling an async method without awaiting it leaves its failure nowhere to go.
- **It fires on**: An expression statement whose call targets a name ending in Async, other than the tail of a fluent chain whose inner call did the work.
- **It points at**: the unawaited call
- **Source**:
  - Microsoft Learn — *Asynchronous programming with async and await*: "If the method that calls an async method does not await it, the call returns before the work finishes." (https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/)

### `workflow.async-void` — async void outside an event handler

- **Category**: Async
- **Severity**: `high`
- **What it means**: An async void method that is not an event handler cannot be awaited or observed.
- **It fires on**: A method that is async, returns void, is not a framework override, and does not take the (object sender, event args) handler shape.
- **It points at**: the method declaration
- **Source**:
  - Microsoft Learn — *Async return types*: "Async methods that return void are intended for event handlers." (https://learn.microsoft.com/dotnet/csharp/asynchronous-programming/async-return-types)

### `workflow.uncovered-throw` — A throw the enclosing try cannot catch

- **Category**: Project files
- **Severity**: `medium`
- **What it means**: A throw inside a try whose catches cannot cover that exception escapes the sequence.
- **It fires on**: A throw outside any catch, in a try whose catches do more than rethrow, whose type no catch on that try names or covers.
- **It points at**: the throw statement
- **Source**:
  - Microsoft Learn — *Exception handling*: "A catch block handles the exception it names, or a type it derives from." (https://learn.microsoft.com/dotnet/csharp/fundamentals/exceptions/exception-handling)

### `workflow.placeholder` — A step that is still a placeholder

- **Category**: Project files
- **Severity**: `high`
- **What it means**: A step that throws NotImplementedException or carries a TODO has not been written yet.
- **It fires on**: A NotImplementedException creation, or a TODO comment that is the method body's only content, outside the one-way arm of an IValueConverter.
- **It points at**: the placeholder statement
- **Source**:
  - Microsoft Learn — *NotImplementedException Class*: "The exception that is thrown when a requested method or operation is not implemented." (https://learn.microsoft.com/dotnet/api/system.notimplementedexception)

### `workflow.unenforced-convention` — A documented convention nothing enforces

- **Category**: Project files
- **Severity**: `medium`
- **What it means**: The repository documents a convention that the code on this sequence does not follow.
- **It fires on**: A credential-shaped path, or a project with nullable disabled. Code-behind thickness is not judged here: the Conventions feature owns that subject, and a statement count cannot tell control-tree work from logic that could move to a view model.
- **It points at**: the file the convention is judged on
- **Subject**: `project.nullable-enabled` — the published convention the spot is judged against
- **Source**:
  - Microsoft Learn — *Nullable reference types*: "Nullable annotations describe which values may be null." (https://learn.microsoft.com/dotnet/csharp/nullable-references)

