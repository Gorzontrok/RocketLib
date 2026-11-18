using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Reflection.Emit;
using HarmonyLib;
using Localisation;
using UnityEngine;

namespace RocketLib.Menus.Core
{
    /// <summary>
    /// Central registry for managing menu registrations and menu item injections
    /// </summary>
    public static class MenuRegistry
    {
        // Single storage for all registrations
        private static readonly Dictionary<string, MenuRegistration> registeredMenus = new Dictionary<string, MenuRegistration>();
        private static readonly Dictionary<string, Action<Menu>> menuActions = new Dictionary<string, Action<Menu>>();
        private static readonly Dictionary<Type, List<FieldInfo>> awakeIndexFields = new Dictionary<Type, List<FieldInfo>>();

        /// <summary>
        /// Register a custom action (no menu, just code to run)
        /// </summary>
        public static void RegisterAction(
            string displayText,
            Action<Menu> onSelect,
            TargetMenu targetMenu = TargetMenu.MainMenu,
            PositionMode position = PositionMode.Auto,
            string positionReference = null,
            int priority = 100,
            Func<Menu, bool> isVisible = null)
        {
            MenuRegistration registration = new MenuRegistration(displayText, targetMenu)
            {
                Kind = MenuKind.Action,
                OnSelect = onSelect,
                Position = position,
                PositionReference = positionReference,
                Priority = priority,
                IsVisible = isVisible,
                ModName = GetModName(onSelect ?? (Delegate)isVisible)
            };

            registeredMenus[registration.MenuId] = registration;
        }

        /// <summary>
        /// Register any menu type by class
        /// </summary>
        public static void RegisterMenu<T>(
            string displayText,
            TargetMenu targetMenu = TargetMenu.MainMenu,
            PositionMode position = PositionMode.Auto,
            string positionReference = null,
            int priority = 100,
            Func<Menu, bool> isVisible = null) where T : class, new()
        {
            MenuRegistration registration = new MenuRegistration(displayText, targetMenu)
            {
                MenuType = typeof(T),
                Kind = typeof(Vanilla.BaseCustomMenu).IsAssignableFrom(typeof(T)) ? MenuKind.BaseCustom : MenuKind.Flex,
                Position = position,
                PositionReference = positionReference,
                Priority = priority,
                IsVisible = isVisible,
                ModName = typeof(T).Assembly.GetName().Name
            };

            registeredMenus[registration.MenuId] = registration;
        }

        /// <summary>
        /// Register any menu type by instance; the instance is used until it is destroyed with its scene, and later opens create a new menu of its type
        /// </summary>
        public static void RegisterMenu(
            object menuInstance,
            string displayText,
            TargetMenu targetMenu = TargetMenu.MainMenu,
            PositionMode position = PositionMode.Auto,
            string positionReference = null,
            int priority = 100,
            Func<Menu, bool> isVisible = null)
        {
            MenuRegistration registration = new MenuRegistration(displayText, targetMenu)
            {
                MenuType = menuInstance.GetType(),
                Position = position,
                PositionReference = positionReference,
                Priority = priority,
                IsVisible = isVisible,
                ModName = menuInstance.GetType().Assembly.GetName().Name
            };

            // Only BaseCustomMenu supports instances
            if (menuInstance is Vanilla.BaseCustomMenu customMenu)
            {
                registration.Kind = MenuKind.BaseCustom;
                registration.CustomInstance = customMenu;
            }
            else if (menuInstance is FlexMenu)
            {
                throw new NotSupportedException("FlexMenu doesn't support instance registration. Use RegisterMenu<T>() instead.");
            }
            else
            {
                throw new ArgumentException($"Unknown menu type: {menuInstance.GetType()}");
            }

            registeredMenus[registration.MenuId] = registration;
        }

        private static string GetModName(Delegate callback)
        {
            return callback?.Method.DeclaringType?.Assembly.GetName().Name ?? "an unknown mod";
        }

        /// <summary>
        /// Get all registrations for a specific target menu
        /// </summary>
        public static IEnumerable<MenuRegistration> GetMenusForTarget(TargetMenu targetMenu)
        {
            return registeredMenus.Values.Where(r => r.TargetMenu == targetMenu);
        }

        internal static List<MenuRegistration> GetVisibleUniqueMenus(TargetMenu targetMenu, Menu menu, IEnumerable<string> takenTexts = null)
        {
            Dictionary<string, MenuRegistration> textOwners = new Dictionary<string, MenuRegistration>(StringComparer.InvariantCultureIgnoreCase);
            foreach (string text in (takenTexts ?? Enumerable.Empty<string>()).Where(text => text != null))
            {
                textOwners[text] = null;
            }

            List<MenuRegistration> visible = new List<MenuRegistration>();
            foreach (MenuRegistration registration in registeredMenus.Values.Where(r => r.TargetMenu == targetMenu && r.IsVisibleFrom(menu)))
            {
                if (textOwners.TryGetValue(registration.DisplayText, out MenuRegistration owner))
                {
                    registration.WarnDuplicateText(owner);
                    continue;
                }

                textOwners[registration.DisplayText] = registration;
                visible.Add(registration);
            }
            return visible;
        }

        /// <summary>
        /// Inject registered items into a game menu
        /// </summary>
        public static void InjectMenuItems(Menu menu)
        {
            if (menu == null)
            {
                return;
            }

            TargetMenu? targetType = GetTargetMenuType(menu);
            if (!targetType.HasValue)
            {
                return;
            }

            MenuBarItem[] gameItems = GetGameItems(menu);
            List<MenuBarItem> newItems = new List<MenuBarItem>(gameItems);

            foreach (MenuRegistration registration in GetItemsToInject(targetType.Value, menu, gameItems))
            {
                // Get appropriate font size from parent menu
                float itemSize = 3f; // Default
                if (gameItems.Length > 0)
                {
                    itemSize = gameItems[0].size; // Use existing menu's font size
                }

                MenuBarItem menuItem = new MenuBarItem
                {
                    name = registration.DisplayText,
                    invokeMethod = $"RocketLib_{registration.MenuId}",
                    size = itemSize,
                    color = Color.white
                };

                int insertPos = DetermineInsertPosition(newItems, registration);

                if (insertPos >= 0 && insertPos < newItems.Count)
                {
                    newItems.Insert(insertPos, menuItem);
                }
                else
                {
                    newItems.Add(menuItem);
                }

                // Register the action for this menu item
                RegisterMenuAction(menu, menuItem.invokeMethod, registration);
            }

            menu.MasterItems = newItems.ToArray();
        }

        internal static bool IsInjectedItem(MenuBarItem item)
        {
            return item != null && item.invokeMethod != null && item.invokeMethod.StartsWith("RocketLib_");
        }

        private static MenuBarItem[] GetGameItems(Menu menu)
        {
            return (menu.MasterItems ?? new MenuBarItem[0]).Where(item => !IsInjectedItem(item)).ToArray();
        }

        private static List<MenuRegistration> GetItemsToInject(TargetMenu targetMenu, Menu menu, MenuBarItem[] gameItems)
        {
            return GetVisibleUniqueMenus(targetMenu, menu, gameItems.Select(existing => existing.name))
                .OrderBy(r => r.Priority)
                .ThenBy(r => r.Position == PositionMode.End ? int.MaxValue : 0)
                .ToList();
        }

        internal static void RefreshInjectedItems(Menu menu)
        {
            TargetMenu? targetMenu = GetTargetMenuType(menu);
            if (!targetMenu.HasValue || !menu.isActiveAndEnabled || menu.MasterItems == null
                || Traverse.Create(menu).Field<Localisation.MenuBarItemUI[]>("items").Value == null)
            {
                return;
            }

            MenuBarItem[] gameItems = GetGameItems(menu);
            HashSet<string> shown = new HashSet<string>(menu.MasterItems.Where(IsInjectedItem).Select(item => item.invokeMethod));
            List<string> visible = GetItemsToInject(targetMenu.Value, menu, gameItems).Select(r => $"RocketLib_{r.MenuId}").ToList();
            if (shown.SetEquals(visible))
            {
                return;
            }

            if (menu is PauseMenu pauseMenu)
            {
                pauseMenu.HandlegamePausedChangedEvent(true);
                return;
            }

            if (menu is OptionsMenu)
            {
                RebuildOptionsMenu(menu, typeof(OptionsMenu));
                return;
            }

            if (menu is InGameOptionsMenu)
            {
                RebuildOptionsMenu(menu, typeof(InGameOptionsMenu));
                return;
            }

            // MainMenu.SetupItems adds its items to masterItems on every call, so start again from the items Menu.Awake starts from
            string selected = menu.GetSelectedItem()?.name;
            menu.MasterItems = menu.desktopItems != null && menu.desktopItems.Length > 0 ? menu.desktopItems : menu.itemNames;
            menu.InstantiateItems();
            int selectedIndex = Array.FindIndex(menu.MasterItems, item => item.name == selected);
            Traverse.Create(menu).Field("highlightIndex").SetValue(Mathf.Max(selectedIndex, 0));
        }

        private static void RebuildOptionsMenu(Menu menu, Type menuType)
        {
            List<FieldInfo> indexFields = GetAwakeIndexFields(menuType);
            if (indexFields.Count == 0)
            {
                RocketMain.Logger.Warning($"Found no item indices in {menuType.Name}.Awake, so its items were not rebuilt");
                return;
            }

            Traverse traverse = Traverse.Create(menu);
            bool subscribed = HasTextChangedHandlers(menu, traverse.Field<MenuBarItemUI[]>("items").Value);
            string selected = menu.GetSelectedItem()?.name;
            Dictionary<FieldInfo, string> indexedNames = indexFields.ToDictionary(field => field, field => GetItemName(menu, (int)field.GetValue(menu)));

            menu.InstantiateItems();

            foreach (KeyValuePair<FieldInfo, string> indexedName in indexedNames.Where(pair => pair.Value != null))
            {
                indexedName.Key.SetValue(menu, traverse.Method("FindIndexOf", indexedName.Value).GetValue<int>());
            }
            int selectedIndex = Array.FindIndex(menu.MasterItems, item => item.name == selected);
            traverse.Field("highlightIndex").SetValue(Mathf.Max(selectedIndex, 0));

            if (subscribed)
            {
                traverse.Method("SubscribeToTextChanged").GetValue();
            }
            traverse.Method("UpdateMenuText").GetValue();
        }

        private static List<FieldInfo> GetAwakeIndexFields(Type menuType)
        {
            if (!awakeIndexFields.TryGetValue(menuType, out List<FieldInfo> fields))
            {
                MethodInfo findIndexOf = AccessTools.Method(typeof(Menu), "FindIndexOf");
                List<CodeInstruction> instructions = PatchProcessor.GetOriginalInstructions(AccessTools.DeclaredMethod(menuType, "Awake"));
                fields = instructions
                    .Where((instruction, i) => i > 0 && instruction.opcode == OpCodes.Stfld && instructions[i - 1].Calls(findIndexOf))
                    .Select(instruction => (FieldInfo)instruction.operand)
                    .ToList();
                awakeIndexFields[menuType] = fields;
            }
            return fields;
        }

        private static string GetItemName(Menu menu, int index)
        {
            return index >= 0 && index < menu.MasterItems.Length ? menu.MasterItems[index].name : null;
        }

        private static bool HasTextChangedHandlers(Menu menu, MenuBarItemUI[] items)
        {
            return items
                .Where(item => item != null)
                .Select(item => item.GetComponent<LocalisedMenuItem>())
                .Where(localized => localized != null)
                .Select(localized => Traverse.Create(localized).Field<Action>("postLanguageChange").Value)
                .Any(handlers => handlers != null && handlers.GetInvocationList().Any(handler => ReferenceEquals(handler.Target, menu)));
        }

        /// <summary>
        /// Determine the insertion position for a menu item based on positioning settings
        /// </summary>
        private static int DetermineInsertPosition(List<MenuBarItem> items, MenuRegistration registration)
        {
            switch (registration.Position)
            {
                case PositionMode.Before:
                    if (!string.IsNullOrEmpty(registration.PositionReference))
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (items[i].name.Equals(registration.PositionReference, StringComparison.OrdinalIgnoreCase))
                            {
                                return i;
                            }
                        }
                    }
                    return -1;

                case PositionMode.After:
                    if (!string.IsNullOrEmpty(registration.PositionReference))
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (items[i].name.Equals(registration.PositionReference, StringComparison.OrdinalIgnoreCase))
                            {
                                return i + 1;
                            }
                        }
                    }
                    return -1;

                case PositionMode.End:
                    return -1;

                case PositionMode.Auto:
                default:
                    if (registration.TargetMenu == TargetMenu.MainMenu)
                    {
                        for (int i = 0; i < items.Count; i++)
                        {
                            if (items[i].name.Equals("OPTIONS", StringComparison.OrdinalIgnoreCase))
                            {
                                return i + 1;
                            }
                        }
                    }
                    return -1;
            }
        }

        /// <summary>
        /// Get the target menu type for a menu instance
        /// </summary>
        private static TargetMenu? GetTargetMenuType(Menu menu)
        {
            if (menu is MainMenu)
            {
                return TargetMenu.MainMenu;
            }
            if (menu is PauseMenu)
            {
                return TargetMenu.PauseMenu;
            }
            if (menu is OptionsMenu)
            {
                return TargetMenu.OptionsMenu;
            }
            if (menu is InGameOptionsMenu)
            {
                return TargetMenu.InGameOptionsMenu;
            }
            // ModOptions is handled separately
            return null;
        }

        /// <summary>
        /// Register an action to be invoked when a menu item is selected
        /// </summary>
        private static void RegisterMenuAction(Menu menu, string methodName, MenuRegistration registration)
        {
            string key = $"{menu.GetInstanceID()}_{methodName}";
            menuActions[key] = (m) => registration.Open(m);
        }

        /// <summary>
        /// Invoke a registered menu action
        /// </summary>
        public static bool InvokeMenuAction(Menu menu, string methodName)
        {
            string key = $"{menu.GetInstanceID()}_{methodName}";
            if (menuActions.TryGetValue(key, out Action<Menu> action))
            {
                action?.Invoke(menu);
                return true;
            }
            return false;
        }

        /// <summary>
        /// Clear all registrations (useful for mod unload)
        /// </summary>
        public static void ClearAll()
        {
            registeredMenus.Clear();
            menuActions.Clear();
        }
    }
}
