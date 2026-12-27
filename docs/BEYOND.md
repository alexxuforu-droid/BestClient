# BestClient 10.5 · Beyond

Open **Beyond** from the sidebar or Home. Ctrl+K also searches by page name. Recent is inside Beyond and remains available through search. Each tool works independently. Network features use the official Player, a peer you connect with or a server you explicitly select.

![Beyond workspace in the Windows VM](beyond105.png)

## Your library

1. **Resume.** Beyond shows your last confirmed place and instance, the current workspace objective, tools and the most recent image saved through Lens for that place. Rejoining depends on availability. BestClient cannot restore in-game progress or a private server reservation. Images are manual and the objective is shared across games.
2. **Moving covers.** Right-click a supported game tile to attach your own local MP4. Hover for 420 ms. Only one video plays at a time, muted. Moving away, leaving the page or switching apps stops it. Reduced motion disables previews.
3. **Channels.** Follow a place to collect update radar information, private Space posts labeled with that place ID and an optional developer feed. Open Details or Refresh to update.
4. **Time machine.** Up to ten daily local snapshots per game show title, description excerpt, visits and concurrent players. When available, icons are stored separately with a limit of 96 across the installation. Observations begin when you use this version.
5. **Collections.** Game night → Community collections publishes a named list to your Space. Reusing the same author and title updates the visible version on refresh. Subscribers retain a local copy of their original selection.
6. **PC handoff.** Connect → Save file or Push. On another PC choose Load file or Pull. Review what will change before merging. Resume requests the last confirmed instance using Player's current account. The transfer excludes login credentials, complete server history, private links, active calls and running automation.
7. **Loading game.** Enable Play during manual joins in Beyond. A click-to-catch game can appear during a pending manual join when the client is already focused. It closes as the join resolves. Fast joins may finish before it appears.
8. **Weekly storefront.** Enable the weekly selection in Beyond. Home rotates a spotlight and three picks from current recommendations outside your recent games. This is a local selection.

## Play with friends

9. **Rooms.** Studio has a movable 3D view, changeable backgrounds, interactive seating and local music playback. Publish a room to your Space and visit shared layouts. The people shown represent recent room posts. This version does not synchronize avatar motion or broadcast music.
10. **Watch together.** Game night → Open call launches a direct browser session for consenting adults. Both parties enable the initially muted mic and exchange connection text privately. Select Share window and choose one window. The feed is silent, with a separate push-to-talk track and reactions. Direct networking exposes network addresses and may fail behind some networks. Check your window for sensitive information before sharing. All peers in the call can see the shared feed, including peers added later.
11. **Picture in picture.** On a received stream choose Picture in picture if the browser supports it. End sharing in the browser or close its tab. F7 and closing the desktop client do not terminate a separate browser call.
12. **Regroup.** Members explicitly check in with their public server IDs. Refresh to detect different instances for the same place in the last ten minutes. Regroup transfers the headcount into the seat search. Send invitations yourself. Seat availability can change.
13. **Compatibility.** Enter comma-separated interests, time slots and play styles. The percentage is the share of unique tags two people have in common. No private Roblox schedules are read.
14. **Squad reel.** Creator aligns two local MP4s using their start offsets and desired duration. The shared FFmpeg export engine renders a side-by-side video using the first clip's audio when available. Choose clips you have permission to use.
15. **Game night.** Enter player names and place IDs, set round and break durations and generate rotating teams. Open each round manually. Enter scores to get standings.
16. **Drop in.** Share availability for 30 minutes. This limits visibility in the finder. Posts remain on the server until removed. Moderator approval can delay visibility.

## Lens

17. **Translation.** Select an unobstructed region in Roblox and choose Read screen. Return to Player within eight seconds. Review the Windows OCR output, then send selected text to your own compatible LibreTranslate endpoint after confirmation. The service must accept requests without an API key. No default service is configured.
18. **Captions.** Open supported Windows Live Captions from Lens. This uses the OS caption window and can include audio outside Roblox. Language and translation options depend on the machine. See [Microsoft's caption guide](https://support.microsoft.com/en-us/accessibility/windows/use-live-captions-to-better-understand-audio).
19. **Screenshot search.** Open a local image, correct any OCR errors, name it and index the text. Images can be searched by indexed words, tags and dates. There is no object-recognition model or continuous image scanner.
20. **Game memory.** Search across indexed captures, imported subtitle text, inventory baselines, wiki entries and your objective. All entered terms must match. This is keyword retrieval.
21. **Countdown recognition.** Read a region or paste text containing MM:SS or HH:MM:SS. Start timer creates a local reminder. Quiet hours can suppress it. It is an estimate based on one reading and resets on exit.
22. **Guide reader.** Import text or Markdown and choose Build steps. Lines beginning with # are headings. Other lines become checkboxes, with completion remembered by game, position and matching text.
23. **Inventory scanner.** Import a screenshot or read a region. Use one quantity per line, for example Gold 2500. Check OCR carefully and save a baseline. Duplicate names use their last value.
24. **Progress comparison.** Read the updated list, then compare before replacing the baseline. Missing rows count as zero. Only compare equivalent views.

## Performance

25. **Frame lab.** Import a PresentMon-style CSV. The first header row must contain FrameTime, FrameTime (ms), MsBetweenPresents or MsBetweenDisplayChange in milliseconds. Use simple comma-separated columns. If Application is present only RobloxPlayerBeta.exe is counted. Analysis needs 100 valid intervals and caps at 120,000. The 1% low is 1,000 divided by the mean of the slowest 1% of intervals. A spike exceeds both twice the median and 33.33 ms. The app does not hook the renderer or install a frame collector.
26. **Bottleneck hints.** Start a 15-second sample while playing. Inspect Player CPU and RAM, available memory, compositor delays and GPU engine data where supported. This cannot prove a thermal or hardware bottleneck.
27. **Benchmarks.** Select the same place, use a repeatable route and keep resolution and duration consistent. The last eight imported summaries are shown with your hardware labels.
28. **Benchmark sharing.** Publish an aggregate summary and hardware label to a private Space. The service identifies the author by Space alias. No public anonymous hardware database is provisioned.
29. **Network doctor.** Run eight ICMP probes each to the local IPv4 gateway and Roblox website. The results show mean, maximum, average consecutive change and unanswered probes. Filtering can cause missing replies. This does not measure a specific game server.
30. **Conflicts.** A resource sample identifies the busiest competing CPU process. Inspect it yourself before changing anything. BestClient never terminates it.
31. **Regression alert.** A drop of at least 10% in imported 1% lows triggers a notice for that game. Differing scenes, computers and drivers can affect the result. No automatic attribution to a specific update.
32. **Battery.** See the Windows remaining-time estimate if available, suggestions and a link to power settings. No model predicts future per-game battery draw.

## Personalization and integrations

![Native 3D Studio in the Windows VM](studio105.png)

33. **Navigation studio.** Move sidebar entries up, adjust button radii, change accent and export your layout through Connect. This editor covers the sidebar and selected appearance options.
34. **Desktop widget.** Drag the title to reposition a separate native window. It shows current game, available servers, the last friend snapshot and a timer or upcoming event. It closes with BestClient.
35. **3D profile.** Drag the platform to orbit. Click an empty seat to move, a shelf item for a favorite or the trophy for achievements. The room uses stylized figures with a separate linked profile portrait.
36. **Game atmosphere.** Enable artwork matching. On detected entry the client samples the game's public icon and chooses the nearest of four accent palettes for supported interface elements. It falls back to your existing theme.
37. **Creator mode.** Show a separate slate window, switch to a break card, mark local timestamps and review capture privacy settings. Select the window as a source in your streaming software. This does not control OBS directly.
38. **Extensions.** Import bounded JSON panels into Connect. These support notes, checklists, timers and counters. No code loading or background execution. See the [data SDK](../sdk/README.md).
39. **Developer feed.** Enter a developer's trusted HTTPS origin in Channels and explicitly fetch a place-specific feed. Save events and track public quests locally. This requires a participating developer and does not read player saves.
40. **Cloud snapshot.** Run the [optional private gateway](../community/README.md). Push or pull one snapshot using the same invite on each device. Up to 250 favorites, 300 selected entries, 42,000 characters of collection data and one optional JPEG up to 280 KB. The gateway also limits total encoded payload size. Merging replaces matching entries. Remote storage is readable by the operator. File transfers are plaintext. Treat both as private.

## Measurements and limits

[Windows sandbox checks](../installer/README.md#release-checks-for-105) distinguish idle and minimized process measurements from active tools. Companion browser windows, FFmpeg and Roblox are separate processes. Stop unused tools before comparing memory figures. The minimized working set measures resident pages, not the total private allocation.
