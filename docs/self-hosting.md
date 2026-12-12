# Self-hosting

Written for a UGREEN DXP2800 running UGOS Pro, but any Linux machine with Docker and
Docker Compose works the same way.

## What it uses

| Resource | Amount |
| --- | --- |
| Memory | ~50 MB idle, capped at 512 MB by `compose.yaml` |
| Disk | ~420 MB image; the database is a few KB per job |
| Network | Port 8080 on your LAN. Outbound HTTPS to YouTube and Azure (later milestones) |
| Accounts | None today. An Azure subscription with Microsoft Foundry from milestone 2 |

## Steps

1. **Install Docker.** On UGOS, install the **Docker** app from the App Center.
2. **Enable SSH** (UGOS: Control Panel → Terminal) and connect: `ssh <user>@<nas-ip>`.
3. **Get the code** into a folder on your storage volume, for example:

   ```sh
   cd /volume1/docker
   git clone https://github.com/justinsoderstrom/recipe-extractor.git
   cd recipe-extractor
   ```

   No `git` on the NAS? Download the ZIP from GitHub and unpack it there instead.

4. **Configure.** `cp .env.example .env`, then edit `.env`:
   - `PUID` / `PGID`: run `id` and use your `uid` / `gid`, so files the app writes
     belong to you.
   - `TZ`: your time zone, for example `America/Chicago`.
5. **Start it:**

   ```sh
   docker compose up -d --build
   ```

   The first build downloads the .NET and Node build images, so it takes a few minutes.
   Building also works from the UGOS Docker app's **Project** view by pointing it at
   this folder's `compose.yaml`.

6. **Open it** on your phone: `http://<nas-ip>:8080`. Add it to your home screen for
   an app-like icon.

## Updating

```sh
git pull
docker compose up -d --build
```

Database changes are applied automatically when the app starts.

## Backups

Everything that matters is in `DATA_DIR` (default `./data`): back up
`recipe-extractor.db`. Recipe PDFs (from milestone 2) live in the NAS share you mount.

## Troubleshooting

- **`unable to open database file`:** the container user can't write `DATA_DIR`. Check
  `PUID`/`PGID`, or `sudo chown -R <uid>:<gid> ./data`.
- **400 "Invalid Hostname":** `AllowedHosts` must be `*` (set in `compose.yaml`).
- **Logs:** `docker compose logs -f recipe-extractor`.
- **No Paste button on the phone:** browsers only allow clipboard reads over HTTPS.
  Long-press the field and paste instead. HTTPS comes with Tailscale in milestone 4.

## Don't expose it to the internet

There is no sign-in. Don't port-forward 8080 on your router. For access away from home,
use a private network such as Tailscale.
