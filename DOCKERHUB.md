# SynapseAdmin.NET

A modern .NET 10 Blazor Server web application for administering Synapse and compatible homeservers (such as Tuwunel) via the Synapse Admin API.

- **Demo:** [the app's pages with sample data](https://benjamin-aicheler.github.io/SynapseAdmin.NET/), without a login; actions are disabled
- **Source code, issues and full documentation:** [github.com/benjamin-aicheler/SynapseAdmin.NET](https://github.com/benjamin-aicheler/SynapseAdmin.NET)
- **License:** [GNU AGPL v3](https://github.com/benjamin-aicheler/SynapseAdmin.NET/blob/main/LICENSE)
- **Platforms:** `linux/amd64`, `linux/arm64`
- **Signed:** every image is signed with [cosign](https://github.com/sigstore/cosign) (see [Verifying the Image Signature](#verifying-the-image-signature))

> **Note:** This project is developed with AI coding agents.

## Tags

| Tag | Content |
|---|---|
| `latest` | The latest stable release |
| `1.17.1`, … | A specific release or pre-release |
| `1.17`, … | The latest stable patch release of a minor version |
| `main` | The latest build of the `main` branch |

## Supported Versions

| SynapseAdmin.NET | Synapse | Tuwunel |
|---|---|---|
| 1.17.0 and later | 1.145.0 or later | 1.8.2 or later |

What works on Tuwunel, and what happens on an older homeserver release: [Homeserver Compatibility](#homeserver-compatibility).

> **Note:** Tuwunel support has not been tested against a running Tuwunel server. It is based on Tuwunel's documentation and source code only.

## Features

SynapseAdmin.NET provides a comprehensive suite of tools to manage your Matrix homeserver right from your browser. Current capabilities include:

- **Flexible Login:** Sign in using either standard Matrix credentials (Username/Password) or an existing Access Token.
- **Dashboard:** At-a-glance overview of your server's status and metrics, including server brand (Synapse or compatible servers like Tuwunel) and version, room storage usage, and user media consumption. Features integrated quick-links to detailed user and room management views.
- **User Management:** Search, view, create, deactivate, and manage properties of server users, including locking, suspension, shadow-bans, server admin rights, password resets, reactivation, display name and avatar removal, account validity renewal, shadow login tokens, experimental feature flags, devices (rename, sign out one or several) and recent connections, room memberships and joining the user to a room (by room ID or alias, typed or picked from rooms the user left, and through servers you name when your server has left the room), uploaded media (paginated, with total upload count and size, and deleting all of a user's media), redacting a user's events in their rooms or in selected rooms, and extended metadata like Appservice IDs and Consent status.
- **Media Management:** Directly download or preview user-uploaded media (images, video, audio) with native browser streaming support, including seeking in video/audio and resumable downloads when the homeserver supports HTTP range requests. Includes capabilities to quarantine/unquarantine media, toggle quarantine protection for individual files, and perform advanced bulk maintenance operations (remote cache purging and local media cleanup by age/size).
- **Room Management:** Search server rooms, filter them for public rooms (published in the room directory) and empty rooms, and inspect their details (including room avatars, message history with jumping to a date, state events, member lists, Room Type/Spaces identification, and a space's child rooms), block or delete rooms (following the background deletion on the room page), make yourself or another user room admin (through a local member of the room who still holds that power) and join a local user to a room (also through servers you name, when your server has left it), purge room message history (up to an event ID or timestamp, with live progress on the room page), audit room media with download/preview support, and browse an interactive room gallery view with infinite scrolling.
- **Public Room Directory & Aliases:** Browse and search the public room directory, publish or unpublish rooms, and add or remove local room aliases.
- **Event Reports:** Review and dismiss reported events/messages from users, filter them by room, reporter or reported user, and open a report's details with the reported event's JSON.
- **Event Forensics:** Inspect raw, unredacted JSON event payloads by Event ID for moderation, auditing, and debugging without requiring room membership, with the events before and after it in its room.
- **Registration Tokens:** Generate and manage tokens to restrict server registration.
- **Federation Destinations:** Search, check federation status, and manage destination queues.
- **Server Notices:** Broadcast important notices directly to users from the server.
- **Background Updates:** Monitor and manage database background updates. Pause, resume, or manually trigger maintenance jobs (e.g., room statistics recalculation or user directory regeneration).
- **Multi-Language Support:** Fully localized interface with support for English, German, and French.
- **Multiple Themes:** Support for various themes (Matrix, Nord, Cyberpunk, etc.) with persistent user preferences.

## Homeserver Compatibility

SynapseAdmin.NET follows the [Synapse Admin API](https://element-hq.github.io/synapse/latest/usage/administration/admin_api/) and describes every operation the way Synapse runs it, whichever homeserver you manage. On a compatible homeserver such as Tuwunel, the app corrects known differences so that the result matches Synapse's. If it can't, it doesn't run the operation with different results: it shows "This operation is not supported by this homeserver." instead, and the page itself looks the same as on Synapse. On Tuwunel this currently applies to:

- operations Tuwunel doesn't offer: media quarantine and protection, shadow-banning users, event reports, account validity, per-user experimental features, background updates, and room sizes on the dashboard;
- deleting a room, because Tuwunel purges a room even when it couldn't remove all local users and doesn't report every failed step;
- making a user room admin, because Tuwunel doesn't send the invite Synapse sends for an invite-only room listed in the public room directory. Joining a local user to a room works as on Synapse: the app sends Synapse's invite first;
- bulk local media deletion, because Tuwunel selects media by when the file was last modified (about the upload) instead of last access, and the remote media cache purge, because it selects by download time instead of last access;
- creating or editing a registration token so that it is invalid at once (0 uses allowed, no more uses than it already had, or an expiry in the past), because Tuwunel deletes an invalid token where Synapse keeps it. For the same reason, a token whose uses run out or whose expiry passes later disappears from the list on Tuwunel;
- resetting your own password, because Tuwunel also signs out the session that sends the reset, and resetting the password of a deactivated account, because Tuwunel's reset reactivates it. Resetting another active user's password works as on Synapse;
- redacting a user's events, because Tuwunel picks the events to search in timeline order instead of by when the server received them, and redacts through a different permission check, so the same request can redact other events than on Synapse;
- sorting the user list by anything but user ID, because Tuwunel always sorts by user ID. Tuwunel doesn't store when an account was created, so the creation date shows as "Unknown".

Homeserver releases older than the [supported versions](#supported-versions) lack endpoints the app uses (Synapse before 1.145.0, for example, has no list of a user's room memberships, and Synapse before 1.135.0 would ignore "redact as admin"), so the app treats them as homeservers without the Synapse Admin API. If the homeserver doesn't report a version the app can read, the admin features stay available. On a homeserver without the Synapse Admin API, the admin features are not available.

> **Note:** A Synapse that delegates authentication to the [Matrix Authentication Service](https://element-hq.github.io/matrix-authentication-service/) (MAS) is not supported for now. The app doesn't detect MAS or adapt to it, so many features fail there: for example, a password login through MAS gives no admin rights, and the user list doesn't load. Details: [Synapse with Matrix Authentication Service](https://github.com/benjamin-aicheler/SynapseAdmin.NET/blob/main/docs/reference/homeserver-behavior.md#synapse-with-matrix-authentication-service).

## Security

SynapseAdmin.NET uses **AES-256-GCM** (via PBKDF2-SHA256) to encrypt the ASP.NET Core Data Protection keys stored on disk (`./keys`), which protect your browser-stored session tokens (`ProtectedLocalStorage`) and authentication cookies (`.AspNetCore.Cookies`).

> **Important:** **Always** set a secure, unique `DP_PASSPHRASE` environment variable in production. If this value is changed, all existing sessions will be invalidated, but your persisted key files cannot be decrypted without the matching passphrase.

### Verifying the Image Signature

Every published image is signed with [cosign](https://github.com/sigstore/cosign) (keyless, through the identity of the GitHub Actions workflow that builds it), and the signature is recorded in Sigstore's public transparency log. To check that an image was built by the project's workflow, run cosign v3 or later (cosign v2 reports `no signatures found`):

```bash
cosign verify docker.io/benjaminaicheler/synapseadmin.net:latest \
  --certificate-identity-regexp '^https://github\.com/benjamin-aicheler/SynapseAdmin\.NET/\.github/workflows/docker-image\.yml@refs/(heads/main|tags/v.+)$' \
  --certificate-oidc-issuer https://token.actions.githubusercontent.com
```

Replace `latest` with the tag you deploy, such as `1.17.1`.

## Running the Container

> **Important: Container Security & Permissions**
>
> The container runs under a non-root user context (`app`, UID `1654`) for safety.
>
> - **If using Docker Named Volumes:** Permissions are set automatically.
> - **If using local Bind Mounts** (as in the examples below), the host directories **must be writable** by UID `1654`. Run the following command on your host *before* starting the container:
>
>   ```bash
>   mkdir -p logs keys
>   sudo chown -R 1654:1654 logs keys
>   ```

### Using Docker Compose (Recommended)

Save the following as `docker-compose.yml`. **Important:** Change the `DP_PASSPHRASE` value to a secure, random string to encrypt the Data Protection keys on disk (`./keys`).

```yaml
services:
  synapseadmin:
    image: benjaminaicheler/synapseadmin.net:latest
    container_name: synapseadmin
    ports:
      # NOTE: Bind to 127.0.0.1 so external clients cannot bypass your reverse proxy.
      # Authentication cookies enforce Secure-only (CookieSecurePolicy.Always).
      # Direct HTTP access works on http://localhost:8080, while remote/LAN access requires
      # a TLS-terminating reverse proxy forwarding X-Forwarded-Proto: https.
      - "127.0.0.1:8080:8080"
    environment:
      - ASPNETCORE_ENVIRONMENT=Production
      - ASPNETCORE_HTTP_PORTS=8080
      # Optional: Comma-separated list of trusted reverse proxy IPs or CIDRs (defaults to loopback + private networks).
      # - TRUSTED_PROXIES=172.18.0.2,10.0.0.0/8
      # Optional: Restrict login to these homeservers and permit internal/plain-HTTP targets.
      # Required for a homeserver reached over http:// or on a private address (e.g. a Synapse container).
      # - HOMESERVER_ALLOWLIST=http://synapse:8008,matrix.example.com
      # IMPORTANT: Change this to a secure, unique passphrase in production!
      # It is used for encrypting the persisted Data Protection keys on disk (/app/keys).
      - DP_PASSPHRASE=your-secure-passphrase-here
    volumes:
      - ./logs:/app/logs
      - ./keys:/app/keys
    restart: unless-stopped
```

Then start it:

```bash
docker compose up -d
```

This will:

- Pull the image (`:latest` tracks stable releases; use `:main` or a specific release tag for pre-releases or `main` builds).
- Map port `8080` on `127.0.0.1` for the web interface.
- Persist application logs to a `./logs` directory on your host.
- Persist Data Protection encryption keys to a `./keys` directory on your host (keeps sessions valid across restarts).
- **Encrypt** the persisted keys using `DP_PASSPHRASE`.

### Using Docker CLI

Alternatively, you can run the container directly. Make sure to provide a secure passphrase, and that the host directories are writable by UID `1654` (see above):

```bash
docker run -d \
  -p 127.0.0.1:8080:8080 \
  -e DP_PASSPHRASE="your-secure-passphrase-here" \
  -v ./logs:/app/logs \
  -v ./keys:/app/keys \
  --name synapseadmin \
  benjaminaicheler/synapseadmin.net:latest
```

*(Replace `:latest` with `:main` to run the latest `main` branch build.)*

### Migrating from Older Versions (Root to Non-Root, v1.5.x and earlier)

If you are upgrading from an older version of SynapseAdmin.NET that ran as `root`, existing files in your persistent storage will be owned by `root`. Since the container now runs as the non-root `app` user (UID `1654`), you will need to update the ownership of your existing files so the container can access them:

- **If you are using Bind Mounts:** Run the following command on your host, in the directory that holds `logs` and `keys`:

  ```bash
  sudo chown -R 1654:1654 logs keys
  ```

- **If you are using Docker Named Volumes:** Run the following one-off containers to fix file ownership inside your volumes (replace `synapseadmin_keys` and `synapseadmin_logs` with your actual volume names if different):

  ```bash
  docker run --rm -v synapseadmin_keys:/keys -u root alpine chown -R 1654:1654 /keys
  docker run --rm -v synapseadmin_logs:/logs -u root alpine chown -R 1654:1654 /logs
  ```

## Reverse Proxy Configuration (Required for Non-Localhost Access)

> **Important: HTTPS Requirement for Authentication Cookies & Media Endpoints**
>
> SynapseAdmin.NET enforces `CookieSecurePolicy.Always` on its authentication cookie to protect Matrix session credentials.
>
> - **Local access (`http://localhost:8080`):** Works out of the box because browsers treat `localhost` as a secure context and accept `Secure` cookies over loopback HTTP.
> - **Remote or LAN access (e.g., `https://admin.example.com` or internal IPs):** **Requires** a TLS-terminating reverse proxy (such as Nginx, Caddy, Traefik, or Cloudflare) in front of the container. Over plain non-localhost HTTP, browsers reject the `Secure` authentication cookie, which prevents `/Media/Avatar`, `/Media/Preview`, and `/Media/Download` from authenticating.

When running behind a reverse proxy with SSL/TLS termination, the application respects `X-Forwarded-For` and `X-Forwarded-Proto` headers from trusted proxies.

- **Network Isolation:** Always ensure the container port (`8080`) is only reachable through your reverse proxy (e.g., bound to `127.0.0.1:8080:8080` on the host, or attached to an internal Docker network shared only with the proxy).
- **Trusted Proxies (`TRUSTED_PROXIES`):** By default, `X-Forwarded-*` headers are only trusted from loopback and private network ranges (`127.0.0.0/8`, `10.0.0.0/8`, `172.16.0.0/12`, `192.168.0.0/16`, `::1`, `fc00::/7`). To restrict trust to specific proxy IP addresses or CIDR subnets, set the `TRUSTED_PROXIES` environment variable (e.g., `TRUSTED_PROXIES=172.18.0.2,10.0.1.0/24`).
- **Client IP & Login Throttling:** Login attempts are rate-limited per client IP (5 per minute, plus a cross-IP `(homeserver, username)` limit for password logins; `/Auth/SignIn` has a separate 10/min IP limit). This only works if the real client IP reaches the app. If your proxy is not trusted (see `TRUSTED_PROXIES`), every user appears with the proxy's IP and shares one limit, so five failed logins from anyone briefly block everyone. If the app cannot determine a client IP at all (e.g. a proxy connected over a Unix socket), all users share one fallback limit, and the warning `Could not determine the client IP …` is logged.
- **Media Caching & Range Requests:** `/Media/*` responses are sent with `Cache-Control: private, no-cache` and an `ETag`, so browsers revalidate on every use and a deleted or quarantined file stops being served immediately. Do not cache these paths in the proxy or a CDN, and do not override their `Cache-Control`. Pass the `Range`, `If-Range` and `If-None-Match` request headers through unchanged (Nginx does this by default), so that seeking, resumed downloads and `304 Not Modified` responses keep working.
- **Homeserver Destinations (`HOMESERVER_ALLOWLIST`):** Discovery and login only contact homeservers over HTTPS, and refuse loopback, link-local, private (RFC 1918), CGNAT and IPv6 ULA addresses. These checks also apply to `.well-known` delegation, redirects and the IP addresses that DNS names resolve to. Set `HOMESERVER_ALLOWLIST` (comma or semicolon separated) to restrict the login form to specific homeservers and to permit internal targets:
  - `matrix.example.com` or `matrix.example.com:8448` allows that host over HTTPS.
  - `http://synapse:8008` allows that host and port over plain HTTP, including private addresses. Use this for a Synapse container on the same Docker network.
  - `10.0.0.0/8` or `10.0.0.5` exempts those addresses from the internal-address rule (HTTPS only).
  - `10.0.0.5:8448` or `[fd00::1]:8448` allows that address on that port only, over HTTPS.

  When the list is non-empty, any homeserver not on it is refused before any request is sent. Delegated public hosts (e.g. `matrix.org` → `matrix-client.matrix.org`) do not need their own entry. Invalid entries are logged and ignored. If the variable is set but contains no valid entry, **all** homeservers are refused (fail closed). The effective policy is logged at startup.

> **Warning: Breaking change:** Logging in to a homeserver over plain `http://` or on an internal address (e.g. `http://synapse:8008`, `https://192.168.1.10`) now requires a matching `HOMESERVER_ALLOWLIST` entry.

Ensure your proxy is configured to pass these headers. For example, in **Nginx**:

```nginx
proxy_set_header X-Forwarded-For $proxy_add_x_forwarded_for;
proxy_set_header X-Forwarded-Proto $scheme;
```

## Running Several Replicas

SynapseAdmin.NET uses Blazor Interactive Server (SignalR circuits) and process-local memory caches. If you run multiple container replicas behind a load balancer:

- **Sticky Sessions (Session Affinity):** Configure your reverse proxy or load balancer for sticky sessions so each client's Blazor circuit, `/Auth/SignIn` cookie handoff, and per-IP rate-limiting buckets stay pinned to the same replica.
- **Shared Data Protection Keys:** Mount a shared volume for `/app/keys` with the same `DP_PASSPHRASE` across all replicas so authentication cookies, antiforgery tokens (used by the `/Auth/SignIn` cookie handoff) and encrypted session data can be decrypted by any instance.
- **Room Operation Status:** A running history purge is tracked by the replica that started it, so a room page opened on another replica, or after a restart, shows no purge banner. Room deletions are looked up from the homeserver and show on every replica.

## License

This program is free software: you can redistribute it and/or modify it under the terms of the **GNU Affero General Public License** as published by the Free Software Foundation, either version 3 of the License, or (at your option) any later version. See the [LICENSE](https://github.com/benjamin-aicheler/SynapseAdmin.NET/blob/main/LICENSE) for details.

This project incorporates LibMatrix and ArcaneLibs (AGPL-3.0), MudBlazor (MIT) and Serilog (Apache-2.0). The image contains the license at `/app/LICENSE` and every third-party component's copyright notice and license text at `/app/THIRD-PARTY-NOTICES.md` (also [on GitHub](https://github.com/benjamin-aicheler/SynapseAdmin.NET/blob/main/THIRD-PARTY-NOTICES.md)). The complete source of each image, including the exact LibMatrix and ArcaneLibs commits it was built from, is in the [GitHub repository](https://github.com/benjamin-aicheler/SynapseAdmin.NET); the image's `org.opencontainers.image.revision` label names the commit.

If you modify this program, your modified version must prominently offer all users interacting with it remotely through a computer network an opportunity to receive the Corresponding Source of your version from a network server at no charge.
