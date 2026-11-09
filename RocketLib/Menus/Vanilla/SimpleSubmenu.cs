using System;
using System.Collections.Generic;
using RocketLib.Menus.Core;
using UnityEngine;

namespace RocketLib.Menus.Vanilla
{
    /// <summary>
    /// A simple submenu that can be quickly created with just a list of items.
    /// Provides an easy way to create submenus without needing to create a custom class.
    /// </summary>
    public class SimpleSubmenu : BaseCustomMenu
    {
        private string menuName;
        private List<KeyValuePair<string, Action>> entries;

        /// <summary>
        /// Gets the display title for this menu
        /// </summary>
        public override string MenuTitle => menuName;

        /// <summary>
        /// Open a submenu over <paramref name="parent" /> with one item per entry, or log an error and return null when <paramref name="parent" /> is not an open game menu.
        /// </summary>
        /// <param name="parent">The menu to open over and return to on Back</param>
        /// <param name="name">Menu display name</param>
        /// <param name="items">Item names and the actions they run, in display order. A null action on an item named Back or Return closes the submenu; without such an item a BACK item is added.</param>
        /// <returns>The opened SimpleSubmenu, or null</returns>
        public static SimpleSubmenu Create(Menu parent, string name, Dictionary<string, Action> items)
        {
            if (string.IsNullOrEmpty(name))
            {
                throw new ArgumentNullException("name");
            }
            if (items == null)
            {
                throw new ArgumentNullException("items");
            }
            if (parent == null || parent.textPrefab == null)
            {
                RocketMain.Logger.Error($"[SimpleSubmenu] Can't open '{name}': it must open over a game menu that is in the scene");
                return null;
            }

            SimpleSubmenu menu = (SimpleSubmenu)MenuInstanceCache.GetOrCreate(Guid.NewGuid().ToString(), typeof(SimpleSubmenu), parent);
            menu.menuName = name;
            menu.entries = new List<KeyValuePair<string, Action>>(items);
            MenuInstanceCache.Open(menu, parent);
            return menu;
        }

        /// <summary>
        /// Set up the menu items for this menu.
        /// Converts the dictionary items to MenuBarItems.
        /// </summary>
        protected override void SetupMenuItems()
        {
            List<MenuBarItem> itemList = new List<MenuBarItem>();
            bool hasBackItem = false;

            foreach (KeyValuePair<string, Action> entry in entries)
            {
                itemList.Add(new MenuBarItem
                {
                    name = entry.Key,
                    size = GetParentFontSize(),
                    color = Color.white,
                    invokeMethod = nameof(RunSelectedEntry)
                });
                hasBackItem |= IsBackName(entry.Key);
            }

            if (!hasBackItem)
            {
                itemList.Add(new MenuBarItem
                {
                    name = "BACK",
                    invokeMethod = nameof(OnMenuClosed),
                    size = GetParentFontSize(),
                    color = Color.white
                });
            }

            masterItems = itemList.ToArray();
        }

        private static bool IsBackName(string itemName)
        {
            return itemName.Equals("Back", StringComparison.OrdinalIgnoreCase) || itemName.Equals("Return", StringComparison.OrdinalIgnoreCase);
        }

        // Entry items come first in masterItems, so the highlighted index is the entry's index
        private void RunSelectedEntry()
        {
            KeyValuePair<string, Action> entry = entries[highlightIndex];
            if (entry.Value == null)
            {
                if (IsBackName(entry.Key))
                {
                    OnMenuClosed();
                }
                return;
            }

            try
            {
                entry.Value();
            }
            catch (Exception ex)
            {
                RocketMain.Logger.Error($"[SimpleSubmenu] Error invoking action for '{entry.Key}': {ex}");
            }
        }

        /// <summary>
        /// Return to the parent menu and destroy this submenu.
        /// </summary>
        public override void OnMenuClosed()
        {
            base.OnMenuClosed();
            Destroy(gameObject);
        }
    }
}
