# BestClient 9.5 • Orbit

Open **Sessions → Orbit** or use **Ctrl+Space** and search for Orbit. Each page uses the existing WPF theme. Control the optional pages in Orbit → System. All setup described below is optional.

## Workspace

1. **BestClient Link.** Select the private IPv4 address on your own Wi-Fi and start pairing. Scan the QR code on your phone. The first client to present its token is bound by IP for up to 30 minutes. Use Hop, Snooze, Clip or Stop and see status, queue and saved friend names. A visible phone tab refreshes every four seconds. Disconnect or F7 revokes access. This local HTTP connection is **unencrypted**, including the token. Use only a trusted, isolated network. No firewall rules are added. Router isolation or Windows Firewall can prevent access.
2. **Dashboard.** Open a second resizable window with elapsed play, queue and replay status, objectives and controls. Drag headers onto one another to reorder. Detach a panel to move and resize it independently. Use Refresh panels for a new server list.
3. **Game profiles.** Capture your current setup. On confirmed game entry BestClient applies replay defaults, audio gain, click intervals, island controls and dashboard visibility. Leaving restores the prior preferences. Running capture settings take effect on the next recording. Profiles never enable the microphone or start clicking.
4. **Passport.** Use a long unique passphrase and save a .bcp file in a folder you sync yourself. Merge on the other computer, then export to carry changes back. This is manual synchronization. It merges exclusions and favorites and replaces matching portable settings, folders and workshop records. Keep backups. Local media, logins, machine-specific paths and private-server vault entries stay out. Your notes can contain sensitive text. There is no password recovery.
5. **Tool builder** lives in Workshop. Choose a counter, checklist, timer, formula, note or copy button. Add up to 24 rows to a game panel, save and optionally float it. Counter goals and timers fire notices. The optional text editor uses one row per tool. State follows row position.

## Travel

6. **Region history.** Enter the region and latency you observed. Rank personal medians from up to 25 samples per region. Public listings cannot reliably identify your region or personal ping. These estimates do not route traffic.
7. **Lobby outlook.** Repeated public samples show a population trend and an extrapolated time to empty if the decline continues. This does not predict actual shutdown.
8. **Race.** Opt in to compare two simultaneous fresh public pages, prioritizing population on one and ping on the other. The first eligible list wins for a manual hop. Both paths use the usual exclusions and seat checks. This uses additional requests.
9. **Sweet spot.** Prefer a player range in Balanced mode. Two zeros remove the preference. Hard filters still apply.
10. **Feedback.** When your current server is listed, flag it as laggy, crowded or broken. The last 12 reports per game downrank similar population and reported ping combinations. Clear ratings to reset.
11. **Cooldown.** Repeated launch failures temporarily hold further attempts. A successful confirmation clears the hold. API limits remain independent.
12. **Routes.** Enter up to 32 stops as place ID / seconds without spaces, one per line. Each stop lasts 15–86,400 seconds. The island shows the active stop and warns before switching. Snooze adds 30 seconds. Stay pauses the route.
13. **Checkpoints.** Progress saves at stop changes and roughly every 30 seconds. Resume explicitly after restarting. Disconnects, unexpected session changes and ambiguous joins pause the route.

## Together

14. **Circles.** Enter a name, load the circle, then toggle saved friends. Join through Roblox Player subject to availability.
15. **Mutual likes.** Each member can share up to 40 explicit likes with a connected squad. Refresh to see shared titles. No private play history is collected.
16. **Voice.** Independent local browser page for consenting adults eligible to use voice. Enable the microphone and exchange offer/answer text privately for each direct peer. It can disclose network addresses. Hold the talk button to transmit. Use individual volume sliders. The browser requests noise suppression. There is no TURN relay, so some networks cannot connect. **Close the tab or end the call separately. F7 and closing BestClient do not close this browser page.**
17. **Leadership.** Confirm the recipient's key fingerprint privately before passing control of destination broadcasts and game choices. The original host stays connected to authorize and relay decisions and can reclaim control. Existing squad follow permissions still apply.
18. **Whiteboard.** Draw on a shared canvas. Connected members receive completed strokes. The last 100 stay in memory until leaving. No late-join history or map transfer.
19. **Roles.** Choose Scout, Recorder, Navigator or Player. Role tools lead to server picks, capture, routes or Squad. Roles describe responsibilities and grant no additional permissions.
20. **Guest room.** Host a separate 30-minute voting room with automatic following unavailable. Copy its invite privately from Squad. The encrypted relay can observe connection timing. The host must stay connected.

## Workshop

![Workshop panel builder in the Windows VM with sample data](orbit-workshop.png)

21. **Floating calculator.** Search Calculator with Ctrl+Space. Save the current formula or copy the answer. Arithmetic supports parentheses, percentages, ratios and K, M, B and T suffixes.
22. **Trade desk.** Enter expressions on each side such as 3*200 + 50 and 1.2K. Compare net value, break-even and percentage change.
23. **Upgrade simulator.** Enter balance, income and target. Compare saving directly with buying each individual upgrade, including the time to afford it. Assumes fixed income rates.
24. **Map.** Load a local image, click to connect stops, then click numbered markers to track completion. Keep the underlying image at its original path.
25. **Unit converter.** Define each currency or unit relative to a common base. Convert amounts in either direction.
26. **Phrase shortcuts.** Define shortcuts, expand words in a draft and review before copying. There is no automatic chat input.
27. **Wiki.** Save pages, headings, tables, links and local image references for each game. Search titles and text. Save before opening another page.
28. **Updates.** Check public descriptions and metadata on demand. The first check establishes a baseline. Later comparisons show added and removed lines.

## Director

Install FFmpeg and FFprobe together on your PATH for video tools. Choose a finished local MP4 up to ten minutes. Leaving Director cancels active processing. Save a project before navigating.

29. **Vertical clips.** Choose left, center or right cropping for 720 × 1280 output. Framing is fixed.
30. **Subtitles.** Optionally select your trusted local whisper-cli.exe and compatible model. The program runs on your PC. Review the SRT text and adjust times manually for cuts or speed changes. Transcription uses the default source audio.
31. **Audio mixer.** Enable split capture before starting a recording with both sources enabled. Retain the first track, select the second, mix at independent gains or silence the result. A previously mixed recording cannot be separated this way.
32. **Speed editing.** Set start, end, speed and optional freeze in seconds. Use adjacent segments to step between speeds from 0.25× to 4×. Example — 0,3,0.5,1 plays the first three seconds at half speed and holds the last frame for one second.
33. **Silence trimming.** Suggest cuts based on sustained low audio. Review the proposed timeline before exporting. This replaces the draft timeline. It does not change the source.
34. **Projects.** Save source path, timeline, framing, fades, levels and captions by name. Use up to 20 cuts totaling ten minutes. Export writes a new MP4 and optional SRT. The media folder budget and 5 GiB free-space reserve apply.

## System

35. **Adaptive performance.** During gameplay check memory load and desktop compositor delays every five seconds. Under pressure, reduce motion and background refresh, and release artwork caches. Three calm samples restore normal behavior.
36. **Encoder test.** Benchmark 90 synthetic 720p frames with software, NVIDIA, Intel and AMD encoders when available. Choose an encoder for the next replay. Results include startup and do not establish gameplay performance. Use software again if capture fails.
37. **Crash timeline.** Check recent Windows application errors, preference save time and recent in-memory Black Box samples. These are clues, not a causal diagnosis.
38. **Call ducking.** Enter a communication process name without its extension. On the default output device, lower the Roblox session while that app is audible and restore it after silence. F7 disables ducking.
39. **Monitor layout.** Save and recall positions in Workspace. Matching uses working-area sizes. Restore opens the dashboard if previously saved and repositions other open panels and the player. Arrange or resize windows manually before saving.
40. **Modules.** Turn individual Orbit pages off. Pages create their WPF controls on demand. FFmpeg, Whisper, phone listener and browser call tools start only on request. Managed code shares the main executable. Closing a page does not guarantee immediate memory reclamation.

## Scope of verification

See [Windows measurements and sandbox coverage](../installer/README.md). Live signed-in Roblox, physical recording devices, a second physical display, actual Wi-Fi and firewall configuration, external speech models and hardware encoder drivers require device-specific testing.
