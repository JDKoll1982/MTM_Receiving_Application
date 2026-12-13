---
name: 'promote-conventions'
description: 'Move a repository''s portable agent conventions to user scope and leave only the facts behind, so one canonical rule set serves every repository. Use when a repository carries its own instruction, skill, agent or prompt files, when the same rule keeps being copied between repositories, or when asked to audit, promote, verify or pull back agent-facing files by scope.'
agent: 'agent'
argument-hint: '[repository path, default the current workspace] [--audit | --apply | --verify | --pull]'
---

# Promote conventions to user scope

## Primary directive

**All agent conventions live at user scope, never in a repository.**

A rule that is true in every repository you own belongs in exactly one file, at user scope, so a
change reaches every repository at once. A repository holds only **facts**: its decisions, its
schema, its product nouns, its paths, its build commands. When a repository file states a rule, that
rule is in the wrong place and this prompt moves it.

Two statements govern every decision below:

- **Repo law wins on repo facts.** User scope adds procedure. It never overrides something a
  repository says about itself, and it never asserts a fact about a repository it does not govern.
- **Move, never copy.** Two copies drift, and the one an agent happens to read wins by accident. The
  repository copy is deleted in the same change as the promotion.

This prompt is about scope hygiene only. It does not clean up analyzers, warnings, coverage or quality
gates. If the repository also needs that work, finish this prompt first and run that work separately.

## Scope and preconditions

- **User scope (the canonical home)** — `%USERPROFILE%\.copilot\` on Windows, `~/.copilot/` elsewhere.
  Convention-bearing folders: `instructions/`, `skills/`, `agents/`, `prompts/`, plus
  `conventions-manifest.json` beside them. This folder is what you back up and restore to another
  development machine.
- **Repository scope (facts only)** — `.github/copilot-instructions.md`, `.github/instructions/`,
  `.github/skills/`, `.github/agents/`, `.github/prompts/`, `AGENTS.md`, `CLAUDE.md`, `.claude/`.
- Delegate the mechanics to the `promote-to-user-scope` skill. It owns the tier model, the marker
  list, the promotion phases and the verification gate. Do not restate them by hand and do not invent
  a second scheme; read the skill first and follow it.
- Stop and ask before the first deletion. A partial promotion is acceptable. A silent one is not.

## Naming a user-scope convention

Every file at user scope is named `{Platform}_{Convention}`, using the platform or technology the rule
serves and the convention it states:

```
WinUI3_Padding_Conventions.instructions.md
WinUI3_Scaling_Routing_Conventions.instructions.md
Python_Conventions.instructions.md
PowerShell_Pester5_Conventions.instructions.md
CSharp_Xaml_Graph_Conventions.instructions.md
Markdown_Mermaid_Conventions.instructions.md
Copilot_AskUser_Conventions.instructions.md
```

- Platform first, so the folder sorts by technology and an agent can tell what a file is about from
  its name alone. Use the platform as it is written in the product: `WinUI3`, `CSharp`, `DotNet`,
  `Python`, `PowerShell`, `SQL`, `Markdown`, `Copilot`, `SpecKit`.
- Convention second, in PascalCase, one to four words, no spaces.
- Extensions carry over: `WinUI3_Padding_Conventions.instructions.md` is an instruction,
  `Copilot_Review.prompt.md` is a prompt, `Copilot_Verifier.agent.md` is an agent.
- Where the file's frontmatter carries a `name`, it matches the file's base name without the
  extension: `name: 'WinUI3_Padding_Conventions'`.
- **Skills are the one exception**, because the Agent Skills specification requires a skill folder to
  be lowercase with hyphens and to equal the frontmatter `name`. A skill carries the same information
  in the form the spec accepts — `winui3-adaptive-table` is the `WinUI3_…` name hyphenated. Never
  rename a skill folder to underscores; it stops loading.
- When a rename is part of a promotion, the manifest records the name it was written under, and the
  repository records the path it was deleted from. Never rename a user-scope file without updating its
  manifest entry in the same change.

## Workflow

### Step 1 — Read the ground truth

1. Establish the git root, the branch and whether the tree is clean.
2. Read the repository's own agent rules before touching anything: `AGENTS.md`,
   `.github/copilot-instructions.md`, and anything they point at. If those rules constrain edits — a
   review gate, a commit trailer, a generated-file rule — they govern this run too.
3. Read the existing `conventions-manifest.json`, if there is one. An entry that is already promoted
   is not a candidate. A hash mismatch is drift to report, never to overwrite.

### Step 2 — Inventory both scopes and prove what loads

List every file in both scopes with its line count, its frontmatter, and what loads it. Prove discovery
with the harness's own listings rather than assuming a path is read:

```powershell
copilot instruction list    # instructions appear under Personal or Repository
copilot skill list          # skills appear under Personal or Project
```

Record, for each artifact, which section it appears under **before** any change. A file on disk that
nothing loads is not a convention; it is a file, and it is not a promotion candidate.

### Step 3 — Check the existing user-scope set for duplicates and overlap

Do this **before** proposing anything, because the answer changes what gets proposed. Read every
instruction, skill, agent and prompt already at user scope — the whole file, not the filename.

For each candidate, compare its headings, its `applyTo` pattern and the sentence that states each
rule against every existing user-scope file, and give one verdict:

| Verdict | Meaning | Action |
| --- | --- | --- |
| **Duplicate** | Same subject, same rules | Merge the genuinely new sentences into the existing file, then promote nothing new. Delete the repo copy only after the merge lands |
| **Overlaps** | Same subject, different depth | Extend the existing file instead of adding a near-copy. If that breaks the line budget, split along the boundary the existing file already uses |
| **Contradicts** | The two disagree | Stop and resolve explicitly. Two user-scope files that disagree make the winner whichever the harness loads last |
| **Distinct** | Nothing at user scope covers it | Promote as a new file under the naming standard |

Check the other direction too: a candidate may duplicate a rule promoted earlier from a **different**
repository. The manifest's `sourceRepo` shows where each file came from, and two repositories promoting
the same rule is exactly the drift this prompt exists to prevent.

Compare headings and rule sentences, not impressions. Two files that share five headings and contain
no contradicting sentence are one file. Report the verdicts as part of the approval request, so a
proposed merge is as visible as a proposed new file.

### Step 4 — Classify every file, with evidence

Apply the skill's four tiers. In short: **U** universal, **P** portable procedure whose facts are
discovered at run time, **R** repo-bound, **G** generated. Evidence is a count, not an impression, so
grep each file for the markers of a repo fact:

```
D\d{2,}\b            decision ids          C:\\ | /home/…       absolute paths
p_Status | p_ErrorMsg                      stored-procedure contract names
_[a-z]+_Add | _Upsert                      object names
_test\b | _dev\b                           environment-qualified names
<repo name> | <product nouns>              the repository's own vocabulary
```

Then ask the only question that decides a tier: **would this sentence be false, or misleading, in a
repository that shares none of this repository's code?** A hit does not make a file tier R. A sentence
may name a convention *shape* and use a local example for it; that forces the example out, not the
rule.

Price the always-load cost of every tier P and U instruction before proposing it: the `description`
length is context paid in every session of every repository. Sum it and report the delta. A skill
loaded on demand costs nothing until it is used, which is why procedure that only some repositories
need belongs in a skill rather than an always-loaded instruction.

### Step 5 — Ask once per tier, then write nothing else

Present one question per tier containing the file list, the recommended action for each file, the
always-load delta, and — for every proposed deletion — which file, which repository, and whether a
pointer remains. Everything not approved stays exactly where it is.

### Step 6 — Promote

Copy the approved content to user scope under its `{Platform}_{Convention}` name, preserving relative
paths, then:

- Adapt before writing: remove or parameterize every repo fact, including in the `description`. A
  description naming one repository's technology makes the artifact look irrelevant everywhere else.
- Strip the repository's own documentation header — a `DOC-META` comment block or equivalent. It
  records the file's place in that repository (its index, its line-count table of contents, the
  repository it serves), and none of that survives a move.
- Delete repository-specific registries and examples the file carried: a list of that repository's
  config files, its database names, its script paths. Keep the rule and one neutral illustration.
- Fix what a move breaks: relative links, absolute paths, `applyTo` patterns naming a repo path, and
  any reference to a sibling artifact that is not also being promoted.
- Frontmatter: `name` equals the folder name in lowercase with hyphens; `description` under 1024
  characters and carrying a "use when…" trigger; every scalar containing `: ` quoted.
- Keep `SKILL.md` under roughly 500 lines. Long procedure belongs in `references/`, not in the body a
  session loads.

### Step 7 — De-duplicate, keeping only what a repository legitimately owns

Delete each promoted repository copy in the same change. Where the harness needs a repository-scope
file to discover anything at all, write a pointer instead: three lines naming the user-scope file and
stating that the repository adds nothing to it.

Repository files that are genuinely tier R **stay**, but only their facts. Carve the universal
sentences out into the promoted file and leave the rest, so `copilot-instructions.md` in a repository
reads as a map of that repository and never as a rule book.

Executable conventions stay in the repository, because they are code that runs against code: guard
tests, convention scanners, analyzer configuration, `.editorconfig`. They must name the user-scope
rule they enforce in a comment or a test name, so a reader can find the rule when the test fails.
Never delete a guard test as part of a promotion.

Generated artifacts (`metadata.source: extension:*`, a sync script, a template) are never edited,
moved or deleted. Change the generator's destination instead.

### Step 8 — Verify, then record

Verification is not "the file exists". Do all of the following:

- **Load proof** — the artifact appears under **Personal** in `copilot instruction list` or
  `copilot skill list`, and has disappeared from **Repository**. Both halves are required. Note the
  exception: an instruction carrying `applyTo: '**'` is listed without its description, so a bare
  name there is normal display rather than broken frontmatter.
- **No double copies** — no path exists in both scopes except a pointer that states nothing.
- **Hashes** — every manifest entry matches `Get-FileHash -Algorithm SHA256` of the user copy.
- **Portability** — the Step 3 marker grep returns no unexplained hit in any promoted file.
- **Links and frontmatter** — every relative link resolves and every frontmatter block parses.
- **Cost** — the measured always-load delta, in tokens, before and after.
- **Behaviour** — the repository still builds and its own gates still pass if the change touched
  anything they read.

Then add one entry per promoted artifact to `conventions-manifest.json`:

```json
{
  "schema": 1,
  "precedence": "repo law wins on repo facts; user scope adds procedure only",
  "entries": [
    {
      "tier": "U",
      "kind": "instruction",
      "userPath": "instructions/WinUI3_Example_Conventions.instructions.md",
      "sourceRepo": "C:\\path\\to\\repo",
      "sourcePath": ".github/instructions/example.instructions.md",
      "sourceCommit": "abc1234",
      "deletedInRepoCommit": "def5678",
      "promotedAt": "2026-12-13",
      "reason": "one sentence: what is universal about it",
      "sha256": "…"
    }
  ]
}
```

`kind` is one of `instruction`, `skill`, `agent`, `prompt`. A skill entry also records a per-file hash
map, because a skill is a folder.

A rename with no promotion behind it — a file that already lived at user scope under its old name —
has no `sourcePath` to record. Put it in a top-level `renames` array with the new `userPath` and the
`from` name, and add `renamedFrom` to its entry when it has one. The manifest also carries a `naming`
field stating the standard, so the next run does not have to infer it from the filenames.

## Telling a universal rule from a C#/WinUI repository fact

The test is the same in every stack; only the vocabulary changes. In a C#/WinUI/WinRT repository:

| Sentence | Tier | Why |
| --- | --- | --- |
| An observable member is an `[ObservableProperty]` partial property, never a field | U | True in any WinUI project using the MVVM Toolkit; the field form fails `MVVMTK0045` |
| A collection expression assigned to `IReadOnlyList<T>` carries an array cast, `(string[])[a, b]` | U | `CsWinRT1032` is the WinRT generator's rule, not one repository's taste |
| Use `x:Bind`, never runtime `{Binding}` | U | A WinUI technique, portable to any WinUI project |
| An `OnXChanged` hook repeats the property type exactly, nullability included | U | `CS8826` follows from the generator, not from a repository decision |
| A text size is a ramp rung, never a number | U | States the shape of the rule |
| `FontSize="{StaticResource FontSizeBody}"`, home `Module_Core/Themes/TypeRamp.xaml` | R | The rung names and the path are one repository's design system |
| MySQL writes go through stored procedures | U | States the shape |
| Use `p_Status` / `p_ErrorMsg`, never raw SQL | R | Those procedure names are one repository's schema |
| A DAO returns a result type and never throws for expected failure | U | States the shape |
| A DAO returns `Model_Dao_Result<T>` | R | That type belongs to one repository |
| The main window footer shows the user's label buttons | R | A product fact about one application |
| `ViewModel_*` never calls `Dao_*` directly | P | The layering is portable; the type-name prefixes are one repository's convention |

The same reading applies to other stacks: a universal testing rule stays universal, while the test
project's path, its fixture names and its database name are facts. When a sentence mixes both, split
it — the shape goes to user scope, the example stays behind.

## Output expectations

Report, in this order:

1. What moved, with the user-scope path and the tier.
2. What stayed, and the sentence-level reason it is a fact rather than a rule.
3. What was deleted from the repository, and what pointer replaced it.
4. The always-load delta in tokens.
5. Anything that could not be verified, stated as unverified rather than as done.
6. The drift risk now that one copy exists and the source repository no longer has one.

Do not commit, and do not push, unless the repository's own rules ask for it and the owner approves.

## Quality assurance

- [ ] Every promoted artifact appears under Personal and is gone from Repository in the harness
      listings.
- [ ] Every promoted file is named `{Platform}_{Convention}`, and its frontmatter `name` matches the
      base name; no skill folder was renamed to underscores.
- [ ] No promoted file duplicates or contradicts an existing user-scope file; any overlap was merged
      into the existing file rather than added beside it.
- [ ] No file exists in both scopes except a pointer that states nothing.
- [ ] Every manifest hash matches the user copy.
- [ ] The marker grep finds no unexplained repo fact in a promoted file.
- [ ] Every promoted `description` reads as relevant in a repository that has none of this code.
- [ ] Guard tests, analyzers and `.editorconfig` are still in the repository, untouched, and name the
      rule they enforce.
- [ ] Nothing outside the approved list changed.

## After every repository has run this

User scope is now the single source. Take a backup of `%USERPROFILE%\.copilot\` —
`instructions/`, `skills/`, `agents/`, `prompts/` and `conventions-manifest.json` — and restore it to
the same path on the other development machine. Restore the manifest with the folders: it is the only
record of what each file was promoted from, and without it a later promotion cannot tell an already
promoted file from a new candidate.
