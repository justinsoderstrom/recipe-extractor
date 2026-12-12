# Architecture decision records

An ADR records one significant decision: the context, what we chose, what we gave up.
They are short, numbered, and never rewritten. When a decision changes, add a new ADR
and mark the old one as superseded.

| # | Decision | Status |
| --- | --- | --- |
| [0001](0001-lean-monorepo.md) | Keep the frontend, API, tests and docs in one repository | Accepted, partly superseded by 0002 |
| [0002](0002-modular-monolith.md) | Structure the backend as a modular monolith | Accepted |
| [0003](0003-self-host-on-nas-with-azure-ai.md) | Self-host on a home NAS; use Azure only for AI | Accepted |
| [0004](0004-sqlite-hosted-service-job-queue.md) | Run background jobs with SQLite and a hosted service | Accepted |
| [0005](0005-ntfy-push-notifications.md) | Send push notifications with ntfy | Accepted |
| [0006](0006-react-tanstack-query.md) | Manage frontend server state with TanStack Query | Accepted |

New ADR: copy [the template](template.md), take the next number.
