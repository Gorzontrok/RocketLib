using System;
using System.Collections.Generic;
using System.Linq;
using RocketLib.Menus.Core;
using UnityEngine;

namespace RocketLib.Menus.Vanilla
{
    /// <summary>
    /// Centralized mod options menu that dynamically shows items registered with ModOptions target
    /// </summary>
    public class ModOptionsMenu : BaseCustomMenu
    {
        public override string MenuTitle => "MOD OPTIONS";

        private static bool isRegistered = false;

        /// <summary>
        /// Register the ModOptionsMenu in main menu and pause menu
        /// Called by RocketLib initialization
        /// </summary>
        internal static void Initialize()
        {
            if (!isRegistered)
            {
                // Register in main menu with visibility check
                MenuRegistry.RegisterMenu<ModOptionsMenu>(
                    displayText: "MOD OPTIONS",
                    targetMenu: TargetMenu.MainMenu,
                    position: PositionMode.After,
                    positionReference: "OPTIONS",
                    isVisible: (menu) => HasRegisteredModOptions(menu)
                );

                // Register in pause menu with visibility check
                MenuRegistry.RegisterMenu<ModOptionsMenu>(
                    displayText: "MOD OPTIONS",
                    targetMenu: TargetMenu.PauseMenu,
                    position: PositionMode.After,
                    positionReference: "OPTIONS",
                    isVisible: (menu) => HasRegisteredModOptions(menu)
                );

                isRegistered = true;
            }
        }

        /// <summary>
        /// Check if any mods have registered options visible from the given menu
        /// </summary>
        private static bool HasRegisteredModOptions(Menu parentMenu)
        {
            return MenuRegistry.GetVisibleUniqueMenus(TargetMenu.ModOptions, parentMenu).Count > 0;
        }

        /// <summary>
        /// Dynamically builds menu items from registered mods
        /// </summary>
        protected override void SetupMenuItems()
        {
            List<MenuBarItem> itemList = new List<MenuBarItem>();

            foreach (MenuRegistration registration in GetModMenus())
            {
                // Create menu item for this mod
                MenuBarItem item = new MenuBarItem
                {
                    name = registration.DisplayText.ToUpper(),
                    size = GetParentFontSize(),
                    color = Color.white,
                    invokeMethod = $"OpenMod_{registration.MenuId}"
                };

                itemList.Add(item);

                // Register the action for this menu item
                MenuRegistration capturedReg = registration; // Capture for closure
                RegisterMenuAction(item.invokeMethod, () => capturedReg.Open(this));
            }

            // Add back button
            itemList.Add(new MenuBarItem
            {
                name = "BACK",
                invokeMethod = "OnMenuClosed",
                size = GetParentFontSize(),
                color = Color.white
            });

            masterItems = itemList.ToArray();
        }

        private List<MenuRegistration> GetModMenus()
        {
            return MenuRegistry.GetVisibleUniqueMenus(TargetMenu.ModOptions, PrevMenu)
                .OrderBy(m => m.Priority)
                .ThenBy(m => m.DisplayText)
                .ToList();
        }

        private void RefreshModItems()
        {
            if (items == null || masterItems == null)
            {
                return;
            }

            IEnumerable<string> shown = masterItems.Select(item => item.invokeMethod).Where(method => method.StartsWith("OpenMod_"));
            if (!shown.SequenceEqual(GetModMenus().Select(registration => $"OpenMod_{registration.MenuId}")))
            {
                RebuildMenuItems();
            }
        }

        public override void TransitionIn()
        {
            RefreshModItems();
            base.TransitionIn();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            RefreshModItems();
        }

        /// <summary>
        /// Register an action for a menu item
        /// </summary>
        private void RegisterMenuAction(string methodName, Action action)
        {
            // Store action in a dictionary or use reflection to create dynamic methods
            // For simplicity, we'll use a static dictionary
            if (!menuActions.ContainsKey(this))
            {
                menuActions[this] = new Dictionary<string, Action>();
            }
            menuActions[this][methodName] = action;
        }

        // Static storage for menu actions
        private static readonly Dictionary<BaseCustomMenu, Dictionary<string, Action>> menuActions =
            new Dictionary<BaseCustomMenu, Dictionary<string, Action>>();

        protected override void RunInput()
        {
            if (!activatedThisFrame && accept && !acceptPrev
                && highlightIndex < masterItems.Length
                && masterItems[highlightIndex].invokeMethod.StartsWith("OpenMod_"))
            {
                string methodName = masterItems[highlightIndex].invokeMethod;
                if (menuActions.TryGetValue(this, out Dictionary<string, Action> actions) && actions.TryGetValue(methodName, out Action action))
                {
                    action?.Invoke();
                    PlayDrumSound(1);
                    return;
                }
            }

            base.RunInput();
        }

        /// <summary>
        /// Clean up when menu is destroyed
        /// </summary>
        protected override void OnDestroy()
        {
            if (menuActions.ContainsKey(this))
            {
                menuActions.Remove(this);
            }
            base.OnDestroy();
        }
    }
}
