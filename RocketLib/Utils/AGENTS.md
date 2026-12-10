# Utils

## Keybindings

- Bindings load from RocketLib's `Keybindings.json` when RocketLib loads; `LoadKeyBinding` and the `KeyBindingForPlayers(modId, name)` constructor throw before that. Create them in the mod's `Load` or later, with RocketLib in `Info.json` `Requirements`.
- Get bindings through `LoadKeyBinding(modName, keyName)`: it matches the saved binding by both names, so renaming either loses it, and constructing a second `KeyBindingForPlayers` under a registered name leaves it unregistered.
- `PressedDown` and `Released` share one last-seen state per `KeyBinding`: poll once per frame and use only one of them per binding.
- `AssignKey` resets `modifiers`: set them after it.

## ReferenceScanner and ModCompatibility

- `ReferenceScanner` reads a DLL's references from its bytes; nothing loads or runs. Reuse one per batch: it caches libraries and game assemblies until disposed.
- Keep dnlib types out of everything that JITs outside `Scan`'s try, and the public surface to BCL types: [Broforce-Templates](https://github.com/Broforce-Modding/Broforce-Templates)' `bt` compatibility runner calls it by reflection with no Unity assemblies. dnlib is compile-time only from `$(LibPath)`; Unity Mod Manager supplies it at runtime.
- A missing property's getter and setter (an event's add and remove) are separate `Missing` entries sharing one `Display`: dedupe by `Display` before listing them.
- `Missing` also holds members that exist but the scanned DLL can't access: anything but public, protected, or internal under an `InternalsVisibleTo` naming it.
- `ModCompatibility.ReportStartup` runs once, from RocketLib's first `OnUpdate`: one log warning and one Warning notification per enabled mod with missing references, one that failed to load included. It never stops a mod.

## Other

- `ResourcesController` is a diverged copy of [Bro-Maker](https://github.com/Broforce-Modding/Bro-Maker)'s: port changes by hand, keeping this copy's `RocketLib.Utils` namespace and `RocketMain.Logger` calls.
- Textures `ResourcesController` decodes from an image file or bytes, material textures included, keep their pixels only on the GPU, so `GetPixels` on one doesn't return the image. Load with `CreateTexture(<path or bytes>, true)` to read pixels back.
- `GetUnitType` returns a specific unit identity, not a category: categorize with the `UnitTypes` arrays. The prefab lookups need a loaded level and return its theme's variant.
- A `GamePassword` registers its cheat code for the session on construction, with no removal: construct each once.
- `RocketLibUtils.GetRootDirectory` returns the folder holding RocketLib's `Mods` folder: under r2modman, the profile's `UMM` folder, not the game folder.
