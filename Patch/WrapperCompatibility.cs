using CPCS.Linq.System;
using HarmonyLib;
using MakoModInventoryTweaks.Patch.Valheim;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using TMPro;
using UnityEngine;
using static ItemDrop;

namespace MakoModInventoryTweaks.Patch
{
    public static class WrapperCompatibility
    {
        //public static Inventory playerInventory_instance => InventoryGui.instance.m_playerGrid.GetInventory();


        //method
        //public static MethodInfo method_EAQS_Extended; //MakoModInventoryTweaks.Start()


        /*public static object Extended(this Inventory inventory)
        {
            return method_EAQS_Extended.Invoke(inventory);
        }*/

        public static void MoveItemToThisForce(this Inventory targetInventory, Inventory fromInventory, ItemData item, Vector2i pos)
        {
            if (item == null || pos == CPCS_MakoModIT.NullVector2i)
            { return; }

            targetInventory.GetItemsListOfInventory().Add(item);
            fromInventory.RemoveItem(item);

            item.m_gridPos = pos;

            targetInventory.Changed();
            fromInventory.Changed();
        }

        public static ItemData GetItemAt(this Inventory inventory, Vector2i pos) =>
            inventory.GetItemAt(pos.x, pos.y);

        public static void Drop(this ItemData item, Inventory inventory, int amount)
        {
            amount = Mathf.Clamp(amount, 0, item.m_stack);
            int stack = item.m_stack - amount;

            Player.m_localPlayer.DropItem(inventory, item, amount);

            if (InventoryGui_MakoMod.m_dragItem == item)
            {
                if (stack == 0)
                { InventoryGui_MakoMod.RemoveItem(); }
                else
                { InventoryGui_MakoMod.DragItemAmount(stack); }
            }
            else if (stack == 0)
            {
                if (inventory.ContainsItem(item))
                { inventory.RemoveItem(item); }
            }
        }

        public static string GetLocalizedName(this ItemData item) =>
            Localization.instance.Localize(item.m_shared.m_name);

        public static bool SameItemType(this ItemData item, ItemData other) =>
            other != null && item.m_shared.m_name == other.m_shared.m_name;

        public static bool IsSameType(this ItemData item, string type) =>
            item.m_shared.m_name == type;

        public static int GetSize(this Inventory inventory) =>
            inventory.GetWidth() * inventory.GetHeight();

        public static bool IsPlayerInstance(this Inventory inventory) =>
            Player.m_localPlayer.GetInventory() == inventory;

        public static bool IsPlayerInstance(this InventoryGrid grid) =>
            Player.m_localPlayer.GetInventory() == grid.GetInventory();
    }
}
