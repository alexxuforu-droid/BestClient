# Follow-up ideas for BestClient

These are proposals, in priority order.

1. **Restore preview and rollback.** Today the ZIP backup requires a manual restore. Preview added visits, duplicate IDs, changed shortcuts and settings conflicts before applying it. Retain the previous profile until the next successful launch. Verify that cleared IDs stay hidden even when the legacy profile still exists.
2. **History retention diagnostics.** Show the active profile location, oldest visible record, next automatic cleanup and the reason for the last clear. Offer a choice to keep recent days or the most recent visits instead of clearing everything on a timer.
3. **Interrupted-write recovery.** Exercise failed writes and interrupted imports at each file replacement. Write backups to a temporary file, verify the ZIP and only then publish the final filename. Report partial files separately.
4. **Release trust.** Sign the application and MSI with a trusted publisher identity, timestamp both signatures, and verify them from the public download before marking a release latest. Keep checksums and the disposable installation tests.
5. **Account and device boundaries.** Test two standard Windows users on the same PC. Check application registration, Start menu visibility, settings isolation, and which encrypted links can be restored. Extend testing to a Windows 11 desktop with existing WebView2 login and a library of local replay files.
6. **Recovery after updates.** Simulate an interrupted upgrade, disk pressure and an open app during installation. Verify the last working build still launches with its original settings. Test MSI repair separately by restoring a missing runtime DLL on a disposable VM.
