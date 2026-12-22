# Architecture

<!--
HOW TO FILL THIS TEMPLATE (instructions for the AI agent):
- Analyse the codebase (entry points, modules, dependencies, configs, infrastructure files)
  and draft each section. Mark assumptions with "(assumption – please confirm)".
- Ask the user about business context, decisions and constraints that are not visible in code.
- Describe the stable big picture, not implementation details that change weekly.
- Use Mermaid diagrams where helpful. Remove all HTML comments when done.
- Links are written for the finished file's place (docs/ARCHITECTURE.md), so they look broken
  in the template folder.
-->

**Maintainer(s):**

## 1. Context

<!-- What problem does the system solve? Who/what interacts with it? -->

- **Business purpose:**
- **Users / actors:**
- **External systems:** <!-- e.g. ERP, PIM, shop system, payment provider, warehouse/logistics -->

```mermaid
flowchart LR
    User[User / Client] --> System[This System]
    System --> ExtA[External System A]
    System --> ExtB[External System B]
```

## 2. Quality Goals & Constraints

| Priority | Quality goal | Description / target |
|---|---|---|
| 1 | | <!-- e.g. availability 99.9%, response time < 300 ms --> |
| 2 | | |
| 3 | | |

**Constraints:** <!-- technical, organisational, legal (e.g. GDPR, hosting in EU), budget -->

- 

## 3. Building Blocks / Components

```mermaid
flowchart TB
    A[Component A] --> B[Component B]
    B --> C[(Database)]
```

| Component | Location in repo | Responsibility | Depends on |
|---|---|---|---|
| | | | |

### Layering & dependency rules

<!-- e.g. "domain/ must not import from infrastructure/", "UI only talks to API layer" -->

- 

## 4. Data

- **Main entities:** <!-- e.g. Article/SKU, Order, Customer -->
- **Storage:** <!-- DBs, caches, file storage, queues -->
- **Data ownership:** <!-- which component is source of truth for what -->
- **Personal data (PII):** <!-- where stored, how protected, retention -->

## 5. Key Flows

<!-- Describe the 2–5 most important runtime flows. -->

### Flow: <!-- e.g. Order placement -->

```mermaid
sequenceDiagram
    participant C as Client
    participant A as API
    participant D as Database
    C->>A: Request
    A->>D: Query
    D-->>A: Result
    A-->>C: Response
```

## 6. Interfaces & Integrations

| Interface | Type | Direction | Format / protocol | Docs |
|---|---|---|---|---|
| | <!-- REST, GraphQL, event, file, DB --> | <!-- in / out --> | | |

## 7. Deployment & Infrastructure

- **Environments:** <!-- dev, staging, prod -->
- **Hosting:**
- **CI/CD pipeline:**
- **Repository settings:** <!-- settings that no file in the repo shows: branch protection or rulesets, required checks by name, Actions policies, registry variables -->
- **Runtime version policy:** <!-- e.g. "stay on the current LTS, take patches automatically; a new major version is a deliberate change". Name every place that sets the version: Dockerfile, CI, dev container, update bot -->
- **Configuration & secrets management:**
- **Monitoring / logging / alerting:**

## 8. Cross-cutting Concerns

- **Authentication & authorization:**
- **Security:** <!-- trust boundaries, handling of untrusted input, outbound requests (SSRF), secrets at rest, rate limiting -->
- **Error handling:**
- **Logging & tracing:**
- **Caching:**
- **Internationalisation:**
- **Performance:**

## 9. Architecture Decisions

<!-- One row per ADR. Context, alternatives and consequences go in docs/adr/NNNN-title.md. -->

| ADR | Decision | Status | Date |
|---|---|---|---|
| [0001](./adr/0001-title.md) | | <!-- Proposed / Accepted / Superseded by ADR NNNN --> | |

## 10. Technical Debt & Risks

<!-- Technical and operational risks only. Product risks go in SPEC.md §13. -->

| Item | Impact | Mitigation / plan |
|---|---|---|
| | | |

## 11. Glossary

| Term | Meaning |
|---|---|
| | |
