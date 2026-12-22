# Code Review Guide

<!--
HOW TO FILL THIS TEMPLATE (instructions for the AI agent):
- The finished file is docs/CODE_REVIEW.md. Links are written for that place, so they look
  broken in the template folder.
- Replace the generic examples in §2 and §4 with ones from this project, and name the
  AGENTS.md sections each area checks against instead of repeating their rules.
- §5 starts empty. Add an entry when a review flags something that was decided on purpose.
- Remove all HTML comments when done, but keep the [placeholders] of the report template.
-->

How to review this project and write the report. The report skeleton is in [Report Template](#report-template) at the end. Saving the report and acting on it follows [AGENTS.md](../AGENTS.md) "Code review".

## 1. Scope and Preparation

- Review the diff against the main branch (`git diff main...HEAD`) unless you were asked for a PR, a file set or the whole codebase. Record the commit SHA: the line numbers in the report refer to it.
- Read [AGENTS.md](../AGENTS.md) first. Its sections are the checklist (see [What to Check](#4-what-to-check)), so this guide doesn't repeat them. Read the parts of [SPEC.md](./SPEC.md) and [ARCHITECTURE.md](./ARCHITECTURE.md) that cover the code under review.
- Run the build and test commands from AGENTS.md and record the results. If you can't run them, say why.
- <!-- What not to review, e.g. generated code, vendored dependencies, submodules -->

## 2. Severity and Review Status

Severity measures impact, not category: a bug can be High or Low. High and Medium fixes need approval, so pick the level carefully.

| Severity | Meaning | Examples |
|---|---|---|
| **High** | Blocks merging. Exploitable security flaw, data loss, an action on the wrong entity, a crash or broken core feature, or a broken "🚫 Never" rule in AGENTS.md. | A credential in a URL or log, a missing authorization check |
| **Medium** | Wrong behavior in a realistic case, a resource leak, or a broken AGENTS.md convention that leads to bugs. Changed logic without tests. | An unreleased connection, a cache key that mixes two tenants |
| **Low** | No wrong behavior. Readability, naming, small duplication, comments, a doc gap. | An unused parameter, an outdated comment |

The review status follows from the findings:

- **Critical Issues:** at least one High.
- **Needs Work:** at least one Medium, no High.
- **Pass:** only Low findings, or none.

## 3. Findings

Write each finding in this format:

```markdown
**BUG-01 [High | Medium | Low] [Title]** (`path/to/file:line`)
* **Problem:** What is wrong and what it causes.
* **Scenario:** Concrete input or state → wrong result.
* **Verified:** Yes (how: a test, a run, the callers read) | Plausible (what is still unconfirmed)
* **Fix:** The specific change, with a code sketch if it helps.
```

- **IDs:** one prefix per section (`SEC`, `BUG`, `PERF`, `ARCH`, `ERR`, `TEST`), numbered from `01` in each report. The action items and any follow-up commit or PR refer to findings by ID.
- **Evidence:** a finding needs a scenario. If you can't name one, it goes under Open Questions or is left out. Before you report something as missing, check that nothing else handles it: the callers, middleware, framework defaults.
- **One root cause, one finding:** list further locations of the same problem under that finding. Put each finding in the section of its main impact. Within a section, order findings from most to least severe.
- **Safe to share:** never paste credentials, tokens or real personal data into a report. Use placeholders.

## 4. What to Check

Each area names the AGENTS.md sections it checks against, plus points AGENTS.md doesn't cover.

- **Security:** "Security & Data Protection", "🚫 Never". Also: authorization on every entry point, injection (SQL, HTML, shell, URL), redirects and outbound requests to addresses a user controls, secrets or untrusted text in logs.
- **Bugs:** "Known Pitfalls". Also: null values, race conditions, state changed after an asynchronous call when it is no longer current, unreleased resources (connections, streams, timers, subscriptions).
- **Performance:** whole lists loaded where paging would do, N+1 calls to a database or service, caches without limits or with incomplete keys, large bodies buffered instead of streamed.
- **Architecture & code quality:** "Code Conventions" and the layering rules in ARCHITECTURE.md §3. If code was deleted or renamed as unused, check that nothing reaches it by reflection, dependency injection, serialization, routing or scripts.
- **Error handling & logging:** swallowed exceptions, internal error details shown to users, missing context in logs.
- **Tests & documentation:**
  - Changed logic has tests that would fail without the change.
  - The documents are updated as AGENTS.md "Where Documentation Goes" describes. `[Planned]` tags are resolved once a feature is done.
  - "⚠️ Ask first" changes were agreed.

## 5. Deliberate Choices: Don't Flag

These look like mistakes but are decided and documented. If you think one is wrong, raise it under Open Questions, not as a finding.

- <!-- The choice, why it is deliberate, and where it is documented (ADR, SPEC.md section, issue) -->

## Report Template

Copy the block below to `reviews/YYYY-MM-DD_HH-MM-SS_review.md`, fill it in and delete the placeholder text. A section without findings says "No issues found."

````markdown
# 🤖 Code Review Report

## 📋 Metadata

* **Date:** [YYYY-MM-DD HH:MM:SS, local time, as in the file name]
* **Reviewer:** [Agent and model, or person]
* **Scope:** [Branch, PR #n, file set, or whole codebase]
* **Commit:** [Short SHA that the line numbers refer to]
* **Reviewed Files/Modules:** [Files or globs]
* **Not Reviewed:** [What was left out and why, or "Nothing"]
* **Main Purpose of Code:** [What this code does, in 1–2 sentences]
* **Build & Tests:** build [passed | failed], tests [n passed, n failed, n skipped | not run, because …]
* **Review Status:** [Pass | Needs Work | Critical Issues]
* **Findings:** [n High, n Medium, n Low]

## 📝 Summary

[2–4 sentences: the overall state of the code, the most important risks, and what is done well.]

## 🚨 1. Security & Vulnerabilities

[Findings SEC-01, SEC-02, … in the format of §3, or "No issues found."]

## 🐛 2. Bugs & Logic Errors

[Findings BUG-01, …, or "No issues found."]

## ⚡ 3. Performance & Efficiency

[Findings PERF-01, …, or "No issues found."]

## 🏗️ 4. Architecture & Code Quality

[Findings ARCH-01, …, or "No issues found."]

## 🛡️ 5. Error Handling & Logging

[Findings ERR-01, …, or "No issues found."]

## 🧪 6. Tests & Documentation

[Findings TEST-01, …, or "No issues found."]

## ❓ 7. Open Questions

* [A question about intent or design that the review can't settle, with its location. Or "None."]

## 🎯 8. Action Items

### 🔴 High (blocks merging)
* [ ] **SEC-01** [One-line summary of the fix]

### 🟡 Medium
* [ ] **BUG-01** [One-line summary of the fix]

### 🟢 Low
* [ ] **ARCH-01** [One-line summary of the fix]
````
