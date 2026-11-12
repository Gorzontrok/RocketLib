# RocketLib Menu Patterns

Property and method details are in [MENU_API_REFERENCE.md](MENU_API_REFERENCE.md). RocketLib's `GridLayoutExample` and `PaginatedGridExample` test menus are complete versions of these patterns.

## Toggle items (BaseCustomMenu)

Keep a toggled value in the mod's settings, never in a field of the menu: each scene load creates new menu instances, so a menu field resets whenever the main menu scene loads again. `Main.settings` is the mod's settings object, a UMM `ModSettings`, `XmlModSettings` or `JsonModSettings` subclass.

```csharp
public class MyModOptions : BaseCustomMenu
{
    public override string MenuTitle => "MY MOD OPTIONS";

    protected override void SetupMenuItems()
    {
        AddMenuItem($"FEATURE: {(Main.settings.featureEnabled ? "ON" : "OFF")}", "ToggleFeature");
        AddMenuItem("BACK", "OnMenuClosed");
    }

    private void ToggleFeature()
    {
        Main.settings.featureEnabled = !Main.settings.featureEnabled;
        Main.settings.Save(Main.mod);
        if (items != null && items.Length > 0)
        {
            items[0].text = $"FEATURE: {(Main.settings.featureEnabled ? "ON" : "OFF")}";
        }
    }
}
```

Because its name contains `Toggle`, `ToggleFeature` also flips on left/right input.

## Grid (FlexMenu)

Inside `InitializeContainer()`, after creating `rootContainer`:

```csharp
var grid = new GridLayoutContainer("GridContainer")
{
    WidthMode = SizeMode.Fill,
    HeightMode = SizeMode.Fill,
    Columns = 3,
    ColumnSpacing = 10f,
    RowSpacing = 10f,
    Padding = 10f
};
rootContainer.AddChild(grid);

for (int i = 1; i <= 9; i++)
{
    int index = i;
    grid.AddChild(new ActionButton($"Option{i}")
    {
        Text = $"OPTION {i}",
        WidthMode = SizeMode.Fill,
        HeightMode = SizeMode.Fill,
        OnClick = () => Main.mod.Logger.Log($"Option {index} selected!")
    });
}
```

`GridLayoutContainer` logs a warning when children exceed its capacity and an error when any render off-screen.

## Pagination (FlexMenu)

Inside `InitializeContainer()`, after creating `rootContainer`:

```csharp
paginatedGrid = new PaginatedGridContainer("PaginatedGrid")
{
    WidthMode = SizeMode.Fill,
    HeightMode = SizeMode.Fill,
    Columns = 4,
    Rows = 3,
    GridPadding = 10f,
    EnableTransitions = true,
    TransitionDuration = 0.3f
};
paginatedGrid.SetParentMenu(this);
rootContainer.AddChild(paginatedGrid);

paginatedGrid.SetNavigationButtons(new ActionButton("PrevButton") { Text = "<" }, new ActionButton("NextButton") { Text = ">" });

var items = new List<LayoutElement>();
for (int i = 1; i <= 25; i++)
{
    int index = i;
    items.Add(new ActionButton($"Item{i}")
    {
        Text = $"ITEM {i}",
        WidthMode = SizeMode.Fill,
        HeightMode = SizeMode.Fill,
        OnClick = () => Main.mod.Logger.Log($"Item {index} selected!")
    });
}
paginatedGrid.SetItems(items);

pageIndicator = new TextElement("PageIndicator")
{
    Text = $"Page {paginatedGrid.CurrentPage + 1} of {paginatedGrid.TotalPages}",
    HeightMode = SizeMode.Fixed,
    Height = 30f,
    FontSize = 3f
};
rootContainer.AddChild(pageIndicator);
paginatedGrid.OnPageChanged = (page) => pageIndicator.Text = $"Page {page + 1} of {paginatedGrid.TotalPages}";
```

`paginatedGrid` and `pageIndicator` are fields of the menu. All pages are built up front.
