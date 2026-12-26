# Profile recovery and upgrades

BestClient 8.5.2 reads %LOCALAPPDATA%\Hopline once on standard startup. The destination is %LOCALAPPDATA%\BestClient\Profile. Close earlier copies first. The importer runs before player detection and the usual automatic history cleanup.

- A new profile is staged beside the destination, verified with the application's history reader and renamed into place. Originals remain in Hopline.
- If a destination already exists, current settings and visit states win conflicts. Missing preferences and maps are filled from the older profile. Lists such as favorites and session results are combined. Duplicate server IDs remain excluded. IDs cleared in the destination stay hidden.
- A valid JSON backup can replace a damaged primary. If neither can be read, or if history records are malformed, startup stops instead of proceeding with empty exclusions. Overwritten destination files are kept in a Before-import folder under %LOCALAPPDATA%\BestClient. File replacements are atomic individually. An interrupted merge is retried until the import marker is written.
- The import marker prevents re-adding visits after an intentional history clear. A configured automatic cleanup interval starts again from migration. The existing interval remains enabled. Choose Off in History if you want to retain visible activity indefinitely.
- Portable mode uses Data next to the executable and skips standard migration. Browser sessions, credentials, videos and arbitrary programs are outside the importer. Sign in again if required.

## Sort order and party size

8.5.2 preserves these two settings when the legacy JSON has no Defaults array. If 8.5.1 already wrote zeros, this version respects those saved values. Reselect any lost preference once. Individual game profiles still take precedence over defaults.

## Backup and recovery

Open Sessions → Performance → History and backups. CSV includes visible visits for all places with UTC timestamps and outcomes. ZIP contains profile settings, visible and hidden history, session data, toolkit records and saved bookmark images when present. It can contain private notes and encrypted links. Store it privately. Use a new filename and pause activity for a consistent snapshot.

To restore your own ZIP, close all instances, keep a separate copy of the current Profile directory, then extract the backup into a clean Profile folder. Keep the existing imported-hopline-v1.txt marker if the import had already finished. Secure links remain bound to the original Windows account. Avoid untrusted profile files.
