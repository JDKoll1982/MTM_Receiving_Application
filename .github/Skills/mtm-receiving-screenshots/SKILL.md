---
name: mtm-receiving-screenshots
description: Select evidence, capture and annotate MTM Receiving, By Receiver and non-inventoried label workflows using the application's actual navigation and example library.
---

Read .github/instructions/tooling/workflow-screenshots-library.instructions.md and the adjacent mtm-screenshot-annotate skill. Verify the current branch, sibling reference and settings. Keep this skill local to Receiving.

## Capture

Use the test environment and synthetic data. Check the resolved repository and output folder in the camera window. Review docs/Tutorial Screenshots/workflow-triggers.json and the actual page tag and CurrentStepTitle. Suggestion is optional. Check the proposed name in **Why this name?** before Start Capture; it explains the matching origin, pattern, skipped occupied folders and fallback. If the exact folder exists, use **Start new take** to preserve the previous run and start a fresh ` - Take N` folder, or **Use wildcard match** for a broader candidate. Start Over deletes the workflow tree after confirmation. Allow initial capture to settle. Auto-capture also includes open ComboBox dropdowns, Flyouts, MenuFlyouts and popup menus, plus checkbox, toggle button, ToggleSwitch, radio button, slider and selection changes; use Ctrl+Shift+F9 for a critical confirmation or any state an automatic event missed and Ctrl+Shift+F10 for session control if still assigned. Verify the manifest completion state after the final step; if the final capture fails or is unavailable, use **Retry final step** or **Finish incomplete**. Every session also writes `<Workflow>.activity.json` beside the manifest from Start Capture through Stop, recording mouse actions, keyboard actions and app log events; keep it with the raw evidence, never edit it by hand, and treat a missing or truncated activity log as an incomplete recording. Open the previous run in the review window to inspect annotated frames, inspect Original only when raw pixels are needed, and save decisions and alt text to `<Workflow>.review.json` without changing raw files or the activity log. Do not assume a modal or final state was captured. Never submit a real transaction for documentation.

## Reproduce the examples

From the Receiving root use the following setup, then run the adjacent skill's PowerShell block. Change $key to 0-pair, 1 or 2 for the other sets. Each is a separate preview. Never replace the existing seven-image spec with a subset.

```powershell
$skill = (Resolve-Path .github/Skills/mtm-screenshot-annotate).Path
$examples = (Resolve-Path .github/Skills/mtm-receiving-screenshots/examples).Path
$cli = (Resolve-Path ../MTM_WinUI3_Library/MTM_WinUI3_Library.Workflow_Screenshots.Cli).Path
$key = '0'
$spec = Join-Path $examples "$key.json"
$name = (Get-Content -Raw $spec | ConvertFrom-Json).workflow
$workflow = (Resolve-Path "docs/Tutorial Screenshots/$name").Path
python -B "$skill/scripts/check.py" $workflow $spec --index "$examples/index.json"
if ($LASTEXITCODE) { throw 'Remeasure against current captures' }
```

Open examples/index.json for source hashes, alt text and preview IDs. The PNG figures are independently drawn proofs using the raw crops. The CLI is authoritative for final typography.

| Proof | What the agent should learn |
|---|---|
| 01 · 0 | Include nearby disabled actions for orientation. Keep the badge left of Add New Part. |
| 02 · 0 | Distinguish entering a Part ID from requesting a suggestion. Avoid a total step count. The dialog says four while its footer says three. |
| 08 · 0-pair | Alternate treatment of the same raw 002. Number Inventory Type before Home Location. Never duplicate a source in one spec. |
| 03 · 1 | Preserve both choices. Stay Here keeps the entry. For an exit tutorial explain the loss before highlighting Leave Non-Inventoried Labels. |
| 04 · 1 | Point beside Filter by anything. The workflow folder says Item Search while the visible page says Search Parts by Image. Follow the visible screen. |
| 05 · 1 | Confirm both save indicators. This does not establish that printing finished. |
| 06 · 2 | Mask the part and PO summary. The label count is distinct from quantity per load. |
| 07 · 2 | Keep Load #1 and the whole-number hint. Do not present this capture as a completed receipt. |

For Receiving By Receiver, compare 002, 003 and 005 before selecting a load frame. The sequence returns to load information after 004. Obtain the missing completion evidence before describing a full successful run. For item search distinguish transient filters from useful choices. Use the final state only for the result it shows. Update review decisions when raw files change.
