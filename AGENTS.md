# RocketLib

RocketLib is a Unity Mod Manager mod that BroMaker and other Broforce mods use as a shared library.

A RocketLib feature is added, kept or removed on whether it is useful for writing mods: judge it by what a mod could do with it, never by which mods exist today or what they use.

What a RocketLib change breaks is a different question: settle it by searching the repos that build on RocketLib ([Bro-Maker](https://github.com/Broforce-Modding/Bro-Maker), [BroforceMods](https://github.com/alexneargarder/BroforceMods), [Mods-Broforce](https://github.com/Gorzontrok/Mods-Broforce), [CustomBros](https://github.com/Gorzontrok/CustomBros), [BroforceOverhaulProject](https://github.com/Gorzontrok/BroforceOverhaulProject)), never by supposing a mod that isn't among them. Also run `make compat-check`, which names the published Thunderstore mods the build breaks, including breaks a source search misses: an added optional parameter, a changed return type or a field turned property can compile from source but leave a DLL built before it referencing a member that no longer exists.

A change to RocketLib's public API or behavior updates, in the same change, any [BroforceMods wiki](https://github.com/alexneargarder/BroforceMods/wiki) page documenting it.

`Scripts/BroforceModBuild.targets`, `Scripts/Makefile.common`, `Scripts/BroforceMods.DotSettings`, `.editorconfig` and `LocalBroforcePath.example.props` are synced from [Broforce-Templates](https://github.com/Broforce-Modding/Broforce-Templates): edit them there, never here. Build-system facts: [Broforce-Templates' `Scripts/AGENTS.md`](https://github.com/Broforce-Modding/Broforce-Templates/blob/master/Scripts/AGENTS.md).

Install RocketLib only through its build (`make build`), never by copying a DLL by hand.

## Logging

- Never call `UnityEngine.Debug.Log`: its output never reaches the Unity Mod Manager (UMM) log.
- Inside RocketLib, log through `RocketMain.Logger.Log(...)`; it is internal, so other mods can't reach it.
- Mods that use RocketLib log through their own framework: `Main.mod.Logger.Log(...)` in a UMM mod, `this.Log(...)` (BroMakerLib's `ICustomHero` extension) in a BroMaker bro's hero class and `BMLogger.Log(...)` in its other classes.
- For file logging, extend RocketLib's logger; never write ad-hoc file output in a mod.

## Logs

- **UMM log** (UMM's and every mod logger's output): `UMM/Core/Log.txt` in the r2modman profile the game ran with, under `%AppData%\r2modmanPlus-local\Broforce\profiles\<profile>\` on Windows, and on Linux `~/.config/r2modmanPlus-local/Broforce/profiles/<profile>/` for native r2modman or `~/.var/app/io.github.ebkr.r2modman/config/r2modmanPlus-local/Broforce/profiles/<profile>/` for Flatpak r2modman.
- **Unity player log** (the engine's log from process start, overwritten each launch): read it when the UMM log is missing or doesn't record the failure being traced. Windows `%USERPROFILE%\AppData\LocalLow\Free Lives\Broforce\output_log.txt`; native Linux `~/.config/unity3d/Free Lives/Broforce/Player.log`, or `~/.var/app/com.valvesoftware.Steam/.config/unity3d/Free Lives/Broforce/Player.log` for Flatpak Steam and `~/snap/steam/common/.config/unity3d/Free Lives/Broforce/Player.log` for Snap Steam; Proton `<Steam library>/steamapps/compatdata/274190/pfx/drive_c/users/steamuser/AppData/LocalLow/Free Lives/Broforce/output_log.txt`.

## In-game testing

- Before reporting a game run, account for every crash, error, exception and BroMaker Issues entry its log holds: trace it to its cause in source, or show it in a vanilla or default-branch run of the same steps.
- Never crash the game on purpose, or drive it with a load normal play doesn't produce.
- A change a player meets in game is done once every new UMM log line is fixed or explained and each scenario script [unity-inspector-mcp's `script-format.md`](https://github.com/Broforce-Modding/unity-inspector-mcp/blob/master/.claude/skills/unity-inspector-test-scripts/references/script-format.md) names for it has passed on the final build or on an earlier build whose difference from the final one changes nothing that script builds or runs.

## Code style

- Comment only a genuinely complex algorithm or an engine or runtime gotcha the code can't show: at most two lines, at the point of use, never wrapped to a column width. No labels, rationale, ordering or coupling notes, contracts, restatements, deletions or history; keep existing label comments.
- No doc blocks, except a one-sentence XML `///` comment on a public API another project calls.
- Run `make cleanup-changed` (ReSharper cleanup of changed C# lines) before every commit, never during feature work; `BASE=main` adds the branch's committed changes.

## Commits

- A commit is one subject line with no body: an imperative verb first, naming at most its two largest changes, with no trailing period and no version number except in a `Release vX.Y.Z` commit.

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
- Tag the release commit `vX.Y.Z` with the message `vX.Y.Z`, a blank line, then `BroforceMods-libs: <id>`, `<id>` being what `git log -1 --format=%H -- libs` prints in the BroforceMods checkout the build used.
- Fast-forward `release` to each `Release vX.Y.Z` commit once it is on `main`, and push it and the tag wherever `main` is pushed; `release` moves no other way.
- Mod READMEs and Thunderstore pages link the end-user setup guide: https://steamcommunity.com/sharedfiles/filedetails/?id=2434812447

## Folder docs

- `RocketLib/CustomTriggers/AGENTS.md`: level-editor custom triggers, their level-file encoding, trigger state
- `RocketLib/Extensions/AGENTS.md`: the Harmony `Traverse` wrappers
- `RocketLib/Menus/AGENTS.md`: contributor invariants of the game-menu patches, MOD OPTIONS, and FlexMenu's show and return paths
- `RocketLib/Settings/AGENTS.md`: JSON and XML mod settings and migration
- `RocketLib/UI/AGENTS.md`: the `Notification` toast primitive
- `RocketLib/Utils/AGENTS.md`: keybindings, mod-compatibility scanning, GPU-only textures and other utilities
