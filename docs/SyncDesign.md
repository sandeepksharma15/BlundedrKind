# Optional cross-device sync

Backup and restore copies an entire SQLite snapshot, including profiles, saved games, studies, repertoire schedules, and device settings. Restore replaces the current database after validating the file. That workflow supports deliberate transfers. Automatic sync needs a way to combine changes made offline on two devices.

## Storage pilot

Use a player-configured HTTPS WebDAV collection for the first interoperability pilot. A player can use a server they already control, and BlunderKind does not need to operate an account service. The pilot should test a plain WebDAV server and a hosted WebDAV implementation before promising compatibility. Sync is opt-in per local profile. Pair devices explicitly and retain the profile’s stable ID across devices.

A collection holds a versioned manifest and immutable change files. Upload a change file, then update the manifest with `If-Match` against the last strong ETag. Use `If-None-Match: *` to create the initial manifest. A rejected condition tells the client to fetch the new manifest, merge its pending changes and retry. Before enabling sync against a server, verify that stale writes are rejected and successful writes yield usable validators. [HTTP conditional requests](https://www.rfc-editor.org/rfc/rfc9110.html#section-13.1)

Use the platform’s credential storage. The configured server can read the synced content in this pilot. Explain that at setup and only send data for the selected profile. Store engine paths, device settings, active-profile selection, and cached analysis on the device. Keep backup and restore available for offline transfer and recovery.

## Handling concurrent changes

| Data | Pilot behavior |
| --- | --- |
| Study and repertoire lines | Send the complete PGN, study ID, name, and repertoire color with the revision it was edited from. Apply a sequential edit to the original study. Preserve concurrent edits as separate, clearly labeled versions and let the player choose which to keep. Identify sibling versions from revision IDs so retries and different arrival orders produce the same entries. |
| Repertoire review progress | Record future attempts as events with unique IDs and the revision reviewed. Merge by attempt ID. The current database stores only each card’s level and due date, so import that state once as a baseline. If two attempts advance the same revision offline, retain both attempts and use the earlier due date and lower mastery until a subsequent review resolves the schedule. |
| Saved practice | Key records by profile, game and ply. Sync removals as explicit changes. When save and remove are concurrent, keep the saved position available and require a new removal to discard it. |
| Finished games | Import completed games idempotently by game ID and preserve their starting position and move history. Defer transfer of a live or unfinished game because two devices could continue it independently. |
| Deletions | Preserve a deletion record until every paired device has acknowledged it. If an offline edit and a deletion conflict, preserve the edit as a recoverable copy while honoring the deletion of the original. A device removed from the pair list must rejoin from a current snapshot. |

Apply each fetched batch and its checkpoint in one local transaction. Persist pending change IDs before upload, and acknowledge them only after the remote manifest names them. Keep local changes available through sign-in failures, offline periods, interrupted transfers, and unsupported remote formats.

## Pilot verification

Have two devices edit the same study, review the same card, and save or remove the same practice position while offline. Reconnect them in both orders and confirm they converge with the same versions and schedule. Repeat with a stale ETag, a device that has been removed, an interrupted upload, an interrupted local transaction, and a format from a newer release. Verify that a rejected or interrupted sync leaves both local copies usable. Test profile isolation, an expired credential, and recovery from an exported backup.
