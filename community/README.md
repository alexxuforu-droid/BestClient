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

## Remote access and moderation

Keep the service on loopback. For remote members use a trusted HTTPS reverse proxy with an access list, request limits, timeouts, redacted headers, and no caching. Forward only POST /v1/space. Enter the HTTPS origin without a path. Avoid anonymous or public deployment. The small Python HTTP server is intended for private use. Operate the service only if you can moderate the group.

Members submit posts for moderator approval. Administrators publish directly. Reports remain private to the author and administrators. Readers can browse. Activity, reviews, tournament results and contributions are self-reported. Workshop imports require confirmation and use built-in data formats. Review the content first because installation can replace existing entries.

The default SQLite file is spaces.sqlite3 in the working directory. Set BESTCLIENT_DB for another location and protect that file and its backups. The database holds hashed tokens, member names and posts in plaintext, including removed posts. The UI shows the last 200 visible entries and up to 100 members. Old entries can fall outside totals. Monitor database size and arrange retention and deletion with your group. This service is separate from the desktop installer.
