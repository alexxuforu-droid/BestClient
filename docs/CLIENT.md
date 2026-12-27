# BestClient 10.0 feature guide

BestClient runs alongside Roblox Player on Windows. The desktop app owns navigation, local data, the game overlay and tools. Roblox controls identity, purchase, visibility and join permissions. No game files need modification.

![Home with simulated game titles and offline illustration placeholders](home10.png)

The screenshot uses synthetic games in a Windows test VM. Normally BestClient requests public artwork. The colored landscapes appear while artwork is missing.

## Find and play

1. **Home** combines a featured game, recent experiences, selected games, friend snapshots and upcoming events. Use Customize to hide individual sections.
2. **Overlay** opens with Shift+Tab when an active Roblox session is detected and Player is in front. Hop, save a replay, stop tools, open Friends or Library. Escape dismisses it. Other overlays may reserve this shortcut.
3. **Accounts** has four local profiles, each with a separate Roblox WebView directory. Open Friends, sign in on Roblox and select Link profile. Exit gameplay and stop active tools before switching. Switching does not change Player's login. Favorites, recent games, saved friends, filters, playtime and collection data switch. Device settings, server history, reviews, some recommendations, plans and other tools remain shared. This is not a security boundary between people using the same Windows account.
4. **Workshop** shares declarative panels, guides, map markers and accent colors in an optional private Space. Check previous submission IDs, ratings and contents before confirming a replacement. No executable plugins.
5. **Spaces** uses an [optional self-hosted service](../community/README.md) with personal invites, a member list, persistent posts, moderation and reports. No hosted service comes with the app.
6. **Experience pages** bring together details, launch controls, creator, badges, reviews, invites, passes where available, and server selection.
7. **Find games** combines a keyword with comma-separated terms and a release year. Rich metadata is checked for the first 40 results. Full filters opens the previous browser.
8. **Hidden gems** filters for at least 20 upvotes, at least 75% positive ratings and fewer than 2,000 players. Votes and audience size affect the order.
9. **Calendar** combines your events, games on update radar and release announcements shared in a Space. Release dates are entered by users.
10. **Creators** shows a public user or group, followed creators, and up to 50 public experiences. Announcements open on Roblox.
11. **Reviews** opens a private discussion for a place ID. Members can attach local playtime, rate posts and report abuse. Time and reviews are self-reported.
12. **Taste setup** uses selected interests and a two-game choice to adjust recommendations.
13. **Game links** projects a rotatable graph of creator, genre and title matches. Drag the background, choose a neighbor to recenter, or open the center game.

## Collection

14. **Avatar studio** previews OBJ geometry in a native viewport. Drag to rotate and scroll to zoom. Link your Roblox profile to request a model when permitted, or open a local OBJ up to 12 MB. The viewer omits textures and falls back to a public portrait when available.
15. **Outfit board** saves named lists of asset IDs and previews item thumbnails. Use the official editor to equip them. It does not fit clothing onto a mesh.
16. **Inventory** browses up to 100 public items per supported category. Privacy settings may prevent access.
17. **Price tracking** stores one sample per day on item visits, up to 30. Open Wallet to check price targets. No background polling.
18. **Wallet** totals manually imported expenses by month and category. Paste one row per line such as `2026-03-05,Hats,90`. Saving replaces the local ledger. There is no automatic access to transactions.
19. **Wishlist** uses saved Marketplace items. Wallet compares a page of up to ten available prices with the remaining monthly budget and marks unknown prices.
20. **Limited portfolio** uses recent average resale prices for manually selected assets, one unit per item. These are estimates for the visible page, not guaranteed sale proceeds.

## Play together and progress

21. **Party finder** filters one-hour listings by place and play style within your Space. Approved RSVPs reduce openings. These counts do not reserve Roblox server slots.
22. **Invites** copy an official experience URL for friends on other devices. The URL does not guarantee the same instance.
23. **Tournament brackets** generate single-elimination pairings and byes for up to 32 names. Publish and attach results manually.
24. **Shared events** support RSVP replies. Local recurring schedules create seven daily or eight weekly entries. Share each event explicitly and include a time zone.
25. **Activity** combines a local snapshot from Friends with opt-in activity posts. Refresh Friends for current presence permitted by Roblox.
26. **Campaigns** combine approved numeric contributions toward a shared target and show leading contributors. Counts use the Space's latest 200 visible posts.
27. **Achievements** tracks selected badges locally. Enter a place and user ID to check ownership.
28. **Progress** compares earned badges with the number successfully checked, up to the first 100 badges. A failed request leaves unchecked badges out of the denominator.
29. **Profile** combines a local display name, tagline, accent and favorites. Changes do not edit the Roblox account.
30. **Records** keeps the highest local score, target and latest entry time for each challenge.
31. **Wrapped** ranks games by all-time local playtime and lets you copy a recap.
32. **Challenges** rank each participant's best approved numeric submission. They use the same visible post window as campaigns.

## Desktop controls

33. **Big Picture** uses F11 to maximize and scale the interface. An XInput controller in slot one can move with the D-pad, activate focused buttons with A, return home with B and exit with Start. Controller polling runs only in this mode while focused.
34. **Tabs** retain up to eight routes and queries. Use Ctrl+T, Ctrl+Tab and Ctrl+W. Changing tabs releases the previous page, including unsaved edits.
35. **Search** opens with Ctrl+K. Search for games, friends, players, items, groups, records, tracked badges or commands. Ctrl+L selects game or server input.
36. **Downloads** fetches the latest official GitHub MSI on demand, checks its release URL, size and GitHub SHA-256 digest and opens its folder for review. It never runs the file. The digest is not a publisher signature.
37. **Installation** looks for a desktop Player version in the default Roblox directory. Reinstall and support use official pages. Removal uses Windows Settings.
38. **Cache only browsing** uses previously saved catalog data and artwork. Cache trimming runs periodically on writes. Other tools and explicitly opened links can still connect.
39. **Windows Search** uses opt-in Start menu internet shortcuts to official game pages. Search availability depends on Windows indexing. Remove unwanted shortcuts from the BestClient Games folder in your user Start menu.
40. **Accessibility** includes high-contrast secondary text, gold highlights, reduced motion, labeled controls and width-aware larger text. These are partial accommodations. Full screen-reader and controller coverage has not been verified.

## Test boundaries

See [release checks](../installer/README.md#release-checks-for-100). The VM uses fixtures, test accounts at the Windows level and a stand-in player. Roblox account access, permissions, real multiplayer sessions, controller hardware and physical microphones require separate validation. Remote service and catalog features depend on availability and may return incomplete data.
