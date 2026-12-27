# Private Spaces

Spaces is optional. BestClient ships without a community server address. The Python 3 service here is for a small, trusted, moderated group. It provides text posts and Workshop data. It does not authenticate Roblox identities. Never send Roblox credentials, cookies or private server links.

## Start a local Space

In this directory run these commands under a dedicated, unprivileged user with a writable data directory. Each issue command prints a personal bearer token once. Keep each token private and deliver it to just its intended user. Use a distinct member name for every participant.

```sh
python server.py issue --room team --member host --role admin
python server.py issue --room team --member sam --role member
python server.py issue --room team --member observer --role reader
python server.py serve
```

Open Spaces, enter `http://127.0.0.1:8790` and your personal invite, then connect. Select Refresh for changes. The app drops the invite when you disconnect, change profiles or close BestClient. To revoke access run `python server.py revoke --room team --member sam`. Issuing another invite for the same room and member replaces the old token. Reusing the member name also gives control of that author's old posts.

## Eclipse permissions and Pocket

Keep the service and mobile.html together. Use a private HTTPS endpoint on phones. Pocket is available at the same origin under /mobile and uses your personal Space token. It reads the shared feed and lets you change a previously pushed snapshot. Changing the destination clears the remote server and frame. Pull it manually on your PC. Pocket plays local clips in the browser. Disconnect and close the tab on a shared device.

All Eclipse permissions start off. Open People to opt in. For messages and invites, the operator must first establish that both participants are eligible adults and assign each an adult or admin role. Use the issue command above with --role adult for an eligible member. The software does not verify age. Use member or reader otherwise. Reserve admin privileges for trusted adult moderators.

Moderators can read and must approve messages and invitations before delivery. This messaging system has no end-to-end encryption. Turning off message or invite access blocks future delivery and hides incoming items from non-admin recipients while disabled. Existing submissions can remain in the database, in sender history and in moderator views. Disabling content or presence marks associated Eclipse posts removed. Other clients can retain earlier views until refresh. Deleting a post is not secure erasure of the database or backups.

Creator reports are opt-in. The moderator reviews named submissions. Aggregate counts require five distinct approved contributors per game and response. These small-group counts are not anonymous. Do not collect sensitive information.

## Transfers in 10.5

Use the same personal invite on your own devices. Connect → Push replaces the single snapshot associated with your token. Pull downloads it for review before merging local settings and collection entries. Erase remote deletes it. Reissuing or revoking the invite deletes the corresponding snapshot. These are private per token even within the same room. The operator can read snapshots in SQLite. Protect the database and backups. Never share an invite with another person.

Snapshot requests are limited to 600,000 bytes including the envelope and 480,000 bytes of encoded payload. Individual post limits still apply. The snapshot can include place and instance IDs, an objective and one optional image. Do not include private material. The gateway has no transfer history or conflict resolution. Export a file backup first.

## Remote access and moderation

Keep the service on loopback. For remote members use a trusted HTTPS reverse proxy with an access list, request limits, timeouts, redacted headers, and no caching. Forward only POST /v1/space. Enter the HTTPS origin without a path. Avoid anonymous or public deployment. The small Python HTTP server is intended for private use. Operate the service only if you can moderate the group.

Members submit posts for moderator approval. Administrators publish directly. Reports remain private to the author and administrators. Readers can browse. Activity, reviews, tournament results and contributions are self-reported. Workshop imports require confirmation and use built-in data formats. Review the content first because installation can replace existing entries.

The default SQLite file is spaces.sqlite3 in the working directory. Set BESTCLIENT_DB for another location and protect that file and its backups. The database holds hashed tokens, member names and posts in plaintext, including removed posts. The UI shows the last 200 visible entries and up to 100 members. Old entries can fall outside totals. Monitor database size and arrange retention and deletion with your group. This service is separate from the desktop installer.
