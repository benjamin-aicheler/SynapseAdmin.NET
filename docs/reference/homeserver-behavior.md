# Homeserver Behavior Notes

What Synapse and Tuwunel actually do for the endpoints the app calls, as found in their source code and documentation, beyond what the [Synapse Admin API reference](./synapse-admin-api-v1.167.0.md) and [Tuwunel's status page](./tuwunel-admin-api-v2.0.0.md) say. Each section names the releases it was checked against.

This is background research. What the app does as a result is in [SPEC.md](../SPEC.md): the acceptance criteria (§7) and the edge cases (§10), which link to the section here. When you check an endpoint against a new Synapse or Tuwunel release, update its section here and the SPEC.md entry if the app's behavior changes.

## Server versions

### Synapse versions (#612)

Checked against Synapse's source (the first release tag that serves each endpoint or parameter the gateways send). The app requires Synapse >= 1.145.0 for the admin pages; an older Synapse is treated like a Matrix server without the admin API (SPEC.md AC-29). The newest requirements: `GET /_synapse/admin/v1/users/{userId}/memberships` (1.145.0, the user page's rooms and the join dialog's picks), `GET /_synapse/admin/v1/media/{serverName}/{mediaId}` and `GET /_synapse/admin/v1/fetch_event/{eventId}` (1.140.0, media metadata and event forensics), `use_admin` on the user redaction (1.135.0; an older Synapse ignores it and would send the redactions as the user, not as the admin the dialog confirmed), `type` on `GET /_synapse/admin/v1/rooms/{roomId}/state` (1.123.0), the user redaction and its status (1.116.0), suspension (1.110.0) and `GET /_synapse/admin/v3/users` (1.103.0, the user list and the dashboard). Everything else the app calls is served by Synapse 1.83.0 or earlier. The check covers only whether an endpoint or parameter exists, not behavior changes between releases. `after_ts` and `before_ts` on the user redaction (1.157) aren't sent (#600), so they don't raise the minimum.

### Synapse with Matrix Authentication Service

The app doesn't support a Synapse that delegates authentication to MAS (SPEC.md §3 Non-Goals) and changes nothing for it. Checked against Synapse v1.167.1 and MAS v1.31.1, not against a running server:

- **Admin rights come from the token, not the account.** With MAS enabled, Synapse treats a request as an admin's only if its token carries the `urn:synapse:admin:*` scope (`synapse/api/auth/mas.py`); the account's `admin` flag in Synapse plays no part. MAS adds that scope to a compatibility session only if the session is marked as admin, and its compatibility login (`m.login.password` and `m.login.token`) never marks one (`crates/handlers/src/compat/login.rs`). A password login from the app therefore gets a token without admin rights, and every admin request answers `403 M_FORBIDDEN`. Tokens with admin rights come from `mas-cli manage issue-compatibility-token --yes-i-want-to-grant-synapse-admin-privileges`, from MAS personal sessions with that scope, or from `syn2mas` migrating an admin's access tokens. `/_synapse/admin/v1/server_version` needs no login, so the app's probe accepts a token without admin rights as admin-capable.
- **Endpoints Synapse doesn't register** (`synapse/rest/admin/__init__.py`): the login as a user (`/v1/users/{userId}/login`), the admin flag (`/v1/users/{userId}/admin`), registration tokens, `reset_password`, shared-secret registration and account validity renewal.
- **Endpoints that refuse:** the user list (`/v2` and `/v3/users`) answers `400 M_INVALID_PARAM` unless the request sends `guests=false`, which the app doesn't send, so the user list and the dashboard's user count fail. `PUT /_synapse/admin/v2/users/{userId}` refuses to create a user (`403`, since Synapse #20241) and refuses a password (`403`, "Password change disabled", because MAS requires password login in Synapse to be off). Synapse applies an edit's fields in order (display name, third-party IDs, avatar, admin, password, deactivation, lock), so an edit that also sets a password saves the fields before it and then fails.
- **Operations without the effect Synapse documents:** the `admin` flag is stored but grants nothing. Synapse calls its own lock state informational under MAS and doesn't check it when authenticating, so a lock doesn't stop the user. Deactivation runs Synapse's own steps (devices, rooms) without telling MAS, whose account stays active. Deleting a device works: Synapse rejects a token whose device no longer exists, although MAS still lists the session.

## Users

### Deleting all of a user's media (#599)

`DELETE /_synapse/admin/v1/users/{userId}/media` deletes the uploads on one page of the user's media list and returns how many it deleted, without a `next_token`. Unlike the bulk local media deletion (#542), it spares neither protected nor quarantined media, nor media used as an avatar (Synapse v1.165.0 `UserMediaRestServlet`). The app always asks for the first page, because moving the offset would skip media as the list shrinks. A file Synapse can't remove from disk (other than one already missing) stays in the list and isn't counted, and Tuwunel leaves out a deletion that fails; a request that deletes nothing therefore doesn't mean nothing is left, which is why the app reads the list at the end. Tuwunel 1.8.2 and 2.0.0 serve the endpoint with the same parameters and result ("one page per call"). After 100 requests (10,000 uploads), the app stops and reports the number left; running it again continues.

### Redacting a user's events (#600)

What Synapse v1.165.0 does (`RedactUser` in `rest/admin/users.py`, `handlers/admin.py`):

- **Rooms:** an empty `rooms` list becomes the rooms the user is joined to plus the rooms they're banned from. Rooms the user has left aren't included. That covers every room of a deactivated account, because deactivation leaves them; the admin selects them instead.
- **Events:** in each room, Synapse takes the user's newest `limit` events, by the time the server received them, of the types `m.room.message`, `m.room.encrypted` and `m.room.member`. It redacts those that aren't redacted yet, and of the membership events only joins. Reactions, stickers and other state events stay. A `limit` of `0` counts as the default 1000.
- **Sender:** without `use_admin`, Synapse sends each redaction as the user. The Matrix authorization rules reject an event from a sender who isn't joined, so in a room the user has left the redactions fail unless "redact as admin" is on and the admin is joined there with the power level to redact.
- **Failures:** an event that can't be redacted is recorded in `failed_redactions` and doesn't stop the task, which still ends as `complete`. Synapse doesn't report how many events it redacted, so the result names only the failures. While a redaction of the same user is active, Synapse refuses a new one, which shows the operation's usual error.
- **Status:** it exists only by `redact_id`. Synapse's docs keep it for 24 hours after the task ends, or until Synapse restarts. The app keeps the ID in memory, so an app restart or another replica loses it, as for a history purge.

### Redaction on Tuwunel (#600)

Tuwunel 1.8.2 and 2.0.0 serve both endpoints with Synapse's inputs and status names (1.8.1 serves neither). However, they take the `limit` window in reverse timeline order instead of by received time, and they redact through a different permission path. The same request can therefore redact other events than Synapse would. The app refuses the redaction and its status read on Tuwunel with the "not supported by this homeserver" warning and sends nothing. The dialog looks the same as on Synapse.

## Rooms

### Room list filters (#588)

Synapse v1.165.0 filters `public_rooms` by directory visibility (`rooms.is_public`) and `empty_rooms` by `joined_members = 0`, and counts `total` with the same filter. Tuwunel (1.8.2, 2.0.0) filters by directory visibility too, but `empty_rooms` by `joined_local_members == 0`, also before counting and paging. Both select the same rooms: when Synapse's last local user leaves a room, it deletes the room's current state and counts every member as having left, so `joined_members` drops to `0`; while a local user is joined, the room isn't empty on either server. Synapse updates these counts in the background, so a room that was just emptied can take a moment to appear under "Only empty".

### Room deletion on Tuwunel (#559)

Tuwunel 1.8.1 and 2.0.0 serve `DELETE /_synapse/admin/v2/rooms/{roomId}` and both status endpoints with Synapse's status names, but their deletion doesn't keep Synapse's guarantee. Synapse doesn't purge a room while local users are still joined; Tuwunel records the users it couldn't evict and purges anyway, and logs some failed purge steps (such as deleting the events) without reporting them. Its `complete` can therefore report a deletion that Synapse would have reported as failed. Its status also has no `error` text, leaves scheduled deletions out of a room's list, and is kept only in memory (lost on restart, removed after 7 days). The app refuses the deletion and both status reads on Tuwunel with the "not supported by this homeserver" warning and sends nothing. The room page shows no deletion banner there, also for a deletion started in another tool, and Delete and Delete & Block look the same as on Synapse.

### Jump to date (#588)

Synapse v1.165.0 answers `timestamp_to_event` with the closest local event in the given direction, but asks other servers first when that event is next to a gap in its copy of the history, or when it has none, and fetches a closer remote event into its database before it answers. Tuwunel 1.8.2 and 2.0.0 ask other servers only when they find no local event, or for `dir=f` when the event found is at the start of their history, and also fetch the remote event first. Both answer `404` when no event is found. So in a room with gaps in its history, the two can jump to different events for the same time; both then page through the room's local history from there. The context's tokens are the room's messages tokens on both servers, so paging from them works the same way.

### Space children (#588)

Synapse v1.165.0 summarizes only rooms this server is joined to (`is_host_joined`) and skips the others without an entry, caps `limit` at 50, starts the answer with the space's own entry, whose `children_state` names every child with a `via`, and accepts a `next_batch` only with the same room and `max_depth` (else `400`). Tuwunel 1.8.2 and 2.0.0 also cap `limit` at 50, never ask other servers, and leave children they aren't in out; they ignore a token they can't read instead of answering `400`. The page therefore takes the list of children from the space's own entry and the details from the entries it gets.

## Room recovery and joins

### Making a room admin (#587)

What Synapse v1.165.0 does (`MakeRoomAdminRestServlet` in `rest/admin/rooms.py`):

- **Who grants the power:** Synapse picks the local user with the highest power level in the room's `m.room.power_levels` (room creators count too in room versions where creators have unlimited power) who is still joined, and sends the new power levels as that user. Without a power levels event, it uses the room creator if the creator is local. If no such user is joined, or the user lacks the power to change power levels, the request fails (`400`, "No local admin user in room"). Making a room admin therefore can't recover a room after every local user with that power has left or been deactivated (deactivation leaves every room); it helps when such a user is still joined but unavailable.
- **What is granted:** the target gets that user's power level (100 if it is a creator who isn't listed). Synapse doesn't check the target's server, so a user on another server can be made admin.
- **Invite:** after the power level change, Synapse invites the target as that local user, unless the target is joined or invited already or the room's join rule is `public`. The answer (`{}`) doesn't say whether an invite was sent, so the result says it conditionally. The target still has to join; making the signed-in admin room admin doesn't join the admin to the room.

### Joining a local user (#587)

Synapse v1.165.0 (`JoinRoomAliasServlet`) accepts only an existing local user, compares the server name exactly, and, unless the room's join rule is `public` (or the room has no join rule), first invites the user as the requesting admin, then joins the user. The admin must therefore be joined with the power to invite in every room that isn't public, restricted rooms included; the invite stays in the room's history even if the join then fails. Inviting a user who is already joined fails, which is why the dialog refuses a user the page lists as a joined member. Without servers to join through, a room this server has left can't be joined: Synapse then has no server to join through and answers `404`. The join dialogs therefore take servers, and the user page also an alias (#606, see "Joining by alias or through servers").

### Room recovery on Tuwunel (#587, #607)

Tuwunel 1.8.2 and 2.0.0 serve both endpoints, with differences:

- **Make room admin:** checked for 1.8.2, 1.9.4, 2.0.0 and 2.1.0 (`make_room_admin` in `src/service/admin/grant.rs`, #607):
  - **Hangs on the invite before 2.1.0:** Tuwunel 1.8.2 through 2.0.0 hold the room's state lock while they send the invite, and the invite waits for the same lock. When the target needs an invite, the request never returns, and no event can be sent in that room on that server until it restarts. Tuwunel 2.1.0 takes the lock only after the invite.
  - **Directory instead of join rule:** Tuwunel skips the invite for a room that is listed in the public room directory or whose join rule is `public`; Synapse checks only the join rule. In a listed room that isn't publicly joinable (invite-only, knock or restricted), the target would get the power but no invite, and the gateway can't send the invite as the local user Synapse uses. 2.1.0 still does this.
  - **Order of writes:** Tuwunel invites the target before it changes the power levels, Synapse after. When the invite fails, Tuwunel has written nothing, while Synapse has already granted the power.
  - **Granting user:** Tuwunel picks it among all joined local users by their effective level, Synapse among the local users listed in the power levels (and the creators where creators have unlimited power). The granted level differs only if `users_default` is above every joined listed local user's level, if no joined local user is listed, or if the room has no power levels event. Among users tied for the highest level, the two servers may pick different senders for the same level.
  - The app refuses Make room admin on Tuwunel with the "not supported by this homeserver" warning and sends nothing; the dialog looks the same as on Synapse. Offering it where the result matches Synapse's needs a check for Tuwunel 2.1.0 or later (SPEC.md §14) or a 2.1.0 minimum, plus a refusal for listed rooms whose join rule isn't `public` (#607).
- **Join user:** Tuwunel 1.8.2 never invites first, so the join fails in a room that isn't public. Tuwunel 2.0.0 invites first only when the user couldn't join otherwise, so it skips the invite for a restricted room whose allowed room the user is in, and doesn't require the admin to be in the room there. The Tuwunel gateway does what Synapse does before the join: it reads the room's join rule and, unless it is `public` or missing, invites the user as the signed-in admin through the Client-Server API. Tuwunel 2.0.0 then sees the invite and doesn't invite again. The result matches Synapse's, including the requirement that the admin is in the room with the power to invite.

### Joining by alias or through servers (#606)

What Synapse v1.165.0 does (`JoinRoomAliasServlet`, `ResolveRoomIdMixin`, `RoomMemberHandler`):

- **`server_name`:** the reference doesn't document it, but the handler reads every `server_name` query parameter as the servers to join through. Tuwunel 1.8.2 and 2.0.0 read it the same way.
- **Alias:** Synapse resolves it through the room directory (locally, or by asking the alias's server) and joins through the servers the directory returns, with the alias's server first. It replaces any `server_name` with them. Tuwunel does the same (`resolve_alias`). An unknown alias fails with `404`.
- **Rooms this server isn't in:** when the last local user leaves a room, Synapse deletes the room's current state, so it finds no join rule, sends no invite, and joins remotely through the servers. The remote server then decides by the room's rules: a public room admits the user, while an invite-only room refuses the join unless the user is invited. Without servers, the join fails with `404`. Tuwunel 2.0.0 also skips its own invite when this server isn't in the room. Tuwunel keeps a room's state after leaving it, so the gateway checks for a joined local user before reading the join rule; otherwise it would invite where Synapse doesn't, and that invite would fail.

## Events and reports

### Event context (#588)

Synapse v1.165.0 splits `limit` into `floor(limit / 2)` events before and the rest after, returns `events_before` newest first, and answers `404` when the event isn't in the given room, so the page always passes the room the event names. The admin API skips the visibility checks, but redacted events come back pruned, as clients see them; the forensics view of each event (`fetch_event`) shows the stored original. Tuwunel 1.8.2 and 2.0.0 split `limit` the same way, cap it at 100, order `events_before` the same and answer `404` for an event in another room; for a room it doesn't know they answer `403`, which the page shows as an error. When an event isn't stored locally, Tuwunel may fetch it over federation if its configuration allows, which Synapse never does; the page only asks for events it has already fetched.

### Event report details and filters (#588)

In Synapse v1.165.0 (and 1.145.0) the list matches `room_id` and the reporter's `user_id` as substrings and `event_sender_user_id` exactly, combines them with AND, and counts `total` with the same filter, although the reference says `total` reflects only `user_id` and `room_id`. A reported event that was purged has no sender and never matches the reported-user filter. The details read joins the event's stored JSON and the room's state, so it answers `404` for a report whose event was purged or whose room was deleted, while the list still shows it. The stored JSON can hold a redacted event's original content until Synapse prunes it (`redaction_retention_period`, 7 days by default), so the dialog may show content that room members no longer see.
