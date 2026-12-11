# Architecture

<!--
HOW TO FILL THIS TEMPLATE (instructions for the AI agent):
- Analyse the codebase (entry points, modules, dependencies, configs, infrastructure files)
  and draft each section. Mark assumptions with "(assumption – please confirm)".
- Ask the user about business context, decisions and constraints that are not visible in code.
- Describe the stable big picture, not implementation details that change weekly.
- Use Mermaid diagrams where helpful. Remove all HTML comments when done.
-->

**Last updated:** <!-- YYYY-MM-DD -->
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
- **Configuration & secrets management:**
- **Monitoring / logging / alerting:**

## 8. Cross-cutting Concerns

- **Authentication & authorization:**
- **Error handling:**
- **Logging & tracing:**
- **Caching:**
- **Internationalisation:**
- **Performance:**

## 9. Architecture Decisions

<!-- Short list; details in docs/adr/NNNN-title.md -->

| ADR | Decision | Status | Date |
|---|---|---|---|
| 0001 | | <!-- proposed / accepted / superseded --> | |

## 10. Technical Debt & Risks

| Item | Impact | Mitigation / plan |
|---|---|---|
| | | |

## 11. Glossary

| Term | Meaning |
|---|---|
| | |
