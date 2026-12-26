# BestClient 9.0 feature guide

Open **Sessions → Playbook**. The six pages reuse the native Windows controls, theme and artwork. Some actions also live on the page where you need them. New estimates improve as you collect visits in 9.0.

## Five everyday shortcuts

1. **Fix my search** on Servers suggests the fewest filter steps needed to find a match in the current scan. History exclusions and group seats remain in force.
2. **Play together** on Friends uses + Group in Playing now or saved friends. Choose a place and Find seats. Hop can fall back to another fresh match. Review invitations before copying. Nothing sends automatically.
3. **Instant mute** on Desktop uses Ctrl+Alt+U when available. It targets Roblox audio sessions and leaves system volume alone. F7 restores sessions muted by BestClient.
4. **Reconnect** appears on the server dashboard for up to two minutes after a detected drop with the player still running. It checks again before requesting a fresh server. An exit, crash or log gap can leave insufficient evidence to offer it.
5. **What fits today?** on Discover starts at 15 minutes. It adds typical load time when known to median visit duration, shows sample counts and labels sparse results.

## Servers

6. Compare the current public listing and up to three candidates before leaving. Unlisted data stays unknown.
7. Set one target ping alert for this session. It uses existing refreshes.
8. Move the balance slider to preview quieter or faster lobbies. Select Use balance to apply.
9. Check missing, stale and unstable reports. Large ping swings between recent observations incur a ranking penalty.
10. Estimate free seats at arrival from population growth and your typical travel time. Seats are never reserved.
11. See median travel time from up to 15 confirmed joins per game, with unsuccessful attempts counted separately.
12. See the time represented by eligible unseen servers at your interval. A partial scan gives a lower bound if seats hold.
13. Network interruption pauses attempts. After recovery the client checks player state before offering another search.
14. Save named searches by game. Compare saved filters with current values before applying.

## Discover

15. Hide a creator or title family in game details. Matching depends on available creator metadata or the first three normalized title words. Undo rules in Playbook.
16. Explicit likes boost related genres in curated results. Hours played alone earn no boost.
17. Small and steady uses at least three activity samples from details visits, spaced at least ten minutes apart.
18. Check updates for up to 12 recently played or snoozed games. Open the experience page for developer notes where provided.
19. **Pick for us** on Friends intersects comma-separated place IDs from lists separated by semicolons. Select a match and check seats separately.
20. Try three draws from recent discovery results. Play, keep, skip or hide similar games.
21. Search the last 300 diary visits by date, game or note. Add names to notes to find past teammates.
22. Snooze for a week or until a new update is detected. Wake a game manually from the rules list.

## Friends and Squad

23. Playing now groups visible activity by game and counts shared servers where IDs are available.
24. Start a ten-minute squad ready check. Waiting and declined are separate states.
25. Rate connection quality from one to five. The lowest submitted score drives the stay or switch suggestion.
26. Set one meetup alert. Keep Playing now open for minute checks until the threshold or deadline.
27. Choose participant time zones and convert a local meetup time. Ambiguous or skipped daylight-saving times are flagged.
28. Check a host destination within 45 seconds. Missing public listings leave seat status unknown.
29. Submit one pick per member. A majority can skip the first choice. Clear your pick to pass the turn. Round data clears when leaving.

## Studio and clip editor

30. With replay running, save up to the last 15 seconds manually or opt into saving before a BestClient game switch.
31. Analyze clip audio on demand for a waveform in the editor.
32. Test the default microphone for three seconds with local playback and clipping feedback. The sample stays in memory.
33. Set an export limit in MiB. Check the estimated bitrate and resolution. A failed size check leaves the original intact.
34. In Original framing, drag one rectangle over private content for the full export. Check the resulting copy before sharing. A fixed mask cannot track moving text.
35. Review possible duplicates among the newest 24 MP4s using up to 90 seconds of sampled frames. Check bytes, protect favorites or confirm individual moves to the Recycle Bin. Similar frames alone cannot establish identical content.

## Desktop

36. Draw a per-game keep-clear zone. Leave room above or below for the expanded island.
37. Enable and hold Pause to suspend timed hops and clicking. F7 stops the tools independently.
38. Schedule quiet hours in local time for routine notices. Hop warnings and emergency controls remain available.
39. Measure CPU and working set on demand. Browser and replay processes appear only when attached. Account views normally close on navigation.
40. Start temporary overrides before changing supported filters, replay audio, quiet hours or appearance. Restore manually, on close or at next startup after an interruption.

## Verification limits

The [installer notes](../installer/README.md) describe VM measurements. The checks use synthetic profiles, a stand-in player, simulated squad messages and generated media. They do not establish live Roblox availability, account permissions, physical device compatibility, multi-user network delivery or performance under game load.
