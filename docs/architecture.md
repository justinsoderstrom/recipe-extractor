# Architecture

Recipe Extractor is a **modular monolith**: one ASP.NET Core process, one deployable
container, split inside into modules with enforced boundaries. A React app is built
into the same container and served by the API.

Diagrams use [Mermaid](https://mermaid.js.org/) so GitHub renders them and they stay
diffable text. Sections marked _planned_ describe the roadmap, not current code.

## System context

```mermaid
flowchart TB
    person["👤 Family member<br/>(phone on home Wi-Fi)"]
    subgraph home["Home network"]
        subgraph nas["UGREEN DXP2800 NAS · Docker"]
            app["Recipe Extractor container<br/>.NET 10 · ~50 MB RAM idle"]
        end
        share[/"NAS share: Recipes/ (planned)"/]
    end
    youtube["YouTube"]
    foundry["Microsoft Foundry<br/>speech-to-text · LLM · vision"]
    ntfy["ntfy.sh (or self-hosted ntfy)"]

    person -->|"HTTP :8080<br/>submit link, see status"| app
    app -->|"yt-dlp (planned)"| youtube
    app -->|"HTTPS (planned)"| foundry
    app -->|"write PDF (planned)"| share
    app -->|"publish (planned)"| ntfy
    ntfy -->|push notification| person
    person -->|"open PDF (UGOS app / SMB)"| share
```

**Split of work** ([ADR 0003](adr/0003-self-host-on-nas-with-azure-ai.md)): anything
deterministic and cheap (downloading, PDF rendering, storage, the queue) runs on the
NAS. Anything that needs a big model runs on Azure, pay-per-use.

## Modules

```mermaid
flowchart LR
    host["RecipeExtractor.Api<br/><i>host: composes modules,<br/>serves the React app</i>"]
    subgraph modules["src/modules"]
        ingestion["<b>Ingestion</b><br/>job API · SQLite job store<br/>background worker · source download"]
        processing["<b>Processing</b><br/>IRecipeExtractor<br/>(Foundry, planned)"]
        recipes["<b>Recipes</b><br/>Recipe · IRecipeDocumentWriter<br/>(PDF to NAS, planned)"]
        notifications["<b>Notifications</b><br/>INotifier<br/>(log now, ntfy planned)"]
    end
    host --> ingestion & processing & recipes & notifications
    ingestion -->|Contracts| processing
    ingestion -->|Contracts| recipes
    ingestion -->|Contracts| notifications
    processing -->|Contracts| recipes
```

| Module | Owns | Public surface (`Contracts`) |
| --- | --- | --- |
| Ingestion | Extraction jobs, `ingestion_jobs` table, `/api/jobs`, the worker, link validation, source download | none: it's the orchestrator |
| Processing | AI calls to Microsoft Foundry | `IRecipeExtractor`, `SourceMaterial` |
| Recipes | The recipe model, PDF rendering, the output folder | `Recipe`, `IRecipeDocumentWriter`, `RecipeDocument` |
| Notifications | Push delivery | `INotifier`, `Notification` |

### Boundary rules (enforced by tests)

Each module is one class library. Everything is `internal` except its `Contracts`
namespace and its `XxxModule` registration class. `ModuleBoundaryTests` fails the build if:

- a module makes any other type public, or
- a module references a module that isn't in its allowed list (the arrows above).

So Ingestion can call `IRecipeExtractor` but cannot touch Processing's Foundry client,
and Recipes can never depend on Ingestion. Modules also own their tables (prefixed with
the module name) and never query another module's tables. Why this shape, and not
microservices or Clean Architecture layers: [ADR 0002](adr/0002-modular-monolith.md).

## Job lifecycle

```mermaid
stateDiagram-v2
    [*] --> Queued: POST /api/jobs
    Queued --> Running: worker picks oldest
    Running --> Completed: recipe(s) found, PDF saved
    Running --> NoRecipeFound: video has no recipe
    Running --> Failed: error or unsupported step
    Running --> Queued: app restarted mid-job
    Completed --> [*]
    NoRecipeFound --> [*]
    Failed --> [*]
```

Transitions live in `ExtractionJob` methods (`Start`, `Complete`, `Fail`, ...), which
throw on an invalid move, so no code can put a job in an impossible state.

## Processing a job

```mermaid
sequenceDiagram
    autonumber
    actor Phone
    participant API as Ingestion API
    participant DB as SQLite
    participant W as ExtractionJobWorker
    participant P as Processing
    participant R as Recipes
    participant N as Notifications

    Phone->>API: POST /api/jobs {url}
    API->>API: validate + normalize link
    API->>DB: insert job (Queued)
    API-->>W: ring doorbell (JobQueueSignal)
    API-->>Phone: 202 Accepted + Location
    W->>DB: take oldest Queued, mark Running
    W->>W: fetch source (yt-dlp, planned)
    W->>P: ExtractAsync(source material)
    P-->>W: recipes (maybe none)
    W->>R: WriteAsync(recipes) → PDF on NAS
    W->>DB: mark Completed / NoRecipeFound / Failed
    W->>N: NotifyAsync(...)
    loop every 3 s while a job is active
        Phone->>API: GET /api/jobs
    end
```

The background job design (SQLite as the queue, a hosted service as the worker, a
channel as a wake-up signal, one job at a time) is in
[ADR 0004](adr/0004-sqlite-hosted-service-job-queue.md).

## Deployment

```mermaid
flowchart LR
    subgraph image["Docker image (multi-stage)"]
        direction TB
        s1["node:26 → npm run build"] --> s3
        s2["dotnet/sdk:10.0 → publish"] --> s3
        s3["dotnet/aspnet:10.0 runtime<br/>API + wwwroot/ (React)"]
    end
    image --> container["container :8080<br/>user PUID:PGID · 512 MB cap"]
    container --- vol[("./data → /data<br/>recipe-extractor.db")]
```

One container serves both the API and the static React files, so the NAS runs one small
process. In development, Vite serves the frontend with hot reload and proxies `/api`.

## Frontend

`src/web` is React 19 + TypeScript (strict) + Vite + Tailwind CSS.

- **Feature folders.** `src/features/jobs/` holds the API client, hooks, and components
  for jobs, mirroring backend modules. New features get new folders.
- **Server state with TanStack Query.** `useJobs` / `useSubmitJob` own fetching,
  caching, and polling (only while a job is active). Components stay declarative:
  no hand-written `useEffect` + `fetch`.
- **Typed API client.** `api.ts` mirrors the C# `JobResponse`. A 400 becomes a
  `ValidationError` carrying the server's message.
- **Phone-friendly entry.** `/?url=<link>` pre-fills the form, so an iOS Shortcut or
  Android share action can open the app straight from the YouTube share sheet.

## Configuration

Settings come from `appsettings.json`, overridden by environment variables
(`Section__Key`). Nothing secret is in the repository; secrets added later (Foundry key,
ntfy token) use .NET user-secrets locally and `.env` on the NAS.

| Setting | Default | Notes |
| --- | --- | --- |
| `ConnectionStrings__RecipeExtractor` | `Data Source=data/recipe-extractor.db` (`/data/...` in Docker) | SQLite file; folder is created on start |
| `AllowedHosts` | localhost only (`*` in Compose) | Host header filter |
| `ASPNETCORE_HTTP_PORTS` | `8080` in Docker | |

## Security notes

- **No authentication.** Safe only on a trusted network. Remote access is planned via
  Tailscale, not port forwarding.
- **Untrusted input.** Submitted links are parsed strictly: only HTTPS YouTube hosts and
  11-character video IDs are accepted, and the server rebuilds the URL itself. This
  prevents the NAS from being pointed at internal addresses (SSRF).
- **Untrusted content (planned).** Captions, transcripts, and model output are treated as
  data: structured output, validation, and "no recipe" as a valid answer.
- **Logs** contain links and job IDs, never secrets.
