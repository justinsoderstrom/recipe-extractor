# 0005. Send push notifications with ntfy

- **Status:** Accepted (implementation planned for milestone 3)
- **Date:** 2026-12-12

## Context

Jobs finish minutes after submission, so people should be told when a recipe is ready,
with a tap-through link to the PDF. It must be free, work on iOS and Android, and need
no app-store developer account.

## Decision

Use [ntfy](https://ntfy.sh): the server does an HTTP POST to `https://<ntfy-server>/<topic>`
with a title, message and `Click` URL. Family members install the ntfy app and subscribe
to the topic. Start with the public ntfy.sh server and a long random topic name; switch
to a self-hosted ntfy container on the NAS if wanted. Behind the `INotifier` contract.

## Consequences

- Free, a few lines of code, no Firebase/APNs setup.
- On public ntfy.sh, anyone who guesses the topic can read it: use an unguessable topic
  (or access tokens / self-hosting). Notifications contain only titles and links.
- Until milestone 3, `LoggingNotifier` writes notifications to the log.

## Alternatives considered

- **Web Push from the PWA.** Needs HTTPS and a service worker; iOS requires the app to
  be installed to the home screen. Good later option once Tailscale HTTPS exists.
- **Pushover / Telegram bot.** Work well, but Pushover is paid per platform and Telegram
  requires everyone to use Telegram.
- **Email.** Not push, easy to miss.
