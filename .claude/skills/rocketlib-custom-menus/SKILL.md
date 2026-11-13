---
name: rocketlib-custom-menus
description: Build custom in-game Broforce menus with RocketLib — FlexMenu layouts opened from the main menu, and BaseCustomMenu lists for the main, pause, options and shared MOD OPTIONS menus. Use whenever the user wants an in-game menu — character selection grids, custom campaign browsers, paginated item lists, mod options submenus, or any menu registered through MenuRegistry — and when working with FlexMenu layouts, PaginatedGridContainer, GridLayoutContainer, menu transitions or the return target system. Applies even when the user doesn't name the skill. Not for IMGUI/OnGUI mod configuration windows, which use Unity Mod Manager's own settings UI.
---

# RocketLib Custom Menus

## 1. Pick the menu type

- **`BaseCustomMenu`**: a vanilla-style vertical list. For mod settings, register it in MOD OPTIONS (step 4).
- **`FlexMenu`**: grids, horizontal or mixed layouts; a `PaginatedGridContainer` for more items than fit one page. Open it only from the main menu or another FlexMenu; the pause, options and MOD OPTIONS menus take a `BaseCustomMenu`.
- **`SimpleSubmenu`**: named actions with no class of their own: from a menu action, call `SimpleSubmenu.Create(parent, name, items)` with the menu the action receives (`this` in a `BaseCustomMenu`). It adds BACK unless an item is named Back or Return; give that item a null action, which closes the submenu and destroys it.

Start from the chosen type's class and registration (`SimpleSubmenu` needs neither) in [references/MENU_QUICKSTART.md](references/MENU_QUICKSTART.md).

## 2. BaseCustomMenu rules

- Declare items in `SetupMenuItems()` with `AddMenuItem(displayText, methodName)`. The game calls the method through Unity's `SendMessage`, so the name must match a method on the class exactly (case-sensitive; private works).
- A method whose name contains `Toggle` also fires on left/right input; `AddMenuItem(text, name, isToggle: true)` adds the prefix.
- `MenuTitle` must be overridden but is never drawn.
- Add a BACK item that calls `OnMenuClosed()` (`AddMenuItem("BACK", "OnMenuClosed")`), which deactivates the menu and reactivates the parent with its transition. Escape and the controller's cancel button call it too.
- To show changed state, set `items[i].text` (`items` are the on-screen `MenuBarItemUI`s) rather than calling `InstantiateItems()`, which rebuilds every item from `masterItems` and resets the highlight to the first. To add, remove or reorder items, change what `SetupMenuItems()` builds and call `RebuildMenuItems()`, which runs `SetupMenuItems()` again and keeps the highlighted item when it still exists.

## 3. FlexMenu rules

- Assign `rootContainer` and add its children in `InitializeContainer()`, never `Start()`. `Awake()` binds navigation to the container assigned then, so a later one gets no focus; children added after `base.Start()` are neither laid out nor focusable until `RefreshLayout()`, and the highlight then slides in from the menu's center.
- After adding or changing elements once the menu has opened, call the menu's `RefreshLayout()`, or they aren't positioned, sized or focusable; the container's `UpdateLayout()` positions and sizes but leaves new elements unfocusable.
- `MenuTitle` is optional and never drawn: add a `TextElement` for a visible title.
- Escape and the controller's cancel button call the virtual `GoBack()`, so an override covers them.

## 4. Register it

- In the mod's `Load()`, call `MenuRegistry.RegisterMenu<T>(displayText, targetMenu, position, positionReference, priority, isVisible)`; `T` needs a public parameterless constructor. To open the menu yourself, use `MenuRegistry.RegisterAction(displayText, onSelect, ...)`, whose `onSelect` gets the parent menu; an exception it throws is logged as an error on every press. Register a FlexMenu, or an action that opens one, only with `TargetMenu.MainMenu` (step 1).
- `positionReference` matches an existing item's `name`, ignoring case. The name can differ from the text shown: the main menu's `EXIT` is named `EXIT GAME`.
- An item is skipped when its `isVisible` returns false for the menu (nothing logged; one that throws counts as false and logs one error), or its display text matches, ignoring case, an existing item's name or an earlier visible registration's text, another mod's included (one warning names the mod that registered the earlier item, or the game for its own). Make every display text unique to the mod.
- With `targetMenu: TargetMenu.ModOptions` the entry goes into the shared MOD OPTIONS submenu, uppercased and ordered as the API reference's Placement section states; `position` and `positionReference` are ignored. The MOD OPTIONS button appears after OPTIONS in the main and pause menus while at least one such registration is visible from that menu, and each `isVisible` gets that main or pause menu.
- The main and pause menus recheck their items' `isVisible` whenever they open, and MOD OPTIONS rechecks its entries whenever it opens, so a change shows on the next open. The options menus check theirs once per scene, when the game builds the menu's items, so a change there shows after the next scene load.

## References

- [references/MENU_PATTERNS.md](references/MENU_PATTERNS.md): read for toggle items, grids or pagination.
- [references/MENU_API_REFERENCE.md](references/MENU_API_REFERENCE.md): read for any container, element or size-mode detail, `FlexMenu.Show` options, transitions, the return target for menus that launch levels, placement order, or the item names of each game menu.
- [references/MENU_TROUBLESHOOTING.md](references/MENU_TROUBLESHOOTING.md): read when layout, navigation or visuals misbehave, or to debug a menu live.

RocketLib's own example menus are in [RocketLib/Menus/Tests](https://github.com/Gorzontrok/RocketLib/tree/main/RocketLib/Menus/Tests); they appear in the main menu and MOD OPTIONS when "RocketLib Debugging" is on in RocketLib's UMM settings.
