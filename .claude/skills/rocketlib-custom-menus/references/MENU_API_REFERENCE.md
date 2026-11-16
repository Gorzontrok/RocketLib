# RocketLib Menu API Reference

## Enums

**SizeMode**

| Value | Size |
|-------|------|
| `Fixed` | `Width`/`Height` in world units |
| `Percentage` | `Width`/`Height` as 0–100 percent of the parent's size inside its padding; in a grid, of the cell |
| `Fill` | Along a vertical or horizontal container's axis, an equal share with the other Fill siblings of what padding, spacing and non-Fill siblings leave (0 when nothing is left); across the axis, the container's width or height minus padding; in a grid, the whole cell |
| `Auto` | From content; only some elements support it |

- `HorizontalAlignment`: `Left`, `Center`, `Right`. `VerticalAlignment`: `Top`, `Center`, `Bottom`.
- `BroforceFont`: `Hudson` (default), `HudsonIcons`, `HudsonOutline`, `AkzidenzBoldCondensed`, `AkzidenzBoldCondensedHiRes`, `AkzidenzExtraBold`, `AkzidenzMedium`, `AkzidenzRegular`, `AkzidenzBold`, `Pixel04B`, `Pixel8BitWonder`, `KTypeNYC`, `AndrewFootit`, `SourceHanSans`, `Arial`.
- `ImageElement.ImageScaleMode` and `ShapeScaleMode`: `None` (original size), `Stretch`, `Fit` (uniform, inside bounds), `Fill` (uniform, covers bounds, may crop).

## LayoutElement

Base of every element and container.

| Property | Type | Default | Notes |
|----------|------|---------|-------|
| `Id` | string | GUID | read-only |
| `Name` | string | constructor arg | for `FindByName` |
| `Parent` | LayoutContainer | null | set by `AddChild` |
| `WidthMode` / `HeightMode` | SizeMode | Fill | |
| `Width` / `Height` | float | 1f | read per mode |
| `MinSize` / `MaxSize` | Vector2 | (0, 0) | `MaxSize` 0 = no limit |
| `HorizontalAlignmentOverride` / `VerticalAlignmentOverride` | nullable alignment | null | overrides the parent's alignment |
| `ActualPosition` / `ActualSize` | Vector2 | | center and size after layout |
| `IsVisible` | bool | true | renders; a hidden focusable element still takes focus and fires on accept, so also set `IsEnabled = false` or clear `IsFocusable` (a `PaginatedGridContainer` resets `IsFocusable` on its items at each page change) |
| `IsPositioned` | bool | true | takes layout space |
| `IsVisibleAndPositioned` | bool | true | sets both; focus as for `IsVisible` |
| `IsEnabled` | bool | true | responds to input |
| `IsFocusable` / `IsFocused` | bool | false | |
| `NavigateUp` / `Down` / `Left` / `Right` | LayoutElement | null | one-way navigation overrides |
| `Tag` | object | null | user data |

Search: `FindById(id)`, `FindByName(name)`, `FindByType<T>()`, `FindAllByType<T>()`.
Virtual callbacks: `OnFocusGained()`, `OnFocusLost()`, `OnActivated()`, `OnVisibilityChanged()`, `OnIsPositionedChanged()`.

## Containers

Every container adds `Children`, `Padding` (default 10f), `Spacing` (default 5f), and `AddChild(element)`, `RemoveChild(element)`, `ClearChildren()`. There is no scrolling container (use `PaginatedGridContainer`) and no slider element.

- **`VerticalLayoutContainer(name = "VerticalContainer")`**: top to bottom; `ChildHorizontalAlignment` (default Left).
- **`HorizontalLayoutContainer(name = "HorizontalContainer")`**: left to right; `ChildVerticalAlignment` (default Center).
- **`GridLayoutContainer(name = "GridContainer")`**: equal cells filled left to right, top to bottom. `Columns` (2), `Rows` (0 = `ceil(children / Columns)`), `ColumnSpacing` and `RowSpacing` (10f, independent of `Spacing`), `CellHorizontalAlignment` and `CellVerticalAlignment` (Center).
- **`PaginatedGridContainer(name = "PaginatedGridContainer")`**: `Columns` (5) × `Rows` (3) per page, `GridPadding` (15f), `GridSpacing` (10f, the space between cells), `EnableTransitions` (true), `TransitionDuration` (0.5f s), read-only `CurrentPage` (0-based) and `TotalPages`, `OnPageChanged` (`Action<int>`, new page index; also fires at the end of every `SetItems`).
  - Set `Columns`, `Rows`, `GridPadding` and `GridSpacing` before `SetItems(List<LayoutElement>)`, which builds the pages. A later `SetItems` replaces them and returns to the first page.
  - `SetParentMenu(FlexMenu)` is required: after each page change, and after `SetItems` while the menu is open, it runs the menu's `RefreshLayout()`, without which navigation stays on the previous page's items.
  - `SetNavigationButtons(prev, next)` replaces the buttons' `OnClick`, sizes them 40×30, places them at the grid's edges and hides each on the first or last page.
  - `NextPage()` and `PreviousPage()` animate; `GoToPage(index)` jumps.
  - Only the current page's `ActionButton` and `BroCard` items are focusable.
- **`AbsoluteLayoutContainer(name = "AbsoluteContainer")`**: positions relative to its center, (0, 0) being the center; children may overlap. `AddChild(element, position: new Vector2(50, -30))`, `SetChildPosition(element, Vector2)` or `(element, x, y)`.

## Elements

- **`ActionButton(name)`**: `Text` (default "Button", uppercased), `FontSize` (3f), `OnClick`. Defaults `Fixed` 200×40, focusable. Sizes the basic, grid and paginated test menus use: standard 170×30 at FontSize 5, back 85×27 at FontSize 4–5, nav arrow 40×30 at FontSize 5; grid items Fill at FontSize 5.
- **`TextElement(name)`**: `Text`, `TextColor` (white), `FontSize` (20f), `Font` (Hudson). Defaults width Fill, height Fixed 30. Those menus use titles at FontSize 9–11, height 60, and a page indicator at FontSize 4, height 20.
- **`ImageElement(name)`**: `Texture` or `ImageMaterial`, `Tint`, `ScaleMode` (Fit), `PixelsPerUnit` (1), optional `LowerLeftPixel`, `PixelDimensions` and `SpriteOffset` for a sprite region.
- **`BroCard(broName)`**: avatar, name and spawn indicator; 64×80, focusable. `BroName`, `AvatarTexture`, `IsLocked`, `IsSpawnEnabled`, `EnableDynamicTextScaling` (true; shrinks the name down to `MinimumTextScale`, 0.6), `HoverBrightnessMultiplier` (1.2), `LockedTintColor`, `EnabledSpawnColor`, `DisabledSpawnColor`, `LockedSpawnColor`, `OnClick`, `OnHover`.
- **`SpacerElement(name = "Spacer")`**: invisible, unfocusable gap; Fill on both axes by default, so give it a Fixed size for a set gap.
- **`ShapeElement(name)`**: `Sprite`, `ScaleMode` (Fit), `Tint`.

## FontManager

```csharp
FontManager.ApplyFont(TextMesh textMesh, BroforceFont font, float size)
FontManager.CalculateTextWidth(BroforceFont font, string text, float size)
FontManager.CalculateTextHeight(BroforceFont font, string text, float size, float lineSpacing = 1.0f)
FontManager.CalculateTextDimensions(BroforceFont font, string text, float size)
```

## FlexMenu

Override `InitializeContainer()`.

| Property | Default | Notes |
|----------|---------|-------|
| `EnableTransition` | false | zoom-in on open |
| `TransitionSpeed` / `TransitionDelay` | 3f / 0.5f | |
| `TransitionCurve` | null | optional `AnimationCurve` |
| `EnableDebugOutput` | false | logs layout space analysis |
| `InstanceId` | "default" | set through `Show`'s `instanceId` |
| `FocusRestoreMode` | LastSubmenuTrigger | on return from a submenu: `Default` (first element), `LastSubmenuTrigger`, `LastFocused` |
| `IsActive`, `RootContainer` | | read-only |

Set transition and debug properties in the constructor.

```csharp
FlexMenu.Show<MyMenu>(parentFlex: null, parentGame: parentMenu, instanceId: "default", skipTransition: false)
GoBack()          // to the parent
RefreshLayout()   // positions, sizes and focusable elements after a change
FlexMenu.activeMenu
```

- **`Show`** returns the existing instance for a type and `instanceId` while one exists: `Awake` and `InitializeContainer()` run once per instance, and reopening only re-enables it. A child of its parent's own type needs its own `instanceId`; without one, `Show` returns the parent itself and Back soft-locks.
- **Transitions**: with `EnableTransition`, the zoom-in plays every time the menu's GameObject is enabled, unless opened through `Show` with `skipTransition: true`. A child FlexMenu's `GoBack()` reopens its parent that way; a plain `Show` or `SetActive(true)` replays it.
- **Input**: a menu takes input during the zoom-in. Accept or cancel held when a menu opens does nothing until released.
- **Return target**: `FlexMenu.SetReturnTarget(menu)` before launching a level makes RocketLib open a menu of that type and `instanceId` instead of the main menu the next time the main menu scene starts, once. It stores only the type and `instanceId`; the level's scene load destroys the menu, so RocketLib creates a new one with the main menu as its parent, no parent FlexMenu and none of the state its opener set.
  - Set it only on a menu that builds itself from its type and `instanceId` alone, never on one its opener fills in after `Show` (a detail page); from such a page, set it on the menu that opened the page.
  - A level that ends elsewhere first (world map, next level) leaves it pending until a main menu load, so set it right before a launch that returns to the main menu and call `FlexMenu.ClearReturnTarget()` when that launch is cancelled.

## MenuRegistry

```csharp
MenuRegistry.RegisterMenu<MyMenu>(
    displayText: "MY MOD MENU",
    targetMenu: TargetMenu.MainMenu,   // MainMenu, PauseMenu, OptionsMenu (from main), InGameOptionsMenu (from pause), ModOptions; a FlexMenu takes MainMenu only
    position: PositionMode.After,      // Before, After, End, Auto (default)
    positionReference: "OPTIONS",
    priority: 100,                     // default 100
    isVisible: null                    // Func<Menu, bool>
);

MenuRegistry.RegisterAction(displayText, onSelect: (menu) => FlexMenu.Show<MyMenu>(parentGame: menu), TargetMenu.MainMenu, position, positionReference, priority, isVisible);
```

`RegisterMenu<T>` opens a `BaseCustomMenu` subclass as a vanilla-style menu and any other type through `FlexMenu.Show`.

Placement:
- `Auto` puts the item after OPTIONS in `MainMenu` and at the end elsewhere; `Before`/`After` with an unmatched reference also go to the end.
- Items insert in ascending `priority`, equal priorities in registration order (mod load order for registrations in `Load()`). Each `Before`/`After` insert lands right beside its reference, so among items sharing a reference the highest `priority` sits closest, and of equal priorities the later registration. For `End`, lower values come first.
- `ModOptions` entries sort by `priority`, lowest first, then by display text.

Item names `positionReference` matches (`^` renders as a globe icon):
- **MainMenu**, in order: `START`, `OPTIONS`, `JOIN ONLINE ^`, `LEVEL EDITOR`, `CUSTOM CAMPAIGN ^`, `VERSUS`, `EXIT GAME` (shown as EXIT).
- **PauseMenu**, in order: `RESUME GAME`, `OPTIONS`, `DROP OUT` (more than one player; not hardcore, the level editor or the world map), `KICK PLAYER` (online host with remote players; not the world map), `INVITE FRIEND` (online host on a platform that can invite), `RESTART LEVEL` (not an online client; not the world map; shown as RETURN TO EDITING in the level editor), `RETURN TO MAP` (host in a level that returns to the world map), `RETURN TO MENU`.
- **OptionsMenu**: `AUDIO OPTIONS`, `SCREENDISTORTION`, `CAMERA SHAKE`, `ALWAYS SHOW PLAYER BUBBLES`, `CLEAR UNLOCKS`, `CLEAR ARCADE PROGRESS`, `CONFIGURE CONTROLS`, `PLAYERNAME`, `GIF`, `GERMANKEYBOARD`, `DIFFICULTY`, `FULLSCREEN`, `VSYNC`, `SET RESOLUTION`, `RUMBLE`, `DAISY WHEEL`, `RESET TO DEFAULTS`, `BACK`.
- **InGameOptionsMenu**: `AUDIO OPTIONS`, `CAMERA SHAKE`, `ALWAYS SHOW PLAYER BUBBLES`, `RUMBLE`, `DAISY WHEEL`, `BACK`.
