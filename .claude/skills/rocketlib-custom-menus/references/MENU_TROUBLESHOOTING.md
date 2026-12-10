# RocketLib Menu Troubleshooting

## Layout

- **Fill children get zero size**: Fill children split what padding, spacing and every Fixed, Percentage and Auto sibling leave along the axis; when nothing is left each gets 0 (or its `MinSize`). Shrink the fixed content or spacing, or give the container more room.
- **Highlight is the wrong size**: it scales to the element's `ActualSize`, so a Fill button in a grid gets a whole-cell highlight. Use `SizeMode.Fixed`.
- **Text too small or large**: `FontSize` is in world units; see the sizes under Elements in [MENU_API_REFERENCE.md](MENU_API_REFERENCE.md).
- **Sizes read from the camera come out up to twice too large in the main menu**: `ZoomInCamera.Start` doubles the main menu camera's orthographic size of 160 and eases it back over the next frames, so code reading it in the `Start` or `OnEnable` of an object created as the menu scene starts gets up to twice the size. FlexMenu containers already use the settled size; in your own code, use 160.

## Navigation

Explicit `NavigateUp`/`Down`/`Left`/`Right` overrides win and are one-way: set both directions. Otherwise navigation scores candidates within about 78° of the input (dot product > 0.2) by `distance * (1 + angle)`, lowest winning; with none, it wraps, scoring the opposite direction by `(1 + angle) / distance`, which favors far, well-aligned elements.

- **Up/down skips to the wrong element**: elements far apart horizontally score unexpectedly. Reduce the horizontal offset (center the back button instead of right-aligning it) or set overrides.
- **Wrap lands somewhere unexpected**, such as a bottom back button instead of grid items: set overrides for the wrap case.
- **Left/right moves to an unrelated element**: one mostly above or below that barely passes the 0.2 filter. Reposition it or set overrides.

## Debugging

`EnableDebugOutput = true` (in the constructor) makes each vertical and horizontal container log its space.

With the [Unity Inspector MCP server](https://github.com/Broforce-Modding/unity-inspector-mcp), the `menu-tweaker` script edits the open menu's elements live (properties: `Width`, `Height`, `FontSize`, `Text`, `Padding`, `Spacing`, `WidthMode`, `HeightMode`, `Visible`):

```
execute_script menu-tweaker elementName=*                              // list elements
execute_script menu-tweaker elementName=BackButton Width=85 FontSize=5 // change one
execute_script menu-tweaker type=ActionButton FontSize=5               // all buttons
execute_script menu-tweaker elementName=Item* FontSize=6               // wildcard
```

and `execute_code` reads actual positions:

```csharp
string.Join("\n", RocketLib.Menus.Core.FlexMenu.activeMenu.RootContainer
    .GetFocusableElements()
    .Select(e => string.Format("{0}: Pos=({1},{2})", e.Name, e.ActualPosition.x, e.ActualPosition.y))
    .ToArray())
```
