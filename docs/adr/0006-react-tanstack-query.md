# 0006. Manage frontend server state with TanStack Query

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

The UI submits jobs and shows their status, polling while a job is in progress. Doing
this with `useEffect` + `fetch` means hand-writing loading/error state, cancellation,
deduplication, and interval cleanup in every component.

## Decision

Use [TanStack Query](https://tanstack.com/query) for all data that lives on the server.
Hooks in each feature folder (`useJobs`, `useSubmitJob`) wrap a small typed `fetch`
client. Polling is a `refetchInterval` that is on only while any job is active. After
a submit, the jobs query is invalidated and refetched.

## Consequences

- Components read `{ data, isPending, isError }` and stay declarative.
- One dependency (~13 kB gzipped) and a concept to learn: query keys and invalidation.
- No global state library (Redux/Zustand) is needed; local UI state uses `useState`.

## Alternatives considered

- **Plain `useEffect` + `fetch`.** Fine for one call, error-prone as features grow.
- **SWR.** Similar and smaller; TanStack Query has richer mutations and devtools and is
  the more common choice in job postings.
- **SignalR push instead of polling.** Nicer, but a persistent connection and more code
  for status that changes a few times per job.
