using System;
using System.Collections.Generic;
using RocketLib.Menus.Vanilla;
using UnityEngine;

namespace RocketLib.Menus.Core
{
    internal static class MenuInstanceCache
    {
        private static readonly Dictionary<string, BaseCustomMenu> instances = new Dictionary<string, BaseCustomMenu>();

        public static BaseCustomMenu GetOrCreate(string menuId, Type menuType, Menu parentMenu)
        {
            if (instances.TryGetValue(menuId, out BaseCustomMenu existing) && existing != null)
            {
                return existing;
            }

            GameObject menuGO = new GameObject($"RocketLib_Menu_{menuId}");
            menuGO.transform.SetParent(parentMenu.transform.parent);
            menuGO.transform.position = parentMenu.transform.position;
            menuGO.SetActive(false);

            BaseCustomMenu menu = menuGO.AddComponent(menuType) as BaseCustomMenu;
            if (menu != null)
            {
                menu.InstanceId = menuId;
                instances[menuId] = menu;
            }

            return menu;
        }

        public static void Remove(string menuId)
        {
            instances.Remove(menuId);
        }

        public static void Open(BaseCustomMenu menu, Menu parentMenu)
        {
            menu.Initialize(parentMenu);
            parentMenu.MenuActive = false;
            menu.gameObject.SetActive(true);
            menu.MenuActive = true;
            menu.TransitionIn();
        }
    }

    /// <summary>
    /// Target menus where menu items can be injected
    /// </summary>
    public enum TargetMenu
    {
        MainMenu, // Game's main menu
        PauseMenu, // In-game pause menu
        OptionsMenu, // Options submenu (from MainMenu)
        InGameOptionsMenu, // Options submenu (from PauseMenu)
        ModOptions // Mod options submenu
    }

    /// <summary>
    /// Type of menu being registered
    /// </summary>
    public enum MenuKind
    {
        BaseCustom, // Vanilla-style menu
        Flex, // FlexMenu with layout system
        Action // Custom action (no menu, just runs code)
    }

    /// <summary>
    /// Positioning modes for menu items
    /// </summary>
    public enum PositionMode
    {
        Auto, // Find best position automatically
        Before, // Insert before the reference item
        After, // Insert after the reference item
        End // Add at the end
    }

    /// <summary>
    /// Unified menu registration that handles both menu instance and menu item
    /// </summary>
    public class MenuRegistration
    {
        // Required constructor - ensures minimum required fields
        public MenuRegistration(string displayText, TargetMenu targetMenu)
        {
            if (string.IsNullOrEmpty(displayText))
            {
                throw new ArgumentNullException(nameof(displayText));
            }

            DisplayText = displayText;
            TargetMenu = targetMenu;

            // Auto-generate ID (internal use only)
            MenuId = Guid.NewGuid().ToString();

            // Defaults
            Position = PositionMode.Auto;
            Priority = 100;
        }

        // Core identification (MenuId is internal only)
        internal string MenuId { get; }
        public string DisplayText { get; }
        public TargetMenu TargetMenu { get; }

        // Menu type information
        public MenuKind Kind { get; set; }
        public Type MenuType { get; set; }

        // Instance storage (only for BaseCustomMenu)
        public BaseCustomMenu CustomInstance { get; set; }

        // Action support (only for Action kind)
        public Action<Menu> OnSelect { get; set; }

        // Menu item placement
        public PositionMode Position { get; set; } // Ignored for ModOptions
        public string PositionReference { get; set; } // Ignored for ModOptions
        public int Priority { get; set; } // Primary for ModOptions, secondary for others

        // Visibility control
        public Func<Menu, bool> IsVisible { get; set; }

        internal string ModName { get; set; }

        private bool visibilityErrorLogged;
        private bool duplicateTextWarned;

        internal void WarnDuplicateText(MenuRegistration earlier)
        {
            if (duplicateTextWarned)
            {
                return;
            }

            duplicateTextWarned = true;
            string earlierOwner = earlier == null ? "the game's own item" : $"an item from {earlier.ModName}";
            RocketMain.Logger.Warning($"Menu item \"{DisplayText}\" from {ModName} is not shown in {TargetMenu} because {earlierOwner} already uses that text");
        }

        internal bool IsVisibleFrom(Menu menu)
        {
            if (IsVisible == null)
            {
                return true;
            }

            try
            {
                return IsVisible(menu);
            }
            catch (Exception ex)
            {
                if (!visibilityErrorLogged)
                {
                    visibilityErrorLogged = true;
                    RocketMain.Logger.Error($"Menu item \"{DisplayText}\" from {ModName} is hidden because its isVisible check threw: {ex}");
                }
                return false;
            }
        }

        /// <summary>
        /// Opens the menu or executes the action
        /// </summary>
        public void Open(Menu parentMenu)
        {
            if (Kind == MenuKind.BaseCustom)
            {
                OpenCustomMenu(parentMenu);
            }
            else if (Kind == MenuKind.Flex)
            {
                FlexMenu.Show(MenuType, parentGame: parentMenu);
            }
            else if (Kind == MenuKind.Action)
            {
                // Just run the action, no menu to open
                try
                {
                    OnSelect?.Invoke(parentMenu);
                }
                catch (Exception ex)
                {
                    RocketMain.Logger.Error($"Menu item \"{DisplayText}\" from {ModName} did nothing because its onSelect threw: {ex}");
                }
            }
        }

        private void OpenCustomMenu(Menu parentMenu)
        {
            BaseCustomMenu menuToOpen = null;

            if (CustomInstance != null)
            {
                menuToOpen = CustomInstance;
            }
            else if (MenuType != null)
            {
                menuToOpen = MenuInstanceCache.GetOrCreate(MenuId, MenuType, parentMenu);
            }

            if (menuToOpen != null)
            {
                MenuInstanceCache.Open(menuToOpen, parentMenu);
            }
            else
            {
                RocketMain.Logger.Error($"Failed to open custom menu: {DisplayText}");
            }
        }
    }
}
