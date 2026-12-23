---
description: Implement the shared MTM Feedback Center and refactor the host diagnostic modules
---
Work only in the current checkout. Read applicable repository instructions before execution. Locate MTM_Feedback_Kit and read README.md, CHECKLIST.md and .github/skills/mtm-feedback-center/SKILL.md beneath it. Follow the linked references and inspect the mockup code and build guide. Use existing repository tooling, review gates, SpecKit practices and test conventions. Split into small sequential specs when needed. Keep working through authorized implementation and validation, recording actual evidence. Never mark a task complete on the strength of a design alone.

Identify the application from project evidence. Implement both employee and authorized reviewer workflows, including integration into existing error dialogs. Refactor the existing debug, error and logging owners and their callers. Do not leave a parallel pipeline. Use the shared mtm_feedback contract on the existing MySQL server. No edits to live schemas, no deployment, no auto-provisioning and no external publication. Coordinate shared migration changes in one owner location. Use test doubles or an authorized isolated test target and explicitly mark any unverified integration.

Put production files, durable docs and tests in their correct host locations. Keep the temporary kit separate. Report changed paths, architectural decisions, checklist status, evidence, build/test outcomes, unresolved issues, rollout and rollback. Do not commit, push, create issues or delete the kit without authorization.
