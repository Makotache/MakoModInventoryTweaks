using CPCS.Linq.System;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using static ItemDrop;

namespace MakoModInventoryTweaks.Patch.Valheim
{
    public static class Inventory_Patch
    {
        public static bool realTopFirstValue = false;


        [HarmonyPatch(typeof(Inventory), "TopFirst", new Type[] { typeof(ItemData) })]
        [HarmonyPostfix]
        private static void TopFirst(ItemData item, ref bool __result)
        { realTopFirstValue = __result; }

        private static bool FindSlotWidthPart(Inventory inv, int y, out Vector2i result)
        {
            for (int x = 0; x < inv.GetWidth(); x++)
            {
                if (inv.GetItemAt(x, y) == null)
                {
                    result = new Vector2i(x, y);
                    return true;
                }
            }
            result = CPCS_MakoModIT.NullVector2i;
            return false;
        }


        [HarmonyPatch(typeof(Inventory), "FindEmptySlot", new Type[] { typeof(bool) })]
        [HarmonyPrefix]
        private static bool FindEmptySlot(ref bool topFirst, ref Vector2i __result, Inventory __instance)
        {
            if (Makonfigs.forceItemIsEquipmentsIsEnable)
            { topFirst = realTopFirstValue; }

            bool isEquipment = topFirst;

            int defaultHeight = 0;

            //si c'est l'inventaire du joueur
            //et soit que rien ne doit etre dans la hotbar
            //et soit c'est EquipmentOnly ET que c'est pas un equipement
            if (Player.m_localPlayer != null && __instance.IsPlayerInstance() &&
                (
                    Makonfigs.pickupIntoHotbar == PickupIntoHotbar.None ||
                    Makonfigs.pickupIntoHotbar == PickupIntoHotbar.EquipmentOnly && !isEquipment
                )
            )
            { defaultHeight = 1; }

            if (Makonfigs.quickMoveAtToLeftIsEnable)
            { topFirst = true; }


            int y = topFirst ? defaultHeight : __instance.GetHeight() - 1;
            while (topFirst && y < __instance.GetHeight() || !topFirst && y >= defaultHeight)
            {
                if (FindSlotWidthPart(__instance, y, out __result))
                { return false; }

                if (topFirst)
                { y++; }
                else
                { y--; }
            }

            //si les slots de l'inventaire sont remplis
            //alors on regarde si on peux remplir la hotbar
            if (FindSlotWidthPart(__instance, 0, out __result))
            { return false; }

            __result = new Vector2i(-1, -1);
            return false;
        }


        // ====== ====== Récupérations des méthodes ====== ======


        //méthodes
        public static MethodInfo method_Inventory_Changed { get; set; } = AccessTools.Method(typeof(Inventory), "Changed", new Type[] { typeof(bool), typeof(bool) });
        public static MethodInfo method_Inventory_UpdateTotalWeight { get; set; } = AccessTools.Method(typeof(Inventory), "UpdateTotalWeight");


        //champs
        private static FieldInfo field_Inventory_m_inventory = AccessTools.Field(typeof(Inventory), "m_inventory");


        #region méthodes récupéré
        public static void UpdateTotalWeight(this Inventory instance) =>

            method_Inventory_UpdateTotalWeight.Invoke(instance);

        public static List<ItemData> GetItemsListOfInventory(this Inventory inventory) =>
            (List<ItemData>)field_Inventory_m_inventory.GetValue(inventory);

        public static void Changed(this Inventory instance, bool success = false, bool cheatedStateChanged = false) =>
            method_Inventory_Changed.Invoke(instance, success, cheatedStateChanged);
        #endregion
    }
}
