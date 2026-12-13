---
name: comprehensive-research
description: 'Run a multi-source research pass before writing documentation, standards compliance work, or library guidance. Use when asked to do research first, check current best practices, read multiple sources, or gather evidence before producing an artifact. Keywords: research first, comprehensive research, multiple sources, authoritative sources, best practices, latest standards, evidence gathering, citations.'
license: MIT
---

# Comprehensive Research

Read from many authoritative sources, synthesise, then **stop and wait for the user's command**
before creating anything.

## Read the reference

[research-workflow.md](./references/research-workflow.md) has the full method: source hierarchy,
the ten-source minimum, the synthesis structure, the quality checklist, and the mistakes to avoid.

## Workflow

1. Identify sources by authority, recency, completeness and reputation — official documentation
   before tutorials.
2. Read broadly across source types; cross-reference anything that conflicts.
3. Synthesise into: core concepts, latest standards, best practices, anti-patterns, canonical
   examples, required vs optional, version constraints.
4. Present the summary.
5. **Stop.** Do not create files until the user says to.

## Guardrails

- Ten sources per major topic is the floor, not a stretch goal.
- Note publication dates and version numbers; skip deprecated guidance unless asked for it.
- Say plainly which sources disagreed.
- In this repository, apply the result within `docs/` conventions and the Markdown style rules in
  `instructions/documentation/markdown-style.instructions.md`.
