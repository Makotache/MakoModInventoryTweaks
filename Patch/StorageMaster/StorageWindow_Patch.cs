using HarmonyLib;
using System;
using System.Collections;
using System.Collections.Generic;
using System.Reflection;

namespace MakoModInventoryTweaks.Patch.StorageMaster
{
    public static class StorageWindow_Patch
    {
        private static PropertyInfo property_StorageWindow_IsOpen;
        private static PropertyInfo ready;
        private static FieldInfo chest, grid, originalCard;
        private static MethodInfo release;
        private static readonly FieldInfo view = AccessTools.Field(typeof(Container), "m_nview");

        public static void Load(Harmony harmony, Assembly compatibility)
        {
            Type type_StorageWindow = AccessTools.TypeByName("StorageMaster.UI.StorageWindow");

            property_StorageWindow_IsOpen = AccessTools.Property(type_StorageWindow, "IsOpen");
            ready = AccessTools.Property(type_StorageWindow, "Ready");
            Type card = AccessTools.Inner(type_StorageWindow, "Card");
            chest = AccessTools.Field(card, "Chest");
            grid = AccessTools.Field(card, "Grid");
            harmony.Patch(AccessTools.Method(type_StorageWindow, "Close"),
                postfix: new HarmonyMethod(typeof(InventoryFeatures), nameof(InventoryFeatures.ForgetQuickMoveTarget)));

            Type wrapper = compatibility.GetType("MakoMod_InventoryTweaks_StorageMaster_Compat.Patch.StorageMaster.StorageWindow_Patch");
            originalCard = AccessTools.Field(AccessTools.Inner(wrapper, "Card"), "original");
            release = AccessTools.Method(type_StorageWindow, "Release");
            harmony.Patch(AccessTools.Method(wrapper, "Release"),
                prefix: new HarmonyMethod(typeof(StorageWindow_Patch), nameof(ReleaseCard)));
        }

        private static bool ReleaseCard(object __0)
        {
            release.Invoke(null, new[] { originalCard.GetValue(__0) });
            return false;
        }

        public static bool IsOpen => property_StorageWindow_IsOpen?.GetValue(null) is true;

        public static IEnumerable<Inventory> QuickMoveTargets()
        {
            if (!(ready?.GetValue(null) is IEnumerable cards)) yield break;

            foreach (object card in cards)
            {
                var container = chest?.GetValue(card) as Container;
                var slots = grid?.GetValue(card) as InventoryGrid;
                if (container == null || slots == null || !slots.isActiveAndEnabled) continue;

                var network = view?.GetValue(container) as ZNetView;
                if (network == null || !network.IsValid() || !network.IsOwner()) continue;

                Inventory inventory = container.GetInventory();
                if (inventory != null && inventory == slots.GetInventory()) yield return inventory;
            }
        }
    }
}
