# BestClient data SDK v1

The client accepts two kinds of JSON. Both are opt-in. Neither format loads executable code, sends player credentials or grants access to the Roblox game process. This is a BestClient format, independent of Roblox.

## Local extensions

Save [expedition.json](expedition.json) and open **Beyond → Connect → Import JSON**. Review the name and target before enabling it. Set `place` to a numeric place ID in quotes, or `*` to display the panel across games. The extension appears under Connect while the selected game matches. Use Disable to hide it and Remove to remove its definition. Saved values and reminders already started can survive removal. Avoid reusing a name for an unrelated panel.

* Use version 1 and a name of 1–60 characters. Use unique names for independent panels.
* Each tool occupies one line of the tools string. Separate the type, label and optional integer with vertical bars. Supported types are `check`, `note`, `count` and `timer`. Counts take an optional goal. Timers use 1–86400 seconds. The client can display up to 24 combined quest and tool rows. Use up to 16 tool rows with labels up to 56 characters. Tool state is tied to row order.
* Quest and event arrays allow up to 20 strings of at most 150 characters each. Use a single line per string. News is plain text up to 2,000 characters. Files must be under 16,000 bytes.

## Developer channels

Serve a public UTF-8 JSON response like [123.json](123.json) from `https://your-domain.example/bestclient/v1/123.json`. Replace 123 in both the URL and the file with the same place ID. Use HTTPS with a public certificate, no redirects and no cookies. Do not include tools. Keep each event in YYYY-MM-DD format followed by its description.

Players open Beyond → Channels, select the place, enter your origin and press Fetch. The client shows the originating host for consent, checks the place ID, and stores the last accepted response. Players can save events to their calendar and mark quests locally. Fetch again to refresh. Forget removes the provider and cached response. No player-specific progress is uploaded. An HTTPS origin identifies the host. It cannot prove the host owns a game. Players should independently confirm which domain the creator uses.

The client does not poll developer sites in the background. Private data, purchases, login forms, API keys and in-game rewards are outside this format.
