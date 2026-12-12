# Recipe Extractor

[![CI](https://github.com/justinsoderstrom/recipe-extractor/actions/workflows/ci.yml/badge.svg)](https://github.com/justinsoderstrom/recipe-extractor/actions/workflows/ci.yml)
[![CodeQL](https://github.com/justinsoderstrom/recipe-extractor/actions/workflows/codeql.yml/badge.svg)](https://github.com/justinsoderstrom/recipe-extractor/actions/workflows/codeql.yml)
[![License: MIT](https://img.shields.io/badge/License-MIT-blue.svg)](LICENSE)

Paste a cooking video link on your phone. A small app on your home server finds the
recipe, saves it as a PDF on your NAS, and sends a push notification when it's ready.

Built for a family on a UGREEN DXP2800 NAS (8 GB RAM), and self-hostable on any
Docker host. Light, deterministic work runs at home; AI work runs on Microsoft Foundry.

> **Status: foundation.** The phone UI, job API, background worker, and Docker setup
> work. Video download, AI recipe extraction, PDFs, and push notifications are the next
> milestones (see the [roadmap](docs/roadmap.md)), so every job currently ends with
> "not implemented yet".

<img src="docs/images/mobile-ui.png" alt="The phone UI: a video link field, a Get recipe button, and a list of recent jobs with their status" width="300">

## How it works

```mermaid
flowchart LR
    phone["📱 Phone browser"] -->|paste link| app
    subgraph nas["Home NAS (Docker)"]
        app["Recipe Extractor<br/>ASP.NET Core + React"]
        db[("SQLite<br/>job queue")]
        share[/"Recipes share<br/>(PDFs)"/]
        app --- db
        app -->|write PDF| share
    end
    app -->|download video| yt["YouTube"]
    app -->|transcribe + extract| foundry["Microsoft Foundry<br/>(Azure)"]
    app -->|push| ntfy["ntfy"] -->|notification| phone
```

More diagrams and the reasoning behind them: [architecture](docs/architecture.md).

## Self-host it

You need Docker with Compose (the UGOS Docker app includes it).

```sh
git clone https://github.com/justinsoderstrom/recipe-extractor.git
cd recipe-extractor
cp .env.example .env      # set PUID/PGID to your user (run `id`), and TZ
docker compose up -d --build
```

Open `http://<your-server-ip>:8080` on your phone. Step-by-step NAS notes:
[self-hosting guide](docs/self-hosting.md).

The app has **no sign-in**. Keep it on your home network (or a private network such as
Tailscale); do not expose it to the internet.

## Develop it

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) and
[Node.js 26](https://nodejs.org/). The baseline is .NET SDK **10.0.403**, Node
**26.13.0**, npm **11.20.0**. No credentials or cloud accounts are needed.

```sh
npm --prefix src/web ci
dotnet restore tests/api/RecipeExtractor.Api.Tests.csproj --locked-mode
```

Run the API and the Vite dev server in two terminals (or press F5 with the
**Recipe Extractor** profile in Visual Studio or VS Code):

```sh
dotnet watch --project src/api/RecipeExtractor.Api.csproj
```

```sh
npm --prefix src/web run dev
```

Open [localhost:5173](http://localhost:5173). Vite proxies `/api` to the API on
[localhost:5080](http://localhost:5080/api/health). The API creates its SQLite database
in `src/api/data/` on first start.

The full check list (the same one CI runs) is in the [development guide](docs/development.md#checks-and-formatting).

## Documentation

| Read this | For |
| --- | --- |
| [Architecture](docs/architecture.md) | Diagrams, modules, job lifecycle, boundaries |
| [Decisions (ADRs)](docs/adr/README.md) | Why each major choice was made |
| [Roadmap](docs/roadmap.md) | What's built and what's next |
| [Self-hosting](docs/self-hosting.md) | Running it on a NAS |
| [Development](docs/development.md) | Setup, debugging, checks |
| [Domain language](CONTEXT.md) | The words the code uses |
| [AGENTS.md](AGENTS.md) | Instructions for AI coding agents |
| [Security](SECURITY.md) | Reporting issues, secrets, network exposure |

Licensed under [MIT](LICENSE).
