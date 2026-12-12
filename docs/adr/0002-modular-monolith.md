# 0002. Structure the backend as a modular monolith

- **Status:** Accepted
- **Date:** 2026-12-12

## Context

The app has a few distinct jobs: take links and run jobs, call AI, make PDFs, send
notifications. It runs as one family app on a NAS with 8 GB of RAM, built by one
developer. The code should still be easy to grow and to read as a portfolio piece, and
each piece should be swappable (for example a local model instead of Foundry).

## Decision

One ASP.NET Core process, with the backend split into **modules**: Ingestion,
Processing, Recipes, Notifications. Each is a class library under `src/modules/`:

- Implementation is `internal`. Only a `Contracts` namespace (interfaces + records) and
  an `AddXxxModule()` / `MapXxxEndpoints()` registration class are public.
- Module dependencies point one way (Ingestion → Processing → Recipes; Ingestion →
  Notifications). Architecture tests enforce both rules.
- Each module owns its tables; no cross-module queries.
- Modules talk through in-process interface calls. No message bus.
- Inside a module, code is organized by feature (`Jobs/`, `Pipeline/`, `Endpoints/`),
  not by technical layer.

## Consequences

- One container, one process, one database file: cheap to run, simple to debug.
- Boundaries are real (compiler + tests), so a module could later move to its own
  service, but we don't pay for that now.
- Contracts live in the same assembly as the implementation, so a consumer's project
  references the implementation project. `internal` keeps it from being used; separate
  `*.Contracts` projects would make that physical but double the project count.
- In-process calls mean a slow AI call holds the worker. Acceptable: one job at a time.

## Alternatives considered

- **Single project with folders.** Simplest, but nothing stops a folder from reaching
  into another; boundaries erode quietly.
- **Clean Architecture layers (Domain/Application/Infrastructure/Api).** Splits by
  technical concern, so one feature touches four projects. Lots of ceremony for an app
  this size; layering can still be applied inside a module if one grows complex.
- **Microservices.** Separate deployables, network calls, and more memory on a small
  NAS. Solves team-scaling problems this project doesn't have.
