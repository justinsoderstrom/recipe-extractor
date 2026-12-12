# Roadmap

Each milestone ships as its own pull request with tests and updated docs.

1. **Foundation — done.** Modular monolith API, SQLite-backed background jobs,
   mobile-first React UI, Docker Compose for the NAS, docs and ADRs. Pipeline steps are
   placeholders that fail with a clear "not implemented yet" message.
2. **YouTube pipeline.** yt-dlp + ffmpeg in the container download the Short and its
   caption (Ingestion). Audio is transcribed and the recipe extracted on Microsoft
   Foundry (Processing), with structured output and no invented recipes. A PDF is
   rendered and written to a mounted NAS share (Recipes). Adds the Foundry and output
   folder settings.
3. **Notifications and on-screen text.** ntfy push notifications with a link to the
   PDF (Notifications). Video frames sent to a vision model for recipes shown only as
   on-screen text.
4. **More sources and remote access.** Facebook links, Tailscale for use away from
   home (including HTTPS, which also enables the clipboard Paste button and a PWA share
   target).

Later ideas, not commitments: a locally hosted model behind the same `IRecipeExtractor`
contract, a recipe library view, retry/cancel buttons, publishing a prebuilt image to
GitHub Container Registry.
