# Settings

- `JsonModSettings` is for new mods; `XmlModSettings` for mods already on UMM's XML settings. Both save under `modEntry.ConfigPath`, outside the mod folder, so settings survive Thunderstore updates.
- `MigrateJson(json, fromVersion)` must reach the current version in one pass: cascading `if (fromVersion < N)` blocks, never `else if`. Increment `CurrentVersion` with every schema change.
- `Load` adds the file's entries to a `List<T>` member's default items, so a non-empty default grows with every load and save: default lists to null or empty and fill them after `Load` while still empty; a list the player empties is refilled too. Arrays are replaced.
- The constructor and `Load` set `SettingsVersion` to `CurrentVersion`, so fresh settings, a `new` reset included, never migrate.
