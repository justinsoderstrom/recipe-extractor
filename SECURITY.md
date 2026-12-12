# Security policy

## Current status

Recipe Extractor is meant to run on a trusted home network. It has **no
authentication**: anyone who can reach port 8080 can submit jobs and see job history.
Do not port-forward it or expose it to the internet. Use a private network such as
Tailscale for remote access. There are no versioned releases yet; fixes land on `main`.

## Reporting a vulnerability

Use [GitHub private vulnerability reporting](https://github.com/justinsoderstrom/recipe-extractor/security/advisories/new).
Include affected versions/commits, reproduction steps, and the expected impact.
Do not put credentials or private user data in public issues or pull requests.

## Configuration and dependencies

Local startup and checks require no credentials. Keep secrets out of source,
commits, screenshots, and logs. Server secrets (from milestone 2: the Microsoft Foundry
key; later an ntfy token) come from .NET user-secrets locally and from the ignored
`.env` file on a server. Browser environment variables, including `VITE_*`, are bundled
public configuration and must not contain tokens or client secrets.

Commit lockfiles and review dependency updates. CI checks and CodeQL do not prove
the absence of vulnerabilities. See [development notes](docs/development.md#dependencies-and-advisories)
for the initialization-time developer-tool advisory and audit commands. Link
validation and the handling of untrusted content are described in the
[architecture overview](docs/architecture.md#security-notes).
