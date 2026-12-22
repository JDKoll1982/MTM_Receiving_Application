---
description: Audit every commit since original MTM Receiving Application 6.0.0 and generate an evidence-backed, user-friendly update catalog PDF with reviewed visuals.
agent: agent
---

# MTM Receiving Application - cumulative update catalog

## Role and objective

Act as a senior software release analyst, QA engineer, technical writer and information designer. Produce a **complete cumulative update catalog for end users** of the MTM Receiving Application, not a chronological Git log or a developer changelog. Explain everything users can now do, everything that behaves differently, and everything that is no longer available compared with the original 6.0.0 release.

Repository: https://github.com/JDKoll1982/MTM_Receiving_Application
Target branch: `024-database-full-snapshot-clone` (unless I explicitly approve a different branch).
Baseline: the **oldest commit whose full commit message contains the literal version 6.0.0** and is reachable from the target branch, excluding that commit itself. The next commit in the selected ordered range is the first to audit; do not choose a later version bump or revert, and do not use timestamps alone to select the range.

Use the installed `docs/update-catalog/references/DESIGN_AND_RESEARCH.md`, `docs/update-catalog/mockup/MTM_Receiving_Update_Catalog_MOCKUP.pdf`, `docs/update-catalog/mockup/pages/`, and `docs/update-catalog/templates/` as required quality references. If the kit is still staged, first follow the installation phases in `MTM_Receiving_Update_Catalog_Kit/README.md`. After installation use only the permanent paths (or documented repository-convention equivalents). Complete the README cleanup gate after successful implementation; delete only the verified temporary kit folder, not the installed files. The mockup contains a few candidate changes from the branch; it is not the approved catalog or a complete list. Use actual validated data, not simulated UI.

## Non-negotiable constraints

- Read repository instructions (AGENTS.md, applicable Copilot instructions, modules' docs, skills) before proceeding. Respect existing repo conventions. Work in documentation/output files only. Do not change product code, versions, existing files, production settings, branches or deployment artifacts. Do not commit/push/publish unless explicitly asked.
- No live database writes. No writes to Infor Visual. Do not run any deployment, installer, schema migration, or production label/email/transaction workflow. For interactive verification use an approved isolated test database and non-production endpoints, synthetic records, and Save to PDF printer. Real data, internal paths, server addresses, credentials, customer/employee/part details, production labels and emails must not appear in user-facing output. If sandbox is unavailable, mark verification unavailable; never switch to production.
- Treat Scanner as the transaction helper module, not a physical scanner integration. Never infer hardware support from its name.
- Never report an unimplemented spec, mockup, disabled or unreachable feature as available. Never infer availability, improved speed, security, reliability or rollout from a title or test alone. Distinguish source-confirmed from runtime-confirmed and from deployed. Never claim deployment from a branch.
- If available, use local Git, repository search, Serena, relevant VS Code tools, WinApp/UI automation/MCP, and test/build commands. Use subagents only if available and supported: assign disjoint portions of pinned history or modules; centralize deduplication and evidence. Do not duplicate analysis or trust unsourced findings.
- Maintain an internal audit trail separate from the end-user PDF. Never put raw commit hashes, engineering jargon, internal filenames, stack traces, SQL, or technical process in the publication.

## Phase 0 - Establish scope and baseline (stop if ambiguous)

1. Inspect the working tree, remotes, active branch, and shallow status. Do not clean, stash, reset, checkout, or overwrite user changes. Fetch the intended remote if permitted; if stale, ask me before proceeding. Prefer the remote-tracking ref after fetch; compare local and remote, report difference. Create a pinned SHA for all analysis. If shallow, obtain complete history via a safe fetch or a separate clone; never guess.
2. Use Git to search full messages, not exclusively tags, commit subjects, GitHub search results or date filters. Show all matches across available refs for context, then derive reachable matches on the chosen ref. For example (PowerShell):
   ```powershell
   git status --short --branch
   git remote -v
   git rev-parse --is-shallow-repository
   git fetch origin --prune
   $head = (git rev-parse refs/remotes/origin/024-database-full-snapshot-clone).Trim()
   git log --all --fixed-strings --grep='6.0.0' --format='%H %cI %s'
   git log $head --fixed-strings --grep='6.0.0' --format='%H %ct %cI %s'
   ```
   Verify each literal match in the full body (e.g. `git show -s --format=%B SHA`); order candidates by committer epoch ascending; show author vs committer date if relevant. If the oldest match is unrelated (e.g. dependency version), off-branch, a tie, or inconsistent with actual release metadata, stop and Ask User instead of silently substituting another baseline.
3. Historical cross-check on 2026-12-22: GitHub returned two message matches: original “Bump application version to 6.0.0” at `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` (2026-11-23) and “Revert application version to 6.0.0” at `3c750d91c70f97508485cad8df901dad7d11a0ca` (2026-12-17). Comparison to branch tip `6396d924da273bc9fc535bc5f1a46f652b0a7bfd` showed 278 commits ahead. Treat these as reconnaissance only; recompute and explain any drift.
4. Resolve the chosen `$base` and confirm `git merge-base --is-ancestor $base $head` exits 0. Pin both hashes in metadata. Use `git rev-list --reverse --topo-order "$base..$head"` for the exhaustive traversal and `git rev-list --count "$base..$head"` for its count. Record first/last enumerated SHAs, dates, complete list and topology; also record `git log --first-parent --oneline "$base..$head"` for integration context. A nonlinear graph can have multiple next commits; include every commit reachable from head but not from baseline (including merged side branches), not just first-parent history. The range excludes baseline by definition.
5. Verify release/app version at both pinned snapshots and any packaging/deployment manifests, without touching production. The tip may still advertise 6.0.0; use “Changes since version 6.0.0” and a draft/date or verified version. Do not invent a new version or release date.
6. Run the bundled read-only inventory helper if available:
   ```powershell
   python docs/update-catalog/scripts/inventory_history.py --repo . --ref $head --out docs/update-catalog/internal/history.json
   ```
   Or implement equivalent complete metadata extraction. Ask for confirmation of scope if boundary is ambiguous, if repo is not the requested one, if deployment status is required or if environment cannot support safe auditing.

### Gate 0
Record selected branch, base, tip, all matches and why excluded, ancestry, commit count and any limitations. Continue only with complete history and a defensible base.

## Phase 1 - Build an exhaustive commit ledger
- Traverse **every** SHA in the pinned range in topological order. For each commit inspect full message, changed paths, status, parent(s), rename/copy data and code diff. Inspect merge changes against each parent where needed; review the integrated first-parent change and side branch content, without counting the same feature twice. Handle empty, revert, squashed, cherry-picked and merge-conflict resolution commits explicitly. Use `git show --format=fuller --stat SHA`, `git diff-tree -m --root -r --name-status -M SHA`, `git diff PARENT SHA -- path`, and endpoint `git diff --name-status -M $base $head`. Do not treat message keywords as a filter.
- Examine XAML views, dialogs, app shell/nav, commands, ViewModels, service/permission/default/validation logic, settings, print templates, reports/export, help texts, errors and data presentation. Review database/ERP changes only for demonstrable user-visible effects. Read tests, module docs, release notes, specs and PRs (if relevant), but verify against implemented source.
- Create `internal/commit-ledger.jsonl` using one entry per SHA: full SHA, subject, reviewed paths, parents, classification (user-facing / internal-only / duplicate / reverted / mixed / needs-review), feature IDs, evidence references, rationale. Include commit body/diff evidence pointers without copying secrets. Each commit gets a disposition, even documentation or tooling commits.
- Cross-check coverage: unique ledger SHAs exactly equal enumerated Git SHAs; report missing or extra rows, and resolve all before approval. Chunk analysis and persist checkpoints; never discard earlier findings when context fills.

## Phase 2 - Inventory module behavior at both endpoints
1. Build an actual screen/feature/navigation map at each SHA; don't assume a fixed module list. Start with Receiving, Scanner, Print Labels, Dunnage, Volvo, Reporting, Material Availability, Settings/administration, login/shell, shared workflows, help, print/preview and diagnostics, then discover every additional registered reachable screen and user role. Inspect registrations, navigation, permissions, feature flags, configuration, bindings and runtime flow. Include changes in permissions, defaults, options, validation, errors, accessibility, printing, exports and status messages.
2. Compare baseline vs tip with `git show $base:path`, `git show $head:path`, `git diff $base $head -- path` (use correct shell quoting) or isolated, approved read-only snapshots/worktrees. Trace from visible UI to implementation and tests. Check for deleted/renamed commands, routes, controls and old workflows.
3. Consolidate at the user-task level, not file or commit level. Many commits may produce one user-facing change. A rename is Updated, not one New plus one Removed. A change introduced and undone within the range is not a net user update (record in internal exclusion log). A feature added after baseline then removed before tip is not a removal relative to 6.0.0. A replacement is an Updated workflow with clear before/after; list a separate removal only if a genuinely distinct capability disappears. Distinguish unavailable vs hidden by role/configuration.
4. Categorize every **net** user-facing change using exactly these publication categories:
   - NEW: a capability, control or workflow not available at baseline and available at tip.
   - UPDATED: a pre-existing capability changed, renamed, redesigned or corrected; subtype improvement / navigation / fix / permissions / default / accessibility etc.
   - REMOVED: a capability available at baseline and no longer available at tip. State replacement, migration or “No replacement confirmed”; don't claim deleted data from removed UI.
   - Internal-only / reverted / not reachable / unverifiable: internal record, not published as available.
5. For each candidate, produce a stable ID, module, category/subtype, audience/role, priority (action required / high / routine), user-impact title, before and after, why it matters, exact validated access path, prerequisite/limitations, next action or no action, screenshot requirements, source and test evidence. Use the `docs/update-catalog/templates/feature.schema.example.json` shape. Resolve conflicts by baseline and HEAD behavior, not guesses.
6. Reconcile every candidate with the commit ledger and independent endpoint audit. Repeat module sweep until no additional material user-facing changes appear; record exclusions and justifications. Include minor visible fixes in compact lists, not only flashy highlights.

### Gate 2
Review the complete list, category totals, uncertain items and actions. Use Ask User for unresolved feature intent, role availability or proposed workarounds. Never let an uncertain item pass as confirmed. If no changes for a category, report that only after evidence supports it.

## Phase 3 - Verify and capture visuals safely
- Build/test both pinned snapshots in isolated environments when feasible; otherwise verify source, test artifacts and docs and write precise runtime limitations in the evidence. Do not run old versions against live or modern schemas without safety checks. No test setup may change live connections.
- Verify actual workflows through available WinApp/UI automation/MCP or manual test mode. Record commands, environment, date, role, safe test data, pass/fail and exact evidence. Use actual current UI screenshots, and matching baseline screenshots for changes/removals where safe. Include before/after comparisons at consistent size/state/zoom. Capture specific interaction regions instead of unnecessarily full windows. Use a readable zoom, common theme and consistent display scale. Redact sensitive values and inspect the redacted picture.
- For New show the new control/workflow; for Updated show what moved/changed or concise before/after; for Removed show the old option and verified new route (or explicitly no replacement). If runtime capture is impossible, use a source-verified diagram explicitly labeled “Illustration, not a screenshot”; never use AI-generated fake app screenshots or label sample mockups authentic.
- Where needed, use numbered callouts matching 1-3 short steps. Use captions, not decorative artwork. Real screenshots or diagrams must directly support the copy, not imply unverified details. Never use actual ERP/customer records.
- Request approval before any interactive write action with uncertain environment. Restore test-only overrides and stop safe test processes; do not alter production.

## Phase 4 - Author the end-user document
Follow the design and writing guide. Audience: plant receiving operators, material handlers, applicable supervisors/administrators; no software jargon. Use the official application name and labels from verified UI. Use plain English, sentence case, concise active voice, exact button names in bold, input-neutral “Select,” “Open,” “Enter.” Each feature explains what changed, why it matters, where to find it, and what the user should do. Avoid “optimized,” “enhanced,” “seamless” or unsupported claims. Prefer “Select Print Labels instead of Other Labels” to “Refactored module navigation.”

Document structure:
1. Front page/overview: application, confirmed version span (or “Changes since 6.0.0”), date/status, one concise summary, priority actions/removed functionality, section/page navigation and verified category counts. No misleading rollout date. Make the first page valuable even for people who read only it.
2. NEW: significant new features, sorted by operator impact then module; repeatable visual cards; smaller items in a compact list.
3. UPDATED: major changes and visible fixes; show previous/new behavior and new location, then compact fixes by module. Acknowledge changed defaults/permissions.
4. REMOVED: straightforward affected functions, what happened and alternative (if confirmed); use action-oriented emphasis. Show before/after navigation where valuable; do not imply historical records were erased.
5. Quick reference/action checklist, limitations, where to get help (only verified channels), optional module index when long. Consolidate repeated actions. Links to approved how-to files where verified.
Use section tabs/page headers, category words plus color, consistent margins, visible labels and legible 11pt or larger body text, high contrast; avoid filler badges or placeholders. Keep developer evidence in separate internal files, not the public PDF.

## Phase 5 - Build outputs (documentation only)
Use a dedicated folder such as `docs/update-catalog/`. First confirm no overwrite of existing files. Write:
- `MTM_Receiving_Update_Catalog.pdf` (review-ready, no draft watermark only once approved for distribution)
- `MTM_Receiving_Update_Catalog.md` (same content, accessible text, optional support links)
- `data/catalog.json` (structured, validated source for both PDF and Markdown)
- `images/` (only sanitized approved visuals, clear names and source/alt text)
- `renders/page-001.png`, etc. (all pages, >=144 dpi), `renders/contact-sheet.png` optional
- `scripts/` (deterministic generator and validation script), `README.md` with build commands
- `internal/history.json`, `commit-ledger.jsonl`, `feature-evidence.json`, `exclusions.md`, `verification.md`, `qa-report.md`
Use a script-driven JSON + image pipeline, not manually edited PDF. Adapt the mockup as a style reference, not a rigid four-page cap. Choose approved MTM logo from the repository if present and appropriate; don't invent one. US Letter portrait, print-friendly, embedded readable fonts, selectable text, bookmarks/linked contents if tooling supports, no crop or horizontal overflow. Preserve every user-facing feature even if page count grows; keep cards together and add continuation pages with headers rather than reducing text to fit. Record if accessibility tagging is unavailable.
Keep internal files separate from the distributable PDF. Don't send internal logs to end users. Avoid blindly packaging secrets or source diffs.

## Phase 6 - QA and delivery
1. Verify data schema, unique IDs, category totals, no missing evidence, ledger equality with Git range; confirm every published item is a net delta and each exclusion justified.
2. Build PDF and Markdown, open PDF, extract text and cross-check data, verify page count and headings, no raw paths/names/credentials or unresolved placeholders, links and contents correct, copy matches UI.
3. Render each page to PNG at >=144 DPI via Poppler or equivalent. Inspect every page at full size, not only a contact sheet; verify wrapping, spacing, type, margins, readability, contrast, screenshots, callouts, heading hierarchy, page numbers and no clipping/overlap. Re-render after every meaningful fix and re-inspect; record page-by-page QA.
4. Verify screenshot data sanitized, labels agree with evidence, and no claims about unavailable, removed or simulated functionality. Calculate counts from JSON (not hardcoded). If not runtime-verified, clearly convey limitations to reviewer and remove or qualify unsupported items. Document any unverified claims separately.
5. Present **draft review** to me first, with paths/links, categories totals, audited commit count, summary of unresolved items, and QA status. Ask User before changing draft to final, publishing/deploying, or using any real environment. Don't claim done until audit and verification gates pass.
6. Package the approved reader-facing PDF, Markdown, and any requested images separately from developer evidence; provide internal ZIP for reproducibility if requested. Do not alter code or publish.

## Phase 7 - Temporary kit cleanup

Follow the installed `docs/update-catalog/README.md` Phase D. Verify all contents are installed, all deliverables are validated independently of staging, and only the exact temporary `MTM_Receiving_Update_Catalog_Kit` directory is discarded. Keep it if any migration, verification or safety gate is blocked. Publication approval is separate; do not commit or push without explicit authorization.

## Definition of done
- Every reachable post-release commit reviewed once, including merges; no silently lost commits.
- Endpoint comparison identifies all verified user-facing net changes and correctly handles reverts, renames, removed screens and role gates.
- Every feature mapped to actionable, source-backed evidence, and all user-facing copy clear and consistent.
- Safe verification performed where available, limitations recorded, no live mutations.
- PDF is readable in print and on screen, rebuilt from structured data, rendered to page images and inspected.
- User approves final publication; unresolved scope or high-impact items are explicitly called out.

- Temporary kit folder removed after successful installation and implementation verification, or explicitly reported as retained if blocked.
