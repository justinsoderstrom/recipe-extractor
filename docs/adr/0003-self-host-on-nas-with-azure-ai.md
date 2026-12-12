# 0003. Self-host on a home NAS; use Azure only for AI

- **Status:** Accepted
- **Date:** 2026-12-12
- **Replaces:** the earlier direction (Azure hosting, Microsoft sign-in, OneDrive
  delivery) described in the initial architecture notes.

## Context

The app is for one family, used on demand. Recipes should end up as PDFs on the
family's UGREEN DXP2800 NAS (Intel N100, 8 GB RAM, Docker). Running large speech or
language models on that NAS isn't realistic. Costs should stay near zero when idle.
The project is open source, so others should be able to self-host it.

## Decision

- Host the app on the NAS in Docker, reachable on the home network.
- Do deterministic work locally: link validation, video download (yt-dlp), PDF rendering,
  file storage, the job queue.
- Send inference (speech-to-text, recipe extraction, vision) to **Microsoft Foundry**
  on Azure, pay-per-call, behind the `IRecipeExtractor` contract.
- Save PDFs to a NAS shared folder that the family opens with the UGOS app.
- No sign-in for now; trust the LAN. Remote access later through Tailscale.

## Consequences

- Idle cost is zero (no always-on cloud compute); each video costs a few cents of AI.
- Needs internet for AI; no recipe extraction when Azure is unreachable.
- Video audio/frames leave the home network for processing.
- A local model can replace Foundry later by implementing the same contract.
- Security relies on network trust; the app must not be port-forwarded.

## Alternatives considered

- **Everything on Azure (App Service/Container Apps + OneDrive).** More moving parts
  (identity, Graph consent, hosting cost) for a family tool; PDFs end up off the NAS.
- **Everything local (Whisper + local LLM).** Too slow and memory-hungry on an N100
  with 8 GB shared RAM today. Kept as a future option.
