# MTM Receiving Application - Update Catalog Kit

**AI agent: this folder is a temporary, one-time implementation package.** The user will place `MTM_Receiving_Update_Catalog_Kit` directly inside the existing MTM Receiving Application repository. Your job is to install its contents into their permanent, appropriate repository locations, execute the update catalog task, validate the result, and discard this staging folder when complete. Do not create another copy of the kit or leave it in the repository.

## Start here (user)

1. Extract the ZIP at the repository root. Confirm there is exactly one folder named `MTM_Receiving_Update_Catalog_Kit` directly under the repository root, not a nested duplicate.
2. Open the MTM Receiving Application workspace in VS Code, using your preferred GitHub Copilot agent.
3. Attach `MTM_Receiving_Update_Catalog_Kit/README.md` and send:

   > Read and execute #attachment:MTM_Receiving_Update_Catalog_Kit/README.md in full. Install the kit into the proper existing repository locations, follow the installed prompt to implement the complete update catalog, validate all deliverables, and remove the temporary MTM_Receiving_Update_Catalog_Kit folder when complete. Do not modify app code, production databases, or deploy anything.

4. Review the generated draft, internal evidence and page images before approving publication.

## Phase A - Preflight and install (agent instructions)

1. Use `git rev-parse --show-toplevel` to identify the actual repository root. Verify this is MTM_Receiving_Application, intended branch `024-database-full-snapshot-clone`, and canonical staging directory is exactly `<repo-root>/MTM_Receiving_Update_Catalog_Kit`. Read AGENTS.md, existing Copilot instructions and applicable repo conventions. Record Git status before changes. Do not checkout, reset, stash, clean, modify product code or remove pre-existing user files.
2. Inventory **every file**, including hidden `.github/` content, font license, templates, scripts and tests. Build an installation manifest with source path, permanent destination, SHA-256, action (move, verified-identical, blocked), and verification status. The staging folder is not a project or a long-term docs directory. Do not place its root inside another kit folder.
3. Use the mapping below. Respect the repository's existing casing and established conventions (e.g. if its prompt folder uses different casing, use the existing folder). If the documentation structure requires a different destination, adapt the mapping consistently, update all references and document the decision before moving. Do not scatter dependencies or overwrite different existing files; ask the user to resolve a collision. If contents are byte-identical, record that as already installed. Keep the original staging files until the destination has been verified; then remove the original copies at Phase D. This copy-verify-remove sequence implements a safe move.

| Source inside staging folder | Permanent location relative to repository root |
| --- | --- |
| `.github/prompts/mtm-update-catalog.prompt.md` | `.github/prompts/mtm-update-catalog.prompt.md` (use existing prompt directory/casing) |
| `README.md` | `docs/update-catalog/README.md` |
| `references/DESIGN_AND_RESEARCH.md` | `docs/update-catalog/references/DESIGN_AND_RESEARCH.md` |
| `references/IMPLEMENTATION_CHECKLIST.md` | `docs/update-catalog/references/IMPLEMENTATION_CHECKLIST.md` |
| `references/MOCKUP_QA.md` | `docs/update-catalog/references/MOCKUP_QA.md` |
| `mockup/` (PDF, all PNGs, sample JSON, font files and OFL license) | `docs/update-catalog/mockup/` (keep all relative subpaths intact) |
| `scripts/build_mockup.py` | `docs/update-catalog/scripts/build_mockup.py` |
| `scripts/inventory_history.py` | `docs/update-catalog/scripts/inventory_history.py` |
| `templates/` (both examples) | `docs/update-catalog/templates/` |
| `tests/test_inventory.py` | `docs/update-catalog/tests/test_inventory.py` |

4. Save the installation manifest at `docs/update-catalog/internal/kit-installation-manifest.json`, excluding any sensitive data or raw commit diffs. Validate byte counts and hashes of every copied file; if repository-specific path references are updated, record both the original copied hash and new hash plus rationale. Preserve sample mockup separate from the final catalog. Do not overwrite the sample with the final document.
5. Update internal references to the permanent paths if conventions required changes. Open the installed prompt and confirm every referenced guide, script, template and mockup resolves without looking at the staging directory. Treat this README as the installed catalog documentation; append final build/output paths while retaining installation and cleanup instructions.
6. Run the history helper's synthetic tests from the repo root; validate PDF and all images are readable. If Python or Poppler is unavailable, report and resolve through approved setup rather than skipping verification.

## Phase B - Implement the catalog using the installed prompt

Read the **entire** installed `.github/prompts/mtm-update-catalog.prompt.md` and follow its phases, source research, safety gates, classification rules and final QA. Use `docs/update-catalog/references/IMPLEMENTATION_CHECKLIST.md` to track completion. Do not just install files and stop. The goal is to produce the actual verified user-facing update catalog, starting immediately after the original 6.0.0 release.

The prompt directs a local Git audit of every reachable subsequent commit, comparison of historical and current features, runtime verification in a safe test configuration where feasible, screenshots, draft PDF, Markdown, JSON source, rendered page images, build scripts, and internal evidence. Do not use mockup examples as a finished release catalog. No live database writes, no Infor Visual writes, no deployment, no commit or push without explicit authorization.

### Expected permanent layout

```text
<repository-root>/
  .github/
    prompts/
      mtm-update-catalog.prompt.md
  docs/
    update-catalog/
      README.md
      references/
      mockup/
        MTM_Receiving_Update_Catalog_MOCKUP.pdf
        sample-catalog.json
        pages/
        fonts/
      scripts/
      templates/
      tests/
      data/                     # actual audited catalog JSON
      images/                   # actual sanitized visuals
      renders/                  # actual final PDF page PNGs
      internal/                 # git audit, evidence, QA and installation manifest
      MTM_Receiving_Update_Catalog.pdf
      MTM_Receiving_Update_Catalog.md
```

The final paths above are the default; existing repo conventions take precedence if documented in the manifest. Keep internal evidence separate from reader-facing files. Do not add a new application project or database requirement.

## Phase C - Validate the installed and generated files

- Confirm the manifest accounts for every provided file and every planned destination exists. Review all path changes and compare files with original hashes or documented permitted modifications.
- Run the bundled tests and any new generator/validation tests; use the installed paths, not the staged ones.
- Build the actual catalog, reopen it, render every page to PNG, and inspect each page for layout and factual issues. Correct source files, rerender and check again.
- Confirm every commit in the pinned range has a disposition and every published feature has evidence, accurate category, and sanitized visuals.
- Confirm the resulting documentation and runnable scripts work without referring to the staging folder. Search installed references for accidental dependency on staging paths (references in historical installation/cleanup instructions are allowed).
- Record the final file list, build commands, test results, known limitations and readiness status in the permanent README and internal QA report. If the catalog is awaiting publication approval, label it a draft and do not distribute it as final.

## Phase D - Discard the temporary root folder (required)

The user authorizes removal **only of the temporary kit folder**, after installation and implementation work are complete and the generated outputs have passed the applicable verification gates. Publication approval remains separate; a reviewed draft can be delivered for approval after successful staging cleanup. Do not delete it on partial installation or failed QA.

1. Check the installation manifest against a fresh recursive file listing, including hidden items, and verify all staged files are accounted for in the permanent destinations. Do not remove unknown user-added files; if any are present, stop and ask.
2. Verify the canonical staging path is the immediate child named `MTM_Receiving_Update_Catalog_Kit` of the verified repo root, is not a symlink/junction/reparse point, contains no linked paths pointing outside it, and is not the repo root, a Git worktree or tracked pre-existing content. If tracked or ambiguous, stop and ask. Retain copies in the permanent locations before cleanup.
3. From the repository root delete **only** that verified staging directory. For PowerShell, after all checks, use a literal, exact path:
   ```powershell
   $RepoRoot = (git rev-parse --show-toplevel).Trim()
   $Stage = Join-Path $RepoRoot 'MTM_Receiving_Update_Catalog_Kit'
   # Execute only after the checks above have passed.
   Remove-Item -LiteralPath $Stage -Recurse -Force -ErrorAction Stop
   if (Test-Path -LiteralPath $Stage) { throw 'Temporary kit folder still exists.' }
   ```
   Never use wildcard cleanup, `git clean`, or recursive deletion of the repository or permanent docs. On a cleanup error, leave the remaining staging files intact and report what happened.
4. Confirm the installed prompt, documents, scripts, templates, tests, PDF and PNGs still exist and the build/test pipeline works without staging. Check `git status --short` for unrelated modifications. Do not commit or push without user authorization.
5. Report the actual catalog location, audited commit count, New/Updated/Removed counts, visual QA results, any limitations and whether staging cleanup succeeded. If blocked, explicitly report remaining tasks and retain the staging directory until safe to finish.

## Kit background and limitations

GitHub reconnaissance was performed December 22, 2026. It found original version-bump candidate `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` and then-current branch head `6396d924da273bc9fc535bc5f1a46f652b0a7bfd`, 278 commits ahead. This is a snapshot, not a production cutoff: recompute it in local Git. Direct Git transport was unavailable during kit creation (TLS certificate validation failed), so GitHub's connector supplied reconnaissance. The four-page mockup is a design reference, not an exhaustive update list or live screenshot capture. No official logo was supplied; the sample uses a text wordmark.

## Rebuild the installed design preview (optional)

From repository root, Python 3.9+ with ReportLab and Poppler installed:

```powershell
python -m pip install reportlab
python docs/update-catalog/scripts/build_mockup.py
pdftoppm -r 144 -png docs/update-catalog/mockup/MTM_Receiving_Update_Catalog_MOCKUP.pdf docs/update-catalog/mockup/pages/page
python -m unittest discover -s docs/update-catalog/tests -v
```

The sample builder creates a fixed four-page visual reference, not the final catalog. The agent must implement dynamically paginated production generation using verified catalog JSON and sanitized images, following the prompt and design reference.

## Installed implementation result (2026-12-22)

- Installed 19 kit files into `.github/prompts/`, `docs/update-catalog/` and the permanent subfolders; hashes verified in `internal/kit-installation-manifest.json`.
- Audit baseline: `fbb64ec3d78e457005799b7bcac3eb4ea01b90cb` (Bump application version to 6.0.0). Target tip: `b4346af2aaae364ddbecc2d1535d888d3821a4c5`. Audited commits: **279** (complete `base..tip` range; ledger rows match one-to-one).
- Publication counts: **11 New, 15 Updated, 2 Removed** (28 features in `data/catalog.json`).
- Final outputs:
  - `docs/update-catalog/MTM_Receiving_Update_Catalog.pdf` — 25 US Letter pages, Lato fonts, 31 bookmarks/outline entries, rendered to `renders/page-001.png` … `renders/page-025.png` at 144 dpi.
  - `docs/update-catalog/MTM_Receiving_Update_Catalog.md` — accessible Markdown companion built from the same JSON.
  - `docs/update-catalog/data/catalog.json` — validated source.
  - `docs/update-catalog/images/` — source-verified illustrations (explicitly labeled “Illustration, not a screenshot”).
  - `docs/update-catalog/internal/` — history inventory, commit ledger, feature evidence, exclusions, verification and QA reports and installation manifest.
- Build commands used:
  ```powershell
  python docs/update-catalog/scripts/build_catalog.py
  python docs/update-catalog/scripts/validate_catalog.py
  python -m unittest discover -s docs/update-catalog/tests -v
  ```
- Validation: catalog validator passed (28 features, 279 ledger rows, 25 renders, no unresolved placeholders or staging path references); source tests and convention guards passed.
- Known limitations: no live production database, Infor Visual write, deployment or live app screenshot capture was performed. Visuals are source-verified illustrations; runtime behavior remains source/test-verified. The PDF is selectable and bookmarked but not PDF/UA tagged.
- Readiness: **draft for review**; publication approval remains with the user. The temporary `MTM_Receiving_Update_Catalog_Kit` staging folder was removed only after the installed files and generated outputs passed verification.
