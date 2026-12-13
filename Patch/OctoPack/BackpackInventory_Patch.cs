using CPCS.Linq.Collections;
using CPCS.Linq.System;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using MakoModInventoryTweaks.Patch.Valheim;

namespace MakoModInventoryTweaks.Patch.OctoPack
{
    public static class BackpackInventory_Patch
    {
        private static MethodInfo method_BackpackInventory_Active;
        private static MethodInfo method_BackpackInventory_Valid;

        private static FieldInfo m_colliders;
        private static FieldInfo m_enableAutoPickup;
        private static FieldInfo m_autoPickupMask;

        public static void Load(Harmony harmony)
        {
            Type type_BackpackInventory = AccessTools.TypeByName("OctoPack.BackpackInventory");
            Type type_State = AccessTools.Inner(type_BackpackInventory, "State");


            harmony.Patch(
                AccessTools.Method(type_BackpackInventory, "FindSlot", new[] { typeof(Inventory), typeof(bool) }),
                prefix: new HarmonyMethod(AccessTools.Method(
                    typeof(BackpackInventory_Patch),
                    nameof(FindSlot))
                )
            );


            method_BackpackInventory_Active = AccessTools.Method(type_BackpackInventory, "Active",
                new[] { typeof(Inventory), type_State.MakeByRefType() }
            );

            method_BackpackInventory_Valid = AccessTools.Method(type_BackpackInventory, "Valid",
                new[] { typeof(Inventory), type_State, typeof(int), typeof(int) }
            );


            //Backpack
            harmony.Patch(
                AccessTools.Method(typeof(Player), "AutoPickup"),
                prefix: new HarmonyMethod(AccessTools.Method(
                    typeof(BackpackInventory_Patch),
                    nameof(AutoPickup))
                )
            );

            harmony.Patch(
                AccessTools.Method(typeof(InventoryGui), "UpdateInventoryWeight", new[] { typeof(Player) }),
                prefix: new HarmonyMethod(AccessTools.Method(
                    typeof(BackpackInventory_Patch),
                    nameof(UpdateInventoryWeight))
                )
            );

            m_colliders = AccessTools.Field(typeof(Player), "m_colliders");
            m_enableAutoPickup = AccessTools.Field(typeof(Player), "m_enableAutoPickup");
            m_autoPickupMask = AccessTools.Field(typeof(Player), "m_autoPickupMask");
        }


        private static bool Active(Inventory inv, out object s)
        {
            object[] args = { inv, null };

            bool result = (bool)method_BackpackInventory_Active.Invoke(null, args);

            s = args[1];

            return result;
        }

        private static bool Valid(Inventory inv, object s, int x, int y)
        {
            return (bool)method_BackpackInventory_Valid.Invoke(null, inv, s, x, y);
        }


        private static bool FindSlotWidthPart(Inventory inv, int y, object s, out object result)
        {
            for (int x = 0; x < inv.GetWidth(); x++)
            {
                if (Valid(inv, s, x, y) && inv.GetItemAt(x, y) == null)
                {
                    result = new Vector2i(x, y);
                    return true;
                }
            }
            result = null;
            return false;
        }

        private static bool FindSlot(Inventory inv, bool topFirst, ref object __result)
        {
            if (!Active(inv, out var s))
            {
                __result = null;
                return false;
            }

            if (Makonfigs.forceItemIsEquipmentsIsEnable)
            { topFirst = Inventory_Patch.realTopFirstValue; }


            bool isEquipment = topFirst;

            int defaultHeight = 0;

            //si c'est l'inventaire du joueur
            //et soit que rien ne doit etre dans la hotbar
            //et soit c'est EquipmentOnly ET que c'est pas un equipement
            if (Player.m_localPlayer != null && inv.IsPlayerInstance() && 
                (
                    Makonfigs.pickupIntoHotbar == PickupIntoHotbar.None ||
                    Makonfigs.pickupIntoHotbar == PickupIntoHotbar.EquipmentOnly && !isEquipment
                )
            )
            { defaultHeight = 1; }

            if (Makonfigs.quickMoveAtToLeftIsEnable)
            { topFirst = true; }


            int y = topFirst ? defaultHeight : inv.GetHeight() - 1;
            while (topFirst && y < inv.GetHeight() || !topFirst && y >= defaultHeight)
            {
                if (FindSlotWidthPart(inv, y, s, out __result))
                { return false; }

                if (topFirst)
                { y++; }
                else
                { y--; }
            }

            //si les slots de l'inventaire sont remplis
            //alors on regarde si on peux remplir la hotbar
            if (FindSlotWidthPart(inv, 0, s, out __result))
            { return false; }

            __result = new Vector2i(-1, -1);
            return false;
        }

        #region fix weight
        private static Collider[] Get_m_collider(this Player player)
        {
            return (Collider[])m_colliders.GetValue(player);
        }

        private static bool Get_m_enableAutoPickup(this Player player)
        {
            return (bool)m_enableAutoPickup.GetValue(null);
        }

        private static int Get_m_autoPickupMask(this Player player)
        {
            return (int)m_autoPickupMask.GetValue(player);
        }

        private static bool AutoPickup(float dt, Player __instance)
        {
            if (__instance != Player.m_localPlayer)
            {
                return true;
            }

            if (__instance.IsTeleporting() || !__instance.Get_m_enableAutoPickup())
            {
                return false;
            }

            Collider[] m_colliders = __instance.Get_m_collider();
            Vector3 vector = __instance.transform.position + Vector3.up;

            int num = Physics.OverlapSphereNonAlloc(vector, __instance.m_autoPickupRange, m_colliders, __instance.Get_m_autoPickupMask());
            for (int i = 0; i < num; i++)
            {
                Collider val = m_colliders[i];
                if (!(UnityEngine.Object)(object)val.attachedRigidbody)
                {
                    continue;
                }
                ItemDrop component = ((Component)(object)val.attachedRigidbody).GetComponent<ItemDrop>();
                FloatingTerrainDummy floatingTerrainDummy = null;
                if (component == null && (bool)(floatingTerrainDummy = ((Component)(object)val.attachedRigidbody).gameObject.GetComponent<FloatingTerrainDummy>()) && (bool)floatingTerrainDummy && floatingTerrainDummy.m_parent != null)
                {
                    component = floatingTerrainDummy.m_parent.gameObject.GetComponent<ItemDrop>();
                }
                if (component == null || !component.m_autoPickup || component.IsPiece() || __instance.HaveUniqueKey(component.m_itemData.m_shared.m_name) || !component.GetComponent<ZNetView>().IsValid())
                {
                    continue;
                }
                if (!component.CanPickup())
                {
                    component.RequestOwn();
                }
                else
                {
                    if (component.InTar())
                    {
                        continue;
                    }
                    component.Load();
                    if (!__instance.GetInventory().CanAddItem(component.m_itemData) || component.m_itemData.GetWeight() + __instance.GetInventory().GetTotalWeight() > __instance.GetMaxCarryWeight())
                    {
                        continue;
                    }
                    float num2 = Vector3.Distance(component.transform.position, vector);
                    if (num2 > __instance.m_autoPickupRange)
                    {
                        continue;
                    }
                    if (num2 < 0.3f)
                    {
                        __instance.Pickup(component.gameObject);
                        continue;
                    }
                    Vector3 vector2 = Vector3.Normalize(vector - component.transform.position);
                    float num3 = 15f;
                    Vector3 vector3 = vector2 * num3 * dt;
                    component.transform.position += vector3;
                    if ((bool)floatingTerrainDummy)
                    {
                        floatingTerrainDummy.transform.position += vector3;
                    }
                }
            }
            return false;
        }

        private static void UpdateInventoryWeight(Player player)
        {
            InventoryGui instance = InventoryGui.instance;
            int num = Mathf.CeilToInt(player.GetInventory().GetTotalWeight());
            int num2 = Mathf.CeilToInt(player.GetMaxCarryWeight());
            if (num > num2)
            {
                if (Mathf.Sin(Time.time * 10f) > 0f)
                {
                    instance.m_weight.text = $"<color=red>{num}</color>/{num2}";
                }
                else
                {
                    instance.m_weight.text = $"{num}/{num2}";
                }
            }
            else
            {
                instance.m_weight.text = $"{num}/{num2}";
            }
        }
        #endregion

        
    }
}
