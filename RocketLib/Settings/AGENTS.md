# Settings

- `JsonModSettings` is for new mods; `XmlModSettings` for mods already on UMM's XML settings. Both save under `modEntry.ConfigPath`, outside the mod folder, so settings survive Thunderstore updates.
- `MigrateJson(json, fromVersion)` must reach the current version in one pass: cascading `if (fromVersion < N)` blocks, never `else if`. Increment `CurrentVersion` with every schema change.
- A list, set or dictionary in JSON settings that the file holds, at any depth, loads the file's items in place of its defaults, skipping any it can't read, and keeps its instance and comparer; one the file lacks keeps its defaults. So a default item or key the file doesn't hold is gone after `Load`: add one a mod update brings in `MigrateJson` or after `Load`, or read the key with `TryGetValue`. The custom trigger info load replaces collections the same way. XML differs: `XmlSerializer` adds the file's items to a list a constructor already filled, so default XML lists to null or empty, or save them through an array property.
- The constructor and `Load` set `SettingsVersion` to `CurrentVersion`, so fresh settings, a `new` reset included, never migrate.
