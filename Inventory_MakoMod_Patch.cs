using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;

namespace MakoMod
{
    public class Inventory_MakoMod_Patch : MakoMod
    {
        //actualisation du poids
        /*[HarmonyPatch]
        private class UpdateTotalWeight
        {
            private static MethodBase TargetMethod()
            {
                return AccessTools.Method(typeof(Inventory), "UpdateTotalWeight");
            }

            /// <summary>
            /// Arondis le poids récupérer a l'entier inférieur
            /// </summary>
            private static void Postfix()
            {
                if (instance_saved)
                {
                    weight = Mathf.FloorToInt(player_instance.GetInventory().GetTotalWeight());
                }
            }
        }*/



        //[HarmonyPatch]
        /*private class AddItem
        {
            private static MethodBase TargetMethod()
            {
                Type type_class = typeof(Inventory);
                Type[] type_parameter = new Type[]
                {
                        typeof(ItemDrop.ItemData),
                        typeof(int),
                        typeof(int),
                        typeof(int)
                };
                //private void OnRightClickItem(InventoryGrid grid, ItemDrop.ItemData item, Vector2i pos)
                return AccessTools.Method(type_class, "AddItem", type_parameter);
            }


            private static bool Prefix(ref Inventory __instance, ref List<ItemDrop.ItemData> ___m_inventory,
                ref ItemDrop.ItemData item, ref int amount, ref int x, ref int y,
                ref bool __result)
            {
                amount = Mathf.Min(amount, item.m_stack);

                if (x < 0 || y < 0 || x >= __instance.GetWidth() || y >= __instance.GetHeight())
                {
                    return false;
                }

                bool flag;
                ItemDrop.ItemData itemAt = __instance.GetItemAt(x, y);

                if (itemAt != null)
                {
                    if (itemAt.m_shared.m_name != item.m_shared.m_name || (itemAt.m_shared.m_maxQuality > 1 && itemAt.m_quality != item.m_quality))
                    {
                        return false;
                    }
                    int num = itemAt.m_shared.m_maxStackSize - itemAt.m_stack;
                    if (num <= 0)
                    {
                        return false;
                    }
                    int num2 = Mathf.Min(num, amount);
                    itemAt.m_stack += num2;
                    item.m_stack -= num2;
                    flag = num2 == amount;
                }
                else
                {
                    ItemDrop.ItemData itemData = item.Clone();
                    itemData.m_stack = amount;
                    itemData.m_gridPos = new Vector2i(x, y);

                    ___m_inventory.Add(itemData);
                    item.m_stack -= amount;
                    flag = true;
                }

                __result = flag;
                return true;
            }
        }*/
    }
}
