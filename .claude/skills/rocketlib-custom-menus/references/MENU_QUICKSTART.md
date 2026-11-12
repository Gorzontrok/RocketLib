# RocketLib Menu Quick Start

`Main.mod` is the mod's `UnityModManager.ModEntry`; a BroMaker bro logs through `BMLogger` instead.

## FlexMenu

```csharp
using RocketLib.Menus.Core;
using RocketLib.Menus.Elements;
using RocketLib.Menus.Layout;

namespace YourMod.Menus
{
    public class ExampleMenu : FlexMenu
    {
        protected override void InitializeContainer()
        {
            rootContainer = new VerticalLayoutContainer
            {
                Name = "MainContainer",
                WidthMode = SizeMode.Fill,
                HeightMode = SizeMode.Fill,
                Padding = 20f,
                Spacing = 10f
            };

            rootContainer.AddChild(new TextElement("Title")
            {
                Text = "EXAMPLE MENU",
                HeightMode = SizeMode.Fixed,
                Height = 50f,
                WidthMode = SizeMode.Fill,
                FontSize = 5f
            });

            var content = new VerticalLayoutContainer("ContentContainer")
            {
                WidthMode = SizeMode.Fill,
                HeightMode = SizeMode.Fill,
                Spacing = 5f,
                Padding = 10f,
                ChildHorizontalAlignment = HorizontalAlignment.Center
            };
            rootContainer.AddChild(content);

            content.AddChild(new ActionButton("TestButton1")
            {
                Text = "FIRST BUTTON",
                WidthMode = SizeMode.Fixed,
                Width = 250f,
                HeightMode = SizeMode.Fixed,
                Height = 40f,
                OnClick = () => Main.mod.Logger.Log("Button clicked!")
            });

            var buttonBar = new HorizontalLayoutContainer("ButtonContainer")
            {
                WidthMode = SizeMode.Fill,
                HeightMode = SizeMode.Fixed,
                Height = 60f,
                ChildVerticalAlignment = VerticalAlignment.Center
            };
            buttonBar.AddChild(new ActionButton("BackButton")
            {
                Text = "BACK",
                WidthMode = SizeMode.Fixed,
                Width = 150f,
                HeightMode = SizeMode.Fixed,
                Height = 40f,
                OnClick = () => GoBack()
            });
            rootContainer.AddChild(buttonBar);
        }

        public static ExampleMenu Show(Menu parent = null) => FlexMenu.Show<ExampleMenu>(parentGame: parent);
    }
}
```

Register it with RocketLib creating the instance:

```csharp
MenuRegistry.RegisterMenu<ExampleMenu>(
    displayText: "MY MOD MENU",
    targetMenu: TargetMenu.MainMenu,
    position: PositionMode.After,
    positionReference: "OPTIONS",
    priority: 100
);
```

or opening it yourself:

```csharp
MenuRegistry.RegisterAction(
    displayText: "MY MOD MENU",
    onSelect: (parentMenu) => ExampleMenu.Show(parentMenu),
    targetMenu: TargetMenu.MainMenu,
    position: PositionMode.After,
    positionReference: "OPTIONS"
);
```

## BaseCustomMenu

```csharp
using RocketLib.Menus.Core;
using RocketLib.Menus.Vanilla;

namespace YourMod.Menus
{
    public class SettingsMenu : BaseCustomMenu
    {
        public override string MenuTitle => "MY MOD SETTINGS";

        protected override void SetupMenuItems()
        {
            AddMenuItem("OPTION 1", "SelectOption1");
            AddMenuItem("OPTION 2", "SelectOption2");
            AddMenuItem("BACK", "OnMenuClosed");
        }

        private void SelectOption1()
        {
            Main.mod.Logger.Log("Option 1 selected!");
        }

        private void SelectOption2()
        {
            Main.mod.Logger.Log("Option 2 selected!");
        }
    }
}
```

```csharp
MenuRegistry.RegisterMenu<SettingsMenu>(
    displayText: "MY MOD SETTINGS",
    targetMenu: TargetMenu.PauseMenu,
    position: PositionMode.After,
    positionReference: "RESUME GAME",
    priority: 100
);
```
