# Print Unification — SpecKit Companion Prompt

**Purpose:** Review the two Print Unification Word documents and incorporate their requirements into the existing Print Unification spec in this repository. This is a specification update only; it does not authorize implementation of the C# or XAML features.

## Important command-selection safeguard

SpecKit Companion's `/speckit.companion.auto` command runs a new feature workflow: Specify → Plan → Tasks → Implement → Converge. Its Specify step creates a new `specs/<number>-<name>/` feature folder. SpecKit Companion documents `/speckit.companion.amend` as the command that edits an existing spec in place and records the amendment.

**This request explicitly says to update the current spec. Therefore, do not blindly run Auto's new-spec/Specify step.** First identify the existing target spec. If it is the existing Print Unification spec, use the in-place Amend workflow described below. Only use `/speckit.companion.auto` if the user changes the request and explicitly wants a separate new feature spec. Never create a duplicate spec as a workaround.

Canonical command spelling uses dots. If this installation is configured for dashed command names, use the equivalent command form configured by `speckit.commandFormat`.

---

## Request to the AI agent

Review and incorporate the following two source documents into the **existing current spec** for the MTM Receiving Application's Print Unification work:

1. `Print_Unification_Expanded_Recommendations.docx` — the authoritative, detailed document. It contains the repository review, 21 recommendations (P-01 through P-21), implementation sequence, risks and dependencies, definition of done, reviewed source files, and an AI research guide with reference links and targeted search phrases.
2. `Print_Unification_Brief.docx` — the short executive overview. Use it to understand the intent and high-level priorities. It is a summary of the expanded document, not a replacement for the detailed recommendations.

The repository and code review context is:

- Repository: `https://github.com/JDKoll1982/MTM_Receiving_Application`
- Reviewed branch: `020-unified-print-preview`
- The working branch and current checkout must be verified before editing. Do not switch branches automatically.

### 1. Find and verify the current spec before changing anything

1. Check the currently selected/open spec in the SpecKit Companion view or current assistant context.
2. Inspect the repository's Spec Kit structure (`specs/`, `.specify/`, and relevant `.spec-context.json` files) and the current Git branch.
3. Identify the existing spec that owns the Print Unification / unified print preview work. Use the active Companion spec selection and feature context as the strongest signal; use folder names, spec content, branch context, and run metadata to confirm it.
4. Do not assume the newest spec folder is the correct one. Do not create a new feature folder.
5. If there is exactly one clearly matching current spec, proceed with that folder. If there are multiple plausible candidates, or no current spec can be identified with confidence, stop and report the candidate paths so the user can identify the correct target. Do not guess.
6. If the matching spec is marked completed, do not silently change its status. Report that it is completed and request approval to reactivate it before adding tasks that require implementation. An amendment may update its documents without changing its status; follow Companion's documented lifecycle rules.

Record the target spec directory and the exact `spec.md`, `plan.md`, and `tasks.md` paths in the work summary.

### 2. Locate and read both Word documents completely

1. Search the current workspace, repository documentation folders, and files attached to this task for the exact filenames above.
2. If either document has been renamed, identify it by its title and content. Do not substitute a similarly named file without verifying that it is the correct document.
3. Read the entire contents of both DOCX files, including tables, headings, footnotes, appendices, and hyperlinks. Do not rely only on a preview, first-page extraction, or a partial text snippet.
4. If either source document cannot be found or read completely, stop and report which file is missing or unreadable. Do not proceed using incomplete input.
5. Treat the expanded document as the source of truth for detailed requirements. Use the brief document as a concise summary and cross-check. Resolve overlap by merging content, not duplicating it.

### 3. Amend the existing spec in place

Use `/speckit.companion.amend` for the existing spec. Preserve the existing spec folder, identifier, history, unrelated requirements, and project conventions. Do not replace the entire spec with the Word document.

Update the existing specification so that it clearly captures:

- The operator problem and desired unified printing experience.
- All applicable recommendations P-01 through P-21, retaining their IDs for traceability.
- Functional requirements and measurable acceptance scenarios for the operator-visible behavior.
- Non-goals and boundaries, especially the fact that this task is to update specification documents, not implement the printing changes now.
- Dependencies, risks, open decisions, and assumptions that still need confirmation.
- The recommended phased implementation order and definition of done.
- The relationship between the detailed requirements and the short executive summary.

Do not turn every implementation suggestion into a separate user-facing requirement when several belong under one outcome. Keep the P-IDs as traceability references, and make sure no recommendation disappears during consolidation.

### 4. Carry implementation detail into the correct spec artifacts

Keep the documents focused on their purpose:

**`spec.md`**

- Describe the problem, users/operators, expected behavior, requirement IDs, constraints, non-goals, and acceptance criteria.
- State outcomes in verifiable terms. Prefer Given/When/Then acceptance scenarios where suitable.
- Include the operator-facing expectations: obvious print action, no hidden Shift-click, predictable reprint, clear queue scope, clear printer/job feedback, and no accidental duplicate submission.

**`plan.md` and relevant supporting research/design files**

- Record the implementation approach, existing architecture, service boundaries, dependencies, migration considerations, alternatives, and test strategy.
- Preserve the recommended phase sequence and P-01 through P-21 dependencies.
- Include the AI research guide's authoritative source links and feature-specific search phrases in `research.md` or the appropriate existing research section. Verify that links still work and that source versions/dates apply to the repository's actual target framework and Windows App SDK version.
- Keep source/API comparisons specific to the codebase. Do not choose a framework solely because a sample is newer.

**`tasks.md`**

- Organize future implementation work into ordered phases that reflect the dependencies in the expanded document.
- Use small, verifiable tasks. Where practical, reference the relevant P-IDs and identify the expected test or acceptance evidence.
- Do not mark future application-development tasks complete merely because the specification was updated.
- The only tasks to execute in this run are tasks required to update and validate the specification documents.

### 5. Preserve the technical findings and safeguards from the expanded document

Do not lose or contradict these findings when updating the spec:

1. **P-04 settings storage needs verification.** The reviewed service code and model comments are not fully consistent about overlay settings storage and user scoping. Confirm the actual deployed storage and null-user behavior before proposing migration. Do not invent a new table or file migration based on conflicting comments.
2. **Quick Print extends an existing native print path.** Do not describe it as a completely new print engine. The existing direct-print path needs to apply the complete saved `Model_PrintSetup` consistently and return the shared print result.
3. **Do not confuse the two `PrintDocument` APIs.** The current branch's native renderer uses `System.Drawing.Printing.PrintDocument`. The WinUI 3 printing sample uses `Microsoft.UI.Xaml.Printing.PrintDocument` with `Windows.Graphics.Printing` and `PrintManager`. They are distinct models. Compare them deliberately and preserve preview/print parity.
4. **Printer profiles are driver-specific.** Check saved printer names and driver settings before applying profiles. Handle removed/renamed printers and stale or incompatible DEVMODE data without silently switching printers or losing the saved configuration.
5. **The receiving queue is not the Windows print spooler queue.** Preserve batch isolation among the current receipt, selected reprint batch, and shared receiving queue. Never make Print All silently include another operator's records. Do not clear or mark receiving records printed unless existing workflow rules explicitly require it.
6. **Keep printing responsive.** Printer dialogs and WinUI controls stay on the UI thread. Move suitable preparation/spooling work off the UI thread using a tested strategy and marshal UI updates through the appropriate dispatcher.
7. **Prevent duplicate submissions.** Disable or change the print action while a job is active. Do not automatically retry an uncertain spooler submission; an operator must make an informed retry decision.
8. **Report truthful status.** A successful application submission is not proof that a physical label came out. Use wording such as “Sent to printer” unless reliable completion evidence exists. Include useful diagnostic context and a correlation/job ID where appropriate.
9. **Test rendered output and real printers.** Include repeatable test payloads, rendered-layout checks, printer/driver/media acceptance checks, barcode readability, copy count, orientation, cut lines, and fallback verification.
10. **Retire LabelView per label, not all at once.** Track native readiness and fallback status. Remove the legacy route only after the relevant label passes visual, data, and physical-print acceptance checks.

Also preserve the repository architecture described in the reviewed documents. Inspect the actual source before making design decisions; do not rewrite the established View → ViewModel → Service → DAO → Database boundaries, x:Bind conventions, Settings Core facade, stored-procedure MySQL write path, or read-only Infor Visual integration without a demonstrated requirement.

### 6. Research expectations

Use the Appendix in `Print_Unification_Expanded_Recommendations.docx` as a starting map, not as unquestioned authority. Before adding or changing implementation guidance:

- Confirm the exact target framework, Windows App SDK, NuGet package versions, and relevant printer models/drivers in the repository.
- Search Microsoft Learn first for supported API behavior and limitations.
- Inspect the official Microsoft Windows App SDK Printing sample and its GitHub source for WinUI 3 lifecycle and implementation patterns.
- Use .NET API references for `System.Drawing.Printing`, `PrinterSettings`, and `PrintDocument` when evaluating the existing renderer.
- Use Win32 documentation for `DocumentProperties` and `DEVMODE` when reviewing printer-driver settings.
- Use the actual printer manufacturer's documentation for supported paper, tray, media, calibration, printable area, and driver behavior.
- Compare at least one authoritative API reference with a working sample or maintainer source for each substantial technical choice where practical.
- Record source title, URL, relevant framework/API version, and page update date or access date. Separate verified facts from assumptions.
- Do not treat forums, blogs, or AI-generated summaries as the primary authority for Windows printing behavior.

### 7. Documentation-only execution boundary

This run is for spec refinement and planning only.

- Do not modify C#, XAML, SQL, database objects, stored procedures, printer configuration, label templates, or application behavior.
- Do not run migrations or alter production/user settings.
- Do not create GitHub issues, commit, push, merge, or change branches.
- Update only the existing target spec's markdown/JSON records and the minimum Spec Kit supporting documents required for this specification update.
- If a task would require application-code changes, capture it in `tasks.md` as future work and leave it unchecked.

### 8. Companion workflow to use for the existing spec

Because this is an in-place update, use the existing spec's Companion lifecycle rather than creating a second spec:

1. `/speckit.companion.amend` — merge the two documents into the existing spec and record the amendment.
2. `/speckit.companion.plan` — refresh the plan and supporting research/design artifacts if the amended requirements affect them.
3. `/speckit.companion.tasks` — regenerate or refine future implementation tasks and dependencies.
4. Review the changes for consistency. Use the Companion/Spec Kit analyze or checklist action if available and relevant.
5. `/speckit.converge` — use only to validate completion against the current spec's documents and the documentation-only scope. Do not claim the printing features themselves are implemented.

If the installed Companion tooling cannot run these steps against the identified existing spec, stop and explain the tool limitation. Do not fall back to a new Auto-created spec folder.

### 9. Completion report

When finished, report:

- The exact existing spec folder and files updated.
- Confirmation that both DOCX sources were fully read.
- How P-01 through P-21 were incorporated and where the requirement traceability is recorded.
- Which decisions remain open, especially P-04 settings scope/storage and the printer-profile ownership model.
- Which research sources were verified or added.
- Which spec documents changed and a concise summary of those changes.
- Confirmation that no application source code, database objects, branch, or Git history was changed.
- Any checks performed and any limitations. Do not report printing implementation as complete.

---

## Quick invocation

For the current existing spec, start from that spec in the SpecKit Companion viewer and use:

```text
/speckit.companion.amend
Review Print_Unification_Expanded_Recommendations.docx and Print_Unification_Brief.docx in full. Incorporate their content into this existing Print Unification spec in place, following the instructions in Print_Unification_SpecKit_Companion_Auto_Prompt.md. Preserve the current spec folder and IDs; do not create a new spec or implement application code.
```

**Auto command reference:** `/speckit.companion.auto <what you want to build>` is the hands-off new-spec workflow. Do not use it for this in-place amendment unless the user explicitly changes the request to create a separate new spec.

## SpecKit Companion references

- Commands: https://speckit-companion.dev/docs/reference/commands
- Workflow steps and Auto: https://speckit-companion.dev/docs/steps/
- SpecKit Companion GitHub repository: https://github.com/alfredoperez/speckit-companion
- Visual Studio Marketplace: https://marketplace.visualstudio.com/items?itemName=alfredoperez.speckit-companion
