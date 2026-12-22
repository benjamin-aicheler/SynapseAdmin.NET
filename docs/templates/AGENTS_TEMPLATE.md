# AGENTS.md

<!--
HOW TO FILL THIS TEMPLATE (instructions for the AI agent):
- Fill this file together with the user. Explore the repository first (package files,
  build scripts, CI config, folder structure), then propose content and ask the user
  only about what you cannot infer.
- Prefer concrete, copy-pasteable commands over prose.
- Keep the file concise (target: < 300 lines and < 40 KB, since agents load it in every
  session). Move explanations to docs/ and link them.
- Links are written for the finished file's place (AGENTS.md at the repository root), so they look broken
  in the template folder.
- Remove all HTML comments and unused sections once the file is complete.
- Never put secrets, credentials or internal URLs with tokens in this file.
-->

## Project Overview

<!-- 2–4 sentences: What does this project do, for whom, and why does it exist? -->

- **Purpose:**
- **Primary users / consumers:**
- **Status:** <!-- e.g. production, beta, prototype, legacy (bugfixes only) -->
- **Owner / team:**

## Tech Stack

| Area | Technology | Version |
|---|---|---|
| Language | | |
| Framework | | |
| Database / storage | | |
| Package manager | | |
| Testing | | |
| CI/CD | | |
| Hosting / runtime | | |

## Setup & Commands

<!-- Exact commands. The agent will run these – make sure they work from the repo root. -->

```bash
# Install dependencies
<command>

# Start local development
<command>

# Run all tests
<command>

# Run a single test file / test case
<command>

# Lint & format
<command>

# Type check
<command>

# Build
<command>
```

**Prerequisites:** <!-- e.g. Docker running, env vars from .env.example, VPN, local DB -->

## Project Structure

<!-- Only the important directories. Explain responsibilities and boundaries. -->

```text
/
├── src/            # 
├── tests/          # 
├── docs/           # SPEC.md, ARCHITECTURE.md, CODE_REVIEW.md, adr/ (NNNN-title.md)
├── reviews/        # Code review reports
├── scripts/        # 
└── PLAN.md, TODO.md  # Plan and checklist of the active task
```

For architecture details see [ARCHITECTURE.md](./docs/ARCHITECTURE.md).

## Code Conventions

<!-- Only rules NOT already enforced by linters/formatters. Explain the "why" where useful. -->

- **Naming:**
- **Error handling:**
- **Logging:**
- **Testing expectations:** <!-- e.g. every new feature needs unit tests; coverage target -->
- **Comments & docs:**
- **Patterns to follow:** <!-- reference example files, e.g. "see src/api/orders.py as reference" -->
- **Patterns to avoid:**

## Workflow

- **Before starting:** <!-- e.g. read SPEC.md and ARCHITECTURE.md; PLAN.md and TODO.md if a task is active -->
- **Feature lifecycle (`SPEC → PLAN → TODO`):** Extend [SPEC.md](./docs/SPEC.md) first and tag the additions `[Planned]`. For a non-trivial change, fill [PLAN.md](./PLAN.md) and wait for its approval, then work through [TODO.md](./TODO.md) one task at a time. When finished, remove the `[Planned]` tags, update [ARCHITECTURE.md](./docs/ARCHITECTURE.md) if the structure or flows changed, and reset PLAN.md and TODO.md to their blank templates.
- **Where Documentation Goes:** Write each fact in one place and link to it from the others.
  - **Before recording a lesson,** check that it is durable and project-wide (not about the current task), not already enforced by a test, a linter or a code comment, and not already written down. Record it in the same PR as the change that taught it. Propose a rule the user didn't state or confirm in the PR description instead of adding it.
  - **AGENTS.md:** rules for working on the code, each a short rule or a trigger ("before changing X, read Y"). The explanation goes into one of the files below.
  - **[SPEC.md](./docs/SPEC.md):** what the system does and why: requirements, acceptance criteria, edge cases, product risks and decisions. No class or method names.
  - **[ARCHITECTURE.md](./docs/ARCHITECTURE.md):** how the system works: components, flows, technical risks. Each architecture decision gets a file in `docs/adr/` (`NNNN-title.md`).
  - **PLAN.md / TODO.md:** the current task only.
  <!-- Split out further files when a topic outgrows these, and list them here, e.g.
       docs/TESTING.md (how to test) or docs/reference/ (behavior of external systems). -->
- **Branching:** <!-- e.g. feature/<ticket-id>-short-description -->
- **Commits:** <!-- e.g. Conventional Commits: feat:, fix:, chore: -->
- **Before committing:** <!-- e.g. lint, type check and tests must pass -->
- **Pull requests:** <!-- e.g. target branch, approvals, how to link issues; or link CONTRIBUTING.md if the project has one -->
- **Code review:** Follow [CODE_REVIEW.md](./docs/CODE_REVIEW.md), save the report to `reviews/YYYY-MM-DD_HH-MM-SS_review.md`, and ask before fixing High or Medium findings.
- **Change size:** Keep changes small and focused. No unrequested large refactorings.

## Boundaries

### ✅ Always
- Take the behavior of an external API (methods, parameters, units) from its official reference, not from an SDK or client library, which can be wrong or outdated.
- Update [THIRD-PARTY-NOTICES.md](./THIRD-PARTY-NOTICES.md) in the same PR when a dependency that ships with the product is added or removed. <!-- remove if nothing is distributed -->

### ⚠️ Ask first
- Adding dependencies or changing CI config <!-- add others, e.g. DB schema changes, public APIs -->
- Renaming or removing a CI job, or changing its triggers: branch protection may require it by name, and every PR would then wait for a check that never comes.

### 🚫 Never
- Commit secrets, credentials, `.env` files or real customer/personal data
- Commit or push directly to the main branch, or force-push a shared branch
- Delete, rename or move code as "unused" only because it has no static caller. Check reflection, dependency injection, serialization, routing and scripts first, and list the known cases under "Known Pitfalls".
- <!-- e.g. modify generated files, edit migrations/ directly -->

## Security & Data Protection

<!-- e.g. GDPR rules, test data policy, handling of PII, approved external services -->

- 

## Known Pitfalls

<!-- Recurring issues, flaky tests, non-obvious setup steps, legacy areas. Add a short rule when the agent makes the same mistake twice; the explanation goes where "Where Documentation Goes" says. -->

- 

## Further Documentation

- [SPEC.md](./docs/SPEC.md) – living specification: requirements and acceptance criteria
- [ARCHITECTURE.md](./docs/ARCHITECTURE.md) – system design, components and decisions
- [CODE_REVIEW.md](./docs/CODE_REVIEW.md) – how to review: severities, finding format, report
- [PLAN.md](./PLAN.md) – implementation plan of the active task
- [TODO.md](./TODO.md) – open tasks and progress of the active task
