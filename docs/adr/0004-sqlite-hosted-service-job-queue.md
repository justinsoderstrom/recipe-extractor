# 0004. Run background jobs with SQLite and a hosted service

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

Processing a video takes tens of seconds to minutes, so it can't happen inside the
HTTP request. Jobs must survive an app restart. Volume is tiny (a few jobs a day), and
the NAS has little memory to spare.

## Decision

- **SQLite is the queue.** A job row with `Status = Queued` is a queued job. EF Core
  migrations create the schema at startup.
- **A `BackgroundService` is the worker.** It takes the oldest queued job, runs the
  pipeline, records the outcome, and repeats. One job at a time.
- **A bounded `Channel` is a doorbell.** Submitting a job rings it so the worker starts
  immediately; otherwise the worker polls every 30 seconds. Losing a ring is harmless
  because the database is the source of truth.
- **Restart recovery.** On startup, jobs left `Running` are put back to `Queued`.
- The API returns **202 Accepted** with a `Location` header; clients poll `GET /api/jobs/{id}`.

## Consequences

- No extra infrastructure: no Redis, no RabbitMQ, no broker container.
- Single instance only: two app instances would both pick the same job. Fine for a NAS;
  multi-instance would need row claiming (`UPDATE ... WHERE Status = 'Queued'`) or a broker.
- No automatic retries yet; a failed job stays failed. Retry is a later feature.

## Alternatives considered

- **Hangfire / Quartz.NET.** Capable, but add dashboards, schemas and concepts we don't
  need for one job type.
- **Fire-and-forget `Task.Run`.** Lost on restart and invisible to users.
- **Azure Service Bus / Storage Queues.** A cloud dependency and cost for something a
  local table does well at this scale.
