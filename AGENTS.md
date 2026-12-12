# Repository guidelines for AI agents

Recipe Extractor turns cooking-video links into recipe PDFs on a home NAS. It's an
open-source **modular monolith**: ASP.NET Core (.NET 10) + React/TypeScript, one Docker
container. Read [docs/architecture.md](docs/architecture.md) and
[docs/roadmap.md](docs/roadmap.md) before feature work, and the [ADRs](docs/adr/README.md)
before changing a decision. Use the terms in [CONTEXT.md](CONTEXT.md).

## Map

| Path | What |
| --- | --- |
| `src/api` | Host only: `Program.cs` composes modules, serves the built SPA from `wwwroot/` |
| `src/modules/Ingestion` | Jobs (`Jobs/`), SQLite + migrations (`Persistence/`), worker (`Pipeline/`), `/api/jobs` (`Endpoints/`), link parsing + download (`Sources/`) |
| `src/modules/Processing` | AI recipe extraction (`Contracts/IRecipeExtractor`) |
| `src/modules/Recipes` | `Recipe` model, PDF writer (`Contracts/IRecipeDocumentWriter`) |
| `src/modules/Notifications` | Push notifications (`Contracts/INotifier`) |
| `src/web` | React 19, Vite, strict TS, Tailwind, TanStack Query; features in `src/features/<name>/` |
| `tests/api` | xUnit v3 integration, unit and architecture tests |
| `docs` | Architecture (Mermaid), ADRs, roadmap, self-hosting, development |
| `Dockerfile`, `compose.yaml`, `.env.example` | Self-hosting |

## Module rules (tests enforce these)

- Only a module's `Contracts` namespace and its `XxxModule` class may be `public`.
  Everything else is `internal`. Tests see internals via `InternalsVisibleTo`.
- Allowed references: Ingestion → Processing, Recipes, Notifications; Processing → Recipes.
  Never add a reference that points back up. Update `ModuleBoundaryTests` and
  docs/architecture.md together if a new edge is truly needed.
- A module owns its tables (prefix `<module>_`) and DbContext; never query another's.
- New integration = implement the module's contract internally and register it in
  `XxxModule`. Replace the `Pending*` placeholder rather than adding a second one.
- A pipeline step that is unavailable throws `NotSupportedException` with a
  user-readable message; the job shows that message. Other exceptions show a generic one.
- Job state changes only through `ExtractionJob` methods.

## Setup and commands

Baseline: .NET SDK 10.0.403 (patch roll-forward), Node 26.13.0, npm 11.20.0. Run from
the repository root. No credentials are needed.

```sh
npm --prefix src/web ci
dotnet restore tests/api/RecipeExtractor.Api.Tests.csproj --locked-mode
```

Verify before claiming work is done (CI runs exactly these):

```sh
npm --prefix src/web run format:check
npm --prefix src/web run lint
npm --prefix src/web run typecheck
npm --prefix src/web test
npm --prefix src/web run build
for p in src/api/*.csproj src/modules/*/*.csproj tests/api/*.csproj; do dotnet format "$p" --verify-no-changes --no-restore; done
dotnet build tests/api/RecipeExtractor.Api.Tests.csproj --configuration Release --no-restore
dotnet test --project tests/api/RecipeExtractor.Api.Tests.csproj --configuration Release --no-build --no-restore
docker build -t recipe-extractor:dev .   # when touching Docker or project files
```

`dotnet format` must be run per project; formatting one project doesn't check its
references. Target .NET projects explicitly, not the `.slnx` (it contains the
JavaScript project). Adding a NuGet package updates `packages.lock.json`; commit it.

Database changes: edit the model, then

```sh
dotnet ef migrations add <Name> --project src/modules/Ingestion --startup-project src/api --context IngestionDbContext --output-dir Persistence/Migrations
```

and change the generated migration class from `public` to `internal` (module rule).
Migrations apply automatically on startup.

## Style and tests

- C#: file-scoped namespaces, primary constructors, `sealed` by default, `TimeProvider`
  for time, `[LoggerMessage]` source-generated logging, `TypedResults` in endpoints.
  Warnings are errors.
- TypeScript: strict, PascalCase components, camelCase values, Prettier + Tailwind order.
- Test observable behavior through real boundaries: HTTP via `ApiFactory`
  (real app, temp SQLite file), fakes only at module contracts. Frontend tests stub
  `fetch`, not hooks. No network or credentials in tests.
- Every feature gets tests; every fix gets a regression test.

## Git, security, docs

- Short-lived branches, PRs to `main`, concise imperative commit subjects. Include a
  screenshot for UI changes.
- Open source: never commit secrets. Secrets come from environment variables / `.env`
  (ignored) and .NET user-secrets locally. Never put secrets in `VITE_*` variables.
  Add a setting to `.env.example` only when code reads it.
- Treat submitted links, captions, transcripts, and model output as untrusted input.
- When behavior or structure changes, update the matching doc and Mermaid diagram in the
  same PR. Record significant decisions as a new ADR.
