# RocketLib

RocketLib is a Unity Mod Manager mod that BroMaker and other Broforce mods use as a shared library.

A change to RocketLib's public API or behavior updates, in the same change, any [BroforceMods wiki](https://github.com/alexneargarder/BroforceMods/wiki) page documenting it.

`Scripts/BroforceModBuild.targets`, `Scripts/Makefile.common`, `Scripts/BroforceMods.DotSettings`, `.editorconfig` and `LocalBroforcePath.example.props` are synced from [Broforce-Templates](https://github.com/alexneargarder/Broforce-Templates): edit them there, never here. Build-system facts: [Broforce-Templates' `Scripts/AGENTS.md`](https://github.com/alexneargarder/Broforce-Templates/blob/master/Scripts/AGENTS.md).

## Logging

- Never call `UnityEngine.Debug.Log`: its output never reaches the Unity Mod Manager (UMM) log.
- Inside RocketLib, log through `RocketMain.Logger.Log(...)`; it is internal, so other mods can't reach it.
- Mods that use RocketLib log through their own framework: `Main.mod.Logger.Log(...)` in a UMM mod, `BMLogger.Log(...)` in a BroMaker bro.
- For file logging, extend RocketLib's logger; never write ad-hoc file output in a mod.

## Logs

- **UMM log** (UMM's and every mod logger's output): `UMM/Core/Log.txt` in the r2modman profile the game ran with, under `%AppData%\r2modmanPlus-local\Broforce\profiles\<profile>\` on Windows and `~/.config/r2modmanPlus-local/Broforce/profiles/<profile>/` on Linux.
- **Unity player log** (the engine's log from process start, overwritten each launch): read it when the UMM log is missing, for engine errors and for native crashes. Windows `%USERPROFILE%\AppData\LocalLow\Free Lives\Broforce\output_log.txt`; native Linux `~/.config/unity3d/Free Lives/Broforce/Player.log`; Proton `<Steam library>/steamapps/compatdata/274190/pfx/drive_c/users/steamuser/AppData/LocalLow/Free Lives/Broforce/output_log.txt`.

## Code style

- Comment only a genuinely complex algorithm or an engine or runtime gotcha the code can't show: at most two lines, at the point of use, never wrapped to a column width. No labels, rationale, ordering or coupling notes, contracts, restatements, deletions or history; keep existing label comments.
- No doc blocks on files, classes, methods or fields, except a one-sentence XML `///` comment on a public API another project calls.
- Run `make cleanup-changed` (ReSharper cleanup of changed C# lines) before every commit, never during feature work; `BASE=main` adds the branch's committed changes.

## Changelogs

- `Release/Changelog.md`. Headers are `## vX.Y.Z`, newest first; `(unreleased)` on the topmost marks a version not yet packaged, and adding one bumps `Constants.VERSION` (the assembly version) to the same value in the same change. Keep that header at the version being worked on: `bt package` packages the highest of it, `manifest.json`'s `version_number` and `Info.json`'s `Version`.
- Entries are `-` bullets, each a change a player would notice in one short, non-technical clause of at most 20 words, never a list of symptoms, names or implementation detail. A branch adds at most one bug-fix line: one clause saying what its fixes change for a player.
- Write a branch's lines once its changes are complete, covering the whole branch.
- Versioning: `v1.0.X` for minor features, non-breaking changes and small fixes; `v1.X.0` for breaking changes and significant features; `vX.0.0` for major rewrites or major new features.

## Docs

- Repo docs (`AGENTS.md` files, READMEs, tool descriptions, changelogs) state the current contract only: no other project's defects, transitional caveats or fixes in progress.

## Releases

- Players install mods from Thunderstore through r2modman, which pulls in Unity Mod Manager as a dependency of every mod package: never point install instructions at a Nexus Mods UMM page or a manual UMM install.
- `bt package` builds the Thunderstore zip.
- Mod READMEs and Thunderstore pages link the end-user setup guide: https://steamcommunity.com/sharedfiles/filedetails/?id=2434812447

## Folder docs

- `RocketLib/CustomTriggers/AGENTS.md`: level-editor custom triggers, their level-file encoding, trigger state
- `RocketLib/Extensions/AGENTS.md`: the Harmony `Traverse` wrappers
- `RocketLib/Menus/AGENTS.md`: contributor invariants of the game-menu patches, MOD OPTIONS, and FlexMenu's show and return paths
- `RocketLib/Settings/AGENTS.md`: JSON and XML mod settings and migration
- `RocketLib/UI/AGENTS.md`: the `Notification` toast primitive
- `RocketLib/Utils/AGENTS.md`: keybindings, mod-compatibility scanning, GPU-only textures and other utilities
