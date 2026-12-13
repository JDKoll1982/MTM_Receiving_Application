---
name: reduce-cognitive-complexity
description: 'Work through the SonarQube csharpsquid:S3776 cognitive-complexity findings in small verified batches — read the method, pick an extraction seam, refactor, prove the batch with build and tests, then re-scan. Use when asked to fix S3776, reduce cognitive complexity, refactor a method SonarQube flags as too complex, or clear the complexity backlog. Keywords: S3776, cognitive complexity, refactor long method, extract method, SonarQube critical issues, complexity backlog.'
license: MIT
---

# Reduce Cognitive Complexity (SonarQube S3776)

Take `csharpsquid:S3776` ("Refactor this method to reduce its Cognitive Complexity from X to the 15
allowed") to zero without changing what the application does.

This is a batching job, not a sweep. Every method needs a judgement about where to cut, and a cut can
silently change behaviour. Do a handful, prove them, then take the next handful.

## Why batches

- SonarQube is this repository's only analyzer. There is no build-time warning to catch a refactor that
  failed to reduce complexity, and no second opinion to catch one that changed behaviour.
- The feedback loop is minutes long: `Invoke-SonarScan.ps1` builds, runs the full suite, and uploads an
  analysis. It can only confirm a batch after the fact.
- The worst offenders (complexity 82, 62, 60) need their seams planned before any edit.
- Several sit on the receiving and reconciliation hot paths, where reordering one guard turns a
  validation message into an exception.

## Before the first edit

- `git status` must be clean or understood. Never stack a batch on unrelated work.
- `sonar auth status` reports connected.
- SonarQube for IDE is in connected mode (`sonarlint.connectedMode.project` in `.vscode/settings.json`).
  That is the only fast feedback available: the rule re-evaluates while you edit.
- Fetch the live list, never the stored one:

```powershell
sonar api get "/api/issues/search?componentKeys=MTM_Receiving_Application&resolved=false&rules=csharpsquid:S3776&ps=500"
```

Parse `from N to the 15 allowed` out of each message, sort ascending, take the lowest 5 to 8 that match
the module you are working on. [work-list.md](./references/work-list.md) records where the work was, not
where it is: line numbers move on the first edit.

Skip `MTM_Database_Deployment/`; that project is outside the SonarQube scope.

## Per method: read, then cut

1. **Read the whole method**, not the reported line. S3776 points at the declaration.
2. **Read the callers** to learn what the method already guarantees on entry.
3. **Note every exit path**: return values, early returns, `throw`, field writes, observable property
   sets. That list is the behaviour you must preserve exactly.
4. **Pick the seam**, in this order of preference:
   - a nested block that runs one nesting level deep and produces one result — extraction resets nesting
     to zero, so this removes the most complexity per edit;
   - a group of statements that share one guard;
   - one `case`, or one branch of a long `if / else if` chain;
   - a cohesive sequence with an obvious name (`BuildSelectionSummary`, `MapRowToModel`).
5. **Extract** into a `private` method on the same type. Instance state means an instance method; pure
   logic means `static`.

Never cut a block that shares a `try`/`catch` with the code around it, declares `out`/`ref` locals used
after the cut, sits inside a `lock`, or relies on short-circuit evaluation you would split (`x != null &&
x.Foo()` hoisted into a call that no longer runs conditionally).

## Rules that make the extraction safe

- Keep the original statement order and leave every `await` where it was. No `Task.WhenAll` for
  sequential awaits.
- Pass the values the helper needs, not the whole view model or service.
- Return one result. No `out` parameters to smuggle a second one back.
- Do not introduce a lambda or local function just to avoid a parameter; both add complexity back.
- Do not turn a property into a method here. Collection-copying properties are `S2365`, a separate job.

## Verify, per batch

Inner loop, per method: the IDE underline clears. If it does not, you did not remove enough nesting —
find a second seam instead of flattening unrelated code.

Batch gate:

```powershell
dotnet build MTM_Receiving_Application.slnx
dotnet test  MTM_Receiving_Application.Tests/MTM_Receiving_Application.Tests.csproj
```

Both clean. The solution excludes the test project, so the build alone proves nothing about tests.
`ConventionGuardTests` runs inside the suite and fails the batch if a naming, spacing, or async rule was
broken. If a test fails, fix the refactor, never the test.

End of session, not end of every batch:

```powershell
pwsh -NoProfile -File Invoke-SonarScan.ps1
```

Then re-run the query. The batch's issues gone, no new `S3776` created — a helper that is itself too
complex only shows up here.

## Hard limits

- No change to public API, XAML bindings, DI registrations, contract or interface signatures, or
  anything under `Database/`.
- No new package, analyzer, linter, or lint config. SonarQube stays the only one.
- No drive-by improvements: no renames, no fixed edge cases, no `==` to `string.Equals`, no new logging.
  Found a real bug? Stop, report it, leave the code alone.
- Do not touch files outside the batch.

## Conventions the refactor must not break

- Flow stays View -> ViewModel -> Service -> DAO -> Database. A view model never calls `Dao_*` or
  `Helper_Database_*`.
- `s_camelCase` for private static fields, `_camelCase` for private instance fields.
- File-scoped namespaces. Task-returning methods end in `Async`; a view model method is never
  `async void`.
- Business logic stays out of `.xaml.cs`. Move it to the view model, not to another code-behind helper.
- Rebuild an `ObservableCollection` by replacing the instance, not with `Clear()` plus an `Add` loop.
- DAOs return `Model_Dao_Result` / `Model_Dao_Result<T>`. MySQL writes go through stored procedures;
  Infor Visual is read-only.
- If no XAML change is needed, make none.

## Stop and defer

Leave a method unfixed, record it, move on when:

- dropping below 15 would need a behaviour change, a public signature change, or a XAML binding change;
- the method is one `switch` over an enum with a single statement per branch, so the only seam is the
  whole method;
- the method is generated, or a `partial` half whose counterpart you cannot see.

## Output

- The batched code changes.
- An entry per batch in `docs/development/cognitive-complexity-reduction.md`:

  | Method | File | Before | After | Extraction | Date |
  | --- | --- | --- | --- | --- | --- |

  Plus a deferred table with the reason for anything skipped.
- A closing count, for example `S3776: 85 -> 71`.

## Done

- The query returns `"total":0`, or every survivor is in the deferred table with a reason.
- Solution build and test-project build and run are clean.
- The uploaded analysis shows no new issue of any rule attributable to the refactors.

Deeper background, the rule's own counting rules, and the 2026-12-12 inventory:
[work-list.md](./references/work-list.md).
