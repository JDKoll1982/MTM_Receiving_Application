---
description: 'Set up the MTM Workflow Screenshots library in any WinUI 3 host app: project reference and DI, title-bar button, settings page, step and trigger reporting, and the repo-local workflow-triggers.json auto-detection file.'
applyTo: '**/*.cs, **/*.xaml, **/*.csproj, **/*.json'
---

<!--
[DOC-META-START]
- File Name: workflow-screenshots-library.instructions.md
- Description: Generic host setup for the MTM Workflow Screenshots library: reference and DI, title-bar button, settings page, workflow step and trigger reporting, and the repo-local workflow-triggers.json auto-detection file.
- Last Updated: 2026-12-30
- Quick TOC:
  - Line 31-36: # Workflow Screenshots Library Integration
  - Line 37-48: ## Integration Checklist
  - Line 49-55: ## Prerequisites
  - Line 56-66: ## Reference the Library
  - Line 67-85: ## Register the Services
  - Line 86-128: ## Add the Title-Bar Button and Attach the Service
  - Line 129-156: ## Add the Settings Page
  - Line 157-177: ## Report Workflow Steps
  - Line 178-216: ## Report Workflow-Start Signals
  - Line 217-295: ## Create workflow-triggers.json
  - Line 296-320: ## Repo Root and Output Settings
  - Line 321-362: ## Output Layout and Annotation Workflow
  - Line 363-384: ## Verification Checklist
  - Line 385-404: ## Troubleshooting
  - Line 405-416: ## See Also
- Critical Notes: workflow-triggers.json lives in the screenshots output folder (default docs/Tutorial Screenshots), not the repo root. Auto-detection is suggest-only and skips workflow folders that already exist. HostCall and PageNavigation triggers require the host to call NotifyWorkflowTrigger (NotifyWorkflowStepAsync also raises HostCall).
[DOC-META-END]
-->

# Workflow Screenshots Library Integration

This guide wires the reusable `MTM_WinUI3_Library.Workflow_Screenshots` library into a WinUI 3 host
application and configures its repo-local `workflow-triggers.json` auto-detection. It is
host-agnostic: substitute the host's own project names, page names, and workflow names.

## Integration Checklist

1. Reference `MTM_WinUI3_Library.Workflow_Screenshots` from the host project.
2. Register the services with `AddWorkflowScreenshots`.
3. Add the `WorkflowScreenshotTitleBarButton` control to the host title bar and call `Attach(this)`.
4. Add `View_WorkflowScreenshots_Settings` to the settings shell.
5. Report workflow steps with `NotifyWorkflowStepAsync`.
6. Report workflow-start signals with `NotifyWorkflowTrigger` where the library cannot observe them.
7. Create `workflow-triggers.json` inside the screenshots output folder.
8. Confirm the repo root resolves and turn on per-repo auto-detection in the initialize window.
9. Annotate raw captures with `workflow-shots` after the run.

## Prerequisites

- Windows 10 1809 or later (x64), .NET 10 SDK, and Windows App SDK 2.7.0.
- A checkout of `MTM_WinUI3_Library` reachable from the host repository.
- The host project targets a compatible Windows TFM (for example
  `net10.0-windows10.0.22621.0`) with `UseWinUI` enabled.

## Reference the Library

Add a `ProjectReference` to the WinUI library project; the Core project flows in transitively.
Adjust the relative path to where `MTM_WinUI3_Library` sits relative to the host repository.

```xml
<ItemGroup>
  <ProjectReference Include="..\MTM_WinUI3_Library\MTM_WinUI3_Library.Workflow_Screenshots\MTM_WinUI3_Library.Workflow_Screenshots.csproj" />
</ItemGroup>
```

## Register the Services

Call `AddWorkflowScreenshots` from the host composition root. `AppName` is written into every
manifest.

```csharp
using MTM_WinUI3_Library.Workflow_Screenshots.Infrastructure;

services.AddWorkflowScreenshots(options =>
{
    options.AppName = "<Host application display name>";
});
```

`AddWorkflowScreenshots` registers the singleton `IService_WorkflowScreenshotService`, the
settings store, workspace, session, window capture, image diff, window hooks, UI observer, and the
transient settings page (`View_WorkflowScreenshots_Settings` and
`ViewModel_WorkflowScreenshots_Settings`).

## Add the Title-Bar Button and Attach the Service

Add the button namespace and control to the host main window's title bar area:

```xml
xmlns:wfs="using:MTM_WinUI3_Library.Workflow_Screenshots.Controls"

<wfs:WorkflowScreenshotTitleBarButton
    x:Name="WorkflowScreenshotButton"
    VerticalAlignment="Center" />
```

The button opens the initialize window on click. It shows a green dot when repo auto-detection is
enabled for the current repo and a configured workflow is triggered or a capture session is
running. It shows a red recording dot while a manual capture session is active with auto-detect
off. The tooltip and accessibility name report the triggered or captured workflow.

Inject the service as an optional constructor dependency and attach it after
`InitializeComponent()` has created the window content:

```csharp
using MTM_WinUI3_Library.Workflow_Screenshots.Services;

private readonly IService_WorkflowScreenshotService? _workflowScreenshotService;

// Add to the constructor parameter list:
//   IService_WorkflowScreenshotService? workflowScreenshotService = null
_workflowScreenshotService = workflowScreenshotService;

if (_workflowScreenshotService is not null)
{
    WorkflowScreenshotButton.Service = _workflowScreenshotService;
    _workflowScreenshotService.Attach(this);
}
```

- Call `Attach(this)` once on the UI thread after the window content exists. The service hooks
  `hostWindow.Content` for pointer/key activity, registers the global hotkeys, and starts the UI
  observer.
- Keep the constructor parameter optional (`= null`) so design-time and tests still construct the
  window.
- Default global hotkeys: **Capture Now** `Ctrl+Shift+F9` and **Start / Stop** `Ctrl+Shift+F10`.
  Registration failures (another app owns the chord) surface in `HotkeyStatus`, the settings page,
  and the initialize window.

## Add the Settings Page

Add a navigation entry or tile in the host settings shell that opens
`View_WorkflowScreenshots_Settings`.

- Create the page through the DI container so `ViewModel_WorkflowScreenshots_Settings` is injected,
  for example with `ActivatorUtilities.CreateInstance<View_WorkflowScreenshots_Settings>(serviceProvider)`,
  then assign it to the settings frame.
- If the settings shell looks up a header title and subtitle by page type name, add an entry for
  `View_WorkflowScreenshots_Settings`.
- The settings page edits the per-user file
  `%LOCALAPPDATA%\MTM_WinUI3_Library\Workflow_Screenshots\settings.json`. Selecting Save reloads
  hotkeys through `IService_WorkflowScreenshotService.ApplySettings()`.

Settings keys and defaults:

| Setting | JSON key | Default | Notes |
| --- | --- | --- | --- |
| Capture Now hotkey | `captureNowHotkey` | `Ctrl+Shift+F9` | Modifiers plus key |
| Start / Stop hotkey | `toggleSessionHotkey` | `Ctrl+Shift+F10` | Must differ from Capture Now |
| Auto capture on UI change | `autoCaptureOnUiChange` | `true` | Toggle |
| Auto capture settle delay | `autoCaptureSettleDelayMs` | `700` | 100–5000 ms |
| Minimum screen change | `autoCaptureMinimumChangePercent` | `1.5` | 0–100 % |
| Repository root override | `repoRootOverride` | blank | Blank uses env var or `.git` detection |
| Output folder | `outputFolderRelativePath` | `docs/Tutorial Screenshots` | Relative to repo root |
| Step file padding | `stepNumberPadding` | `3` | 1–6 digits |
| Auto-detect per repo | `autoDetectWorkflowsByRepo` | per repo | Toggled in the initialize window; keyed by normalized repo root |

## Report Workflow Steps

At each meaningful workflow step call `NotifyWorkflowStepAsync`. Pass `isWorkflowComplete: true`
on the final step to capture it and stop the session.

```csharp
if (_workflowScreenshotService is not null)
{
    _ = _workflowScreenshotService.NotifyWorkflowStepAsync(
        stepName,
        isWorkflowComplete: isLastStep);
}
```

- While a session is active, the call captures after a short settle delay with trigger
  `WorkflowStep` (filters out captures below the minimum change threshold).
- `isWorkflowComplete: true` marks the final semantic step, bypasses the change threshold, and
  records workflow completion only after the frame is saved. Completion is stored separately from
  `endedAtUtc` as `completion: "completed"` and `workflowCompletedAtUtc`; stopping manually without
  a completed final step records `completion: "incomplete"`.
- If the final capture is unavailable or fails, the session stays open and the initialize window
  shows **Retry final step** and **Finish incomplete** (`RetryFinalStepAsync` and
  `FinishWorkflowIncompleteAsync`). The window also reports distinct outcomes for saved, below
  threshold, unavailable, failed, canceled, inactive and superseded captures.
- While idle, the call is still reported as a `HostCall` trigger signal carrying `stepName`; the
  initialize window consumes it for auto-detection. Hosts without step hooks still get
  `WindowTitle`, `UiChange`, and `Hotkey` signals automatically.

## Report Workflow-Start Signals

Auto-detection consumes a typed signal. Some signals are produced by the library; `HostCall` and
`PageNavigation` must be raised by the host.

| Trigger kind / JSON `kind` | Signal source | Required host work |
| --- | --- | --- |
| `WindowTitle` / `windowTitle` | Host window title, read when the initialize window opens and on UI activity | None |
| `UiChange` / `uiChange` | UI observer and pointer/key activity while the initialize window is open and idle | None |
| `Hotkey` / `hotkey` | Start / Stop hotkey when it opens the initialize window | None |
| `HostCall` / `hostCall` | `NotifyWorkflowStepAsync` (value = step name) or explicit `NotifyWorkflowTrigger` | Call the step API at workflow steps and/or send a start token |
| `PageNavigation` / `pageNavigation` | Explicit `NotifyWorkflowTrigger` only | Call when the host navigates to a page or view |

Send a page navigation or an explicit workflow-start token:

```csharp
using MTM_WinUI3_Library.Workflow_Screenshots.Core.Models;

workflowScreenshotService.NotifyWorkflowTrigger(
    Enum_WorkflowScreenshotTriggerKind.PageNavigation,
    "OrdersPage");

workflowScreenshotService.NotifyWorkflowTrigger(
    Enum_WorkflowScreenshotTriggerKind.HostCall,
    "Orders.Start");
```

- The library keeps a bounded history of recent `WindowTitle`, `PageNavigation`, and `HostCall`
  signals, so opening the initialize window or turning auto-detect on after navigating or stepping
  through a workflow still proposes the most recent matching workflow. `UiChange` and `Hotkey`
  are live-only signals. Opening the initialize window also emits the current `WindowTitle`
  signal.
- The initialize window ignores live signals while a capture session is running, while
  auto-detect is off, or when auto-detect is off for the resolved repo.
- `IService_WorkflowScreenshotService.WorkflowTriggerSignal` exposes every signal if the host needs
  to observe them directly.
- Use stable, specific values (a page route/type name, a workflow-start key, or the exact step name)
  and mirror them in `workflow-triggers.json`.

## Record App Log Events

The capture session writes `<Workflow>.activity.json` beside the manifest. It contains one ordered
`events` array for the whole recording (`sessionStarted` through `sessionStopped`) with `category`
values `Mouse`, `Keyboard` and `App`. Mouse and keyboard actions in the host application's windows
(including secondary windows and popups) are recorded automatically by the library while a session
is active.

Forward host log events while a session is active with `RecordAppLogEvent`:

```csharp
workflowScreenshotService.RecordAppLogEvent(
    "INFO",
    "Saved 8 labels",
    "Receiving",
    new Dictionary<string, object?> { ["count"] = 8 });
```

`RecordAppLogEvent(severity, message, context, properties, exception)` is a no-op while idle and does
not throw. In the MTM Receiving host, `Service_LoggingUtility` and its Serilog sink already forward
app log events. The library also writes `captureSaved`, `workflowStep`, `workflowTrigger`,
`workflowCompleted`, `workflowIncomplete` and session lifecycle events into the same file. Activity
files are private capture evidence: keep them with the raw workflow files and do not include them in
public exports.

## Create workflow-triggers.json

The auto-detection file is repo-local and lives in the screenshots output folder, beside the
workflow folders, not at the repo root. With the default output setting this is:

```text
<repo root>/docs/Tutorial Screenshots/workflow-triggers.json
```

If the output folder is changed in settings, move the file to that folder (`Load` resolves it as
`<repo root>/<outputFolderRelativePath>/workflow-triggers.json`).

### Example

```json
{
  "schemaVersion": 1,
  "workflows": [
    {
      "name": "Orders Guided",
      "triggers": [
        { "kind": "hostCall", "value": "Orders.Start" },
        { "kind": "pageNavigation", "value": "Orders*" },
        { "kind": "windowTitle", "value": "*Orders*" }
      ]
    },
    {
      "name": "Inventory Count",
      "triggers": [
        { "kind": "hostCall", "value": "Inventory.Start" },
        { "kind": "uiChange" },
        { "kind": "hotkey" }
      ]
    }
  ]
}
```

### Fields

- `schemaVersion` — integer, currently `1`.
- `workflows` — ordered array of workflow entries. Trigger matching checks the array in order.
- `workflows[].name` — the workflow name used for the folder and file names. It must pass
  `Helper_WorkflowScreenshotName.TryNormalize`: 1–80 characters, none of `\ / : * ? " < > |`, no
  trailing space or period, not `.` or `..`, and not a Windows reserved device name (`CON`, `PRN`,
  `AUX`, `NUL`, `COM1`–`COM9`, `LPT1`–`LPT9`).
- `workflows[].id` — optional stable workflow identifier, preserved across display-name changes.
- `workflows[].aliases` — optional array of historical folder names. An alias folder that already
  exists is treated as occupied just like `name`, so renamed workflows are not re-detected.
- `workflows[].triggers` — one or more trigger objects for that workflow.
- `triggers[].kind` — one of `windowTitle`, `pageNavigation`, `uiChange`, `hostCall`, or `hotkey`.
  Reading is case-insensitive, so the enum spelling (`WindowTitle`, `PageNavigation`, `UiChange`,
  `HostCall`, `Hotkey`) is also accepted.
- `triggers[].value` — optional wildcard pattern for `WindowTitle`, `PageNavigation`, and
  `HostCall`. `*` matches any sequence of characters, `?` matches one character, and matching is
  case-insensitive. Omit it (or leave it blank) to match any value of that kind. `UiChange` and
  `Hotkey` ignore `value` and match any signal of their kind.

### Matching Rules

- On each signal, the initialize window scans `workflows` top to bottom and selects the first
  workflow that has a matching trigger and whose output folder
  `<repo root>/<output folder>/<name>` (or any alias folder) does not already exist. Existing
  workflow folders are skipped, so a completed or partially captured workflow is never
  re-detected.
- Auto-detection is suggest-only. It prefills the **Workflow name** field and makes that field
  read-only; the operator still clicks **Start Capture**. Capture never starts automatically.
- When the initialize window opens with auto-detect on, it resolves the most recent remembered
  `WindowTitle`, `PageNavigation`, or `HostCall` signal to a matching workflow. A newer unmatched
  `PageNavigation` clears an older suggestion instead of leaving stale context. If none of the
  recent signals matches, it proposes the first configured workflow whose folder does not exist. A
  later matching signal switches the proposal to its workflow.
- Specific signals (`WindowTitle`, `PageNavigation`, `HostCall`) outrank `Hotkey`, which outranks
  `UiChange`, so an incidental UI change does not overwrite a specific match.
- The **Why this name?** card explains the proposed match: origin, signal value, exact or wildcard
  pattern, skipped occupied names and fallback reason. When the exact rule points at an existing
  folder, **Start new take** offers the next free normalized take name (for example
  `Name - Take 2`) without deleting the previous run, and **Use wildcard match** switches to a
  broader wildcard candidate when one is available. **Review matching rules** expands the full
  explanation. **Start Over** still requires confirmation before deleting an existing folder.
- If `workflow-triggers.json` is missing, unreadable or invalid JSON, or every configured workflow
  folder already exists, the window shows a status message and leaves the name field editable for
  manual entry. Manual names still obey the workflow naming rules.
- The config store caches by repository root, output path and file modification stamp. Editing the
  JSON is picked up automatically when the stamp changes, and `Refresh()` forces a reload. Unknown
  JSON properties are ignored, comments are skipped, and trailing commas are allowed.
- Auto-detect is enabled per repository root by the **Auto-detect workflow from this repo** toggle
  in the initialize window. The library stores it in `settings.json` under
  `autoDetectWorkflowsByRepo`; it defaults to off for a repo until toggled on.

## Repo Root and Output Settings

The library resolves the repository root in this order — the first resolved value wins:

1. `repoRootOverride` in the settings page (the directory must exist).
2. `MTM_WORKFLOW_SCREENSHOTS_REPO_ROOT` environment variable (the directory must exist).
3. Walk up from `AppContext.BaseDirectory` to the first `.git` file or folder.
4. Walk up from `Environment.CurrentDirectory` to the first `.git` file or folder.

A development build running from `bin\...` under the repository resolves automatically. The
initialize window shows an **Output folder** summary and a warning InfoBar when the repo root
cannot be resolved; fix it in the settings page override or the environment variable.

Default capture behaviour:

- **Initial capture:** step 1 is captured shortly after the session starts (trigger `SessionStart`).
  The capture gate stays held during the initial delay, so a fast first step cannot be recorded
  ahead of `SessionStart`.
- **Automatic capture on screen change:** after the UI settles (`autoCaptureSettleDelayMs`, default
  700 ms), the host window is captured and compared with the previous capture; it is saved only
  when the changed-pixel percentage meets `autoCaptureMinimumChangePercent` (default 1.5 %).
  Trigger `UiChange`. Transient windows (open ComboBox dropdowns, Flyouts, MenuFlyouts and context
  menus) are composited into their owner window capture instead of being saved separately.
- **Interactive state changes:** UI Automation show, state, value, selection and invoke events are
  observed as well as pointer/key activity. Opening a ComboBox or flyout, or changing a checkbox,
  toggle button, ToggleSwitch, radio button, slider or selection, triggers an automatic capture
  even when the changed pixels are below the normal screen-change threshold.
- **Explicit steps:** `NotifyWorkflowStepAsync` captures with trigger `WorkflowStep`. A final
  semantic step (`isWorkflowComplete: true`) bypasses the threshold.
- **Manual:** the **Capture Now** hotkey or button captures immediately (trigger `Manual`).
- **Stop:** the Start / Stop hotkey, **Stop Capture**, or a saved `isWorkflowComplete: true` step
  ends the session. A pending failed final step can be retried or finished as incomplete.
  **Start Over** deletes the existing workflow folder and restarts at step 1.
- **Superseded work:** session-generation checks run across the gate, settle delay, capture, write
  and stop, so a delayed task from an earlier session cannot save to or close a newer session.
- **File safety:** raw PNGs are written via temporary files and promoted atomically. Opening a
  workflow for review is observational: it never removes or moves raw files. Manifest-unlisted
  PNGs stay in `raw/` and appear after the recorded steps with a warning; missing manifest raw
  files are reported. Explicit raw recovery is a separate maintenance operation, not part of review.

## Output Layout and Annotation Workflow

Everything is written under `<repo root>/<output folder>` (default `docs/Tutorial Screenshots`):

```text
docs/Tutorial Screenshots/
  workflow-triggers.json              # repo-local auto-detection config
  {WorkflowName}/
    {WorkflowName}.json               # manifest: workflow, app, timestamps, completion, steps
    {WorkflowName}.activity.json      # mouse/keyboard/app event timeline for the session
    {WorkflowName}.annotations.json   # agent-authored annotation spec
    {WorkflowName}.review.json        # review sidecar: decisions, alt text, blocking issues
    raw/
      {WorkflowName}-001.png
      {WorkflowName}-002.png
      ...
    annotated/
      {WorkflowName}-001.png          # rendered by workflow-shots
      ...
```

The manifest records each step's number, file name, UTC timestamp, trigger
(`SessionStart`, `WorkflowStep`, `UiChange`, `Manual`), optional step name, and window title. It
also records `completion` (`inProgress`, `completed`, `incomplete`), `workflowCompletedAtUtc` and
`endedAtUtc` as separate values.

Raw captures are intentionally unmarked. Annotate and render them with the CLI project
`MTM_WinUI3_Library.Workflow_Screenshots.Cli` (assembly `workflow-shots`) from the library
checkout:

```powershell
dotnet run --project <library-root>\MTM_WinUI3_Library.Workflow_Screenshots.Cli -- scaffold-spec --workflow-dir "<repo>\docs\Tutorial Screenshots\<WorkflowName>"
dotnet run --project <library-root>\MTM_WinUI3_Library.Workflow_Screenshots.Cli -- validate --workflow-dir "<repo>\docs\Tutorial Screenshots\<WorkflowName>"
dotnet run --project <library-root>\MTM_WinUI3_Library.Workflow_Screenshots.Cli -- render --workflow-dir "<repo>\docs\Tutorial Screenshots\<WorkflowName>"
```

- `scaffold-spec` creates `{WorkflowName}.annotations.json` with one entry per raw PNG; pass
  `--force` only when intentionally replacing an existing spec.
- `validate` and `render` share the same preflight: schema version, leaf source/output names,
  case-insensitive output uniqueness, decoded bounds, crop geometry, annotation and badge extents,
  caption extents, zoom targets, and zoom source/destination separation from redaction masks.
- `render` builds a sanitized intermediate with all redactions applied, samples zooms from that
  intermediate, draws annotations, applies a final solid-mask pass, stages the entire batch and
  promotes outputs only after every image succeeds. Raw PNGs are never modified. Use `--spec`,
  `--raw`, or `--annotated` only to override the defaults shown above; `--image <source.png>`
  renders a single image.
- Supported annotation objects: `titleBar`, `redactions`, `highlights`, `zooms`, `callouts`,
  `arrows`, and `captions`, with geometry in raw-image pixels. See the library's
  `docs/annotation-spec.md` for the full schema and `docs/examples/annotations.example.json` for a
  complete example.

### Review a workflow

Opening **Open previous run** in the initialize window opens the review surface for the previous
run instead of launching Explorer. The review window is backed by Core:

- It loads the manifest and raw frames observationally without removing or moving files, computes
  each source's SHA-256, orders manifest steps first then unlisted extras, and matches existing
  sidecar choices one-for-one by source hash. If pixels change, a new choice is created instead of
  reusing stale editorial decisions; identical-pixel frames keep separate choices.
- The surface opens in annotated mode with fit or actual-size zoom and previous/next keyboard
  navigation. If no annotated image exists it shows an empty state; Original must be chosen to
  view raw pixels and displays a private-data warning. Decode failures show an error, and frame
  changes return to annotated mode. Narrow widths split space between preview and scrollable
  editor; very narrow footers stack.
- Editors record decision (`undecided`, `keep`, `result`, `alternate`, `duplicate`, `transient`,
  `backtrack`, `missingEvidence`), visible state, instruction, alt text, privacy disposition,
  blocking flag and issue, and output name in `{WorkflowName}.review.json`.
- Checks recalculate immediately while editing. Selected frames without alt text, flagged blocking
  frames, explicit sidecar issues, and a full-workflow claim without completion block the review.
  Missing completion, privacy notes, decisions, annotation files, and unlisted captures are
  warnings. Closing with unsaved edits prompts Save draft, Discard changes, or Keep editing; a
  failed save leaves the editor open. Save draft writes the sidecar atomically and never places raw
  content in the export.

## Verification Checklist

- [ ] Host solution builds with the new `ProjectReference` and no new warnings or errors.
- [ ] Launching the host shows the workflow screenshot button in the title bar; clicking it opens
      the **Workflow Screenshots** initialize window.
- [ ] The settings shell opens `View_WorkflowScreenshots_Settings`, Save succeeds, and hotkey status
      reports successful registration.
- [ ] The initialize window shows the resolved **Output folder**; no repo root warning InfoBar is
      visible.
- [ ] With auto-detect off (or no `workflow-triggers.json`), a manual workflow name can be entered
      and **Start Capture** creates `raw/` and the manifest under the expected folder.
- [ ] `workflow-triggers.json` is placed in the output folder. With **Auto-detect workflow from
      this repo** on, a matching signal (including a recent navigation or host call that happened
      before the initialize window opened) prefills the workflow name and the field is read-only;
      existing workflow folders and aliases are skipped and the next available workflow is proposed.
- [ ] The **Why this name?** card explains the match and lets an occupied exact match start a new
      take or switch to a broader wildcard; a newer unrelated page navigation clears an older
      suggestion.
- [ ] An `HostCall` trigger matches the value sent through `NotifyWorkflowTrigger` or a step name
      sent through `NotifyWorkflowStepAsync`; a `PageNavigation` trigger matches the value sent
      through `NotifyWorkflowTrigger`.
- [ ] **Start Capture** saves the first `SessionStart` step; `NotifyWorkflowStepAsync` saves
      `WorkflowStep` steps; the final step with `isWorkflowComplete: true` bypasses the threshold,
      records completion only after saving, and stops the session. A failed or unavailable final
      capture shows **Retry final step** and **Finish incomplete**, and stopping manually records
      `completion: "incomplete"`.
- [ ] **Open previous run** opens the review surface in annotated mode without changing `raw/`
      bytes or names, and saves `{WorkflowName}.review.json`; missing completion is a warning and
      blocks a full-workflow claim until completion evidence is recorded. Closing unsaved edits
      prompts Save draft, Discard changes, or Keep editing.
- [ ] `workflow-shots validate` and `workflow-shots render` succeed and produce `annotated/`.
      Render rejects zoom/mask overlap and bad geometry before writing, and a failed batch leaves
      existing annotated outputs unchanged.

## Troubleshooting

- **Name field is read-only:** auto-detect is active and a workflow was proposed. Turn the
  **Auto-detect workflow from this repo** toggle off to type a name, or add another workflow entry
  whose folder does not exist.
- **"No workflow-triggers.json found ..."**: create the file at the path shown in the status message
  (default `docs/Tutorial Screenshots/workflow-triggers.json`), or fix the output folder setting so
  it points at the folder that holds the file.
- **"Could not read ..."**: fix the JSON syntax or file permissions at the path shown. The window
  falls back to manual naming until the file parses.
- **"No remaining workflows ..."**: every configured workflow folder already exists. Delete or
  rename the folder you want to recapture, add a new workflow entry, or turn auto-detect off.
- **"A workflow named ... already exists"**: choose another name, use **Start new take** to keep
  the existing run and start the next ` - Take N` folder, or use **Start Over**, which permanently
  deletes the existing workflow folder (raw and annotated captures).
- **Repo root warning InfoBar:** set **Repository root override** on the settings page to an
  existing repository root, or set `MTM_WORKFLOW_SCREENSHOTS_REPO_ROOT`. Auto-detection and capture
  require a resolved repo root.
- **Hotkey registration error:** another application owns the chord; change the Capture Now or
  Start / Stop combination on the settings page so they differ.

## See Also

- `MTM_WinUI3_Library/README.md` in the library checkout: host integration summary, capture
  behaviour, output layout, and settings reference.
- `MTM_WinUI3_Library/docs/annotation-spec.md`: full annotation spec (`{WorkflowName}.annotations.json`).
- `MTM_WinUI3_Library/docs/examples/annotations.example.json`: complete annotation example.
- `MTM_WinUI3_Library/MTM_WinUI3_Library.Workflow_Screenshots/Services/IService_WorkflowScreenshotService.cs`:
  host service contract.
- `MTM_WinUI3_Library/MTM_WinUI3_Library.Workflow_Screenshots.Core/Services/Service_WorkflowScreenshotTriggerDetector.cs`:
  trigger matching rules.
- `MTM_WinUI3_Library/MTM_WinUI3_Library.Workflow_Screenshots.Core/Services/Service_WorkflowScreenshotTriggerConfigStore.cs`:
  `workflow-triggers.json` path and loading.
