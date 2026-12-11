# AGENTS.md

<!--
HOW TO FILL THIS TEMPLATE (instructions for the AI agent):
- Fill this file together with the user. Explore the repository first (package files,
  build scripts, CI config, folder structure), then propose content and ask the user
  only about what you cannot infer.
- Prefer concrete, copy-pasteable commands over prose.
- Keep the final file concise (target: < 300 lines). Move long explanations to docs/ and link them.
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
├── docs/           # 
└── scripts/        # 
```

For architecture details see [ARCHITECTURE.md](./ARCHITECTURE.md).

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

- **Before starting:** <!-- e.g. read SPEC.md and PLAN.md; check TODO.md -->
- **Branching:** <!-- e.g. feature/<ticket-id>-short-description -->
- **Commits:** <!-- e.g. Conventional Commits: feat:, fix:, chore: -->
- **Before committing:** <!-- e.g. lint, type check and tests must pass -->
- **Pull requests:** see [CONTRIBUTING.md](./CONTRIBUTING.md)
- **Change size:** Keep changes small and focused. No unrequested large refactorings.

## Boundaries

### ✅ Always
- 

### ⚠️ Ask first
- <!-- e.g. adding new dependencies, DB schema changes, changing public APIs, CI config -->

### 🚫 Never
- Commit secrets, credentials, `.env` files or real customer/personal data
- <!-- e.g. modify generated files, edit migrations/ directly, push to main -->

## Security & Data Protection

<!-- e.g. GDPR rules, test data policy, handling of PII, approved external services -->

- 

## Known Pitfalls

<!-- Recurring issues, flaky tests, non-obvious setup steps, legacy areas. Add entries whenever the agent makes the same mistake twice. -->

- 

## Further Documentation

- [ARCHITECTURE.md](./ARCHITECTURE.md) – system design and components
- [CONTRIBUTING.md](./CONTRIBUTING.md) – contribution and review process
- [SPEC.md](./SPEC.md) – requirements of the current feature/project
- [PLAN.md](./PLAN.md) – implementation plan
- [TODO.md](./TODO.md) – open tasks and progress
