using CPCS.Linq.Collections;
using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.WorldObject;
using HarmonyLib;
using MakoModInventoryTweaks.Patch.StorageMaster;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Linq.Expressions;
using System.Reflection;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static InventoryGrid;
using static ItemDrop;
using static UnityEngine.UI.Navigation;

namespace MakoModInventoryTweaks.Patch.Valheim
{
    public static class InventoryGui_Patch
    {
        //plus d'option lorsque l'on a un item en main lors du déplacement dans l'inventaire
        [HarmonyPatch]
        private class OnRightClickItem_Patch
        {
            private static MethodBase TargetMethod() => method_OnRightClickItem;

            /// <summary>
            /// Déposer un item 1 a 1 ou utiliser l'item viser
            /// </summary>
            /// <param name="grid">Inventaire cible</param>
            /// <returns></returns>
            private static bool Prefix(ref InventoryGrid grid, ref ItemData item, ref Vector2i pos)
            {
                //faire en sorte de pouvoir empiler les meme objets,
                //ne pas ajouter un item a l'emplacement de base
                if (Makonfigs.putOneByOneClickItemIsEnable && !InventoryGui_MakoMod.IsNull() &&
                    !(InventoryGui_MakoMod.IsQuestItem() || (item != null && item.m_shared.m_questItem)))
                {
                    InventoryFeatures.PutOneByOne(grid, item, pos);
                }
                //il ne faut pas que l'on soit en train de déplacer des items pour pouvoir utiliser les consommables
                //on ne dois pas executer ce code quand c'est une Grid de 'equipmentAndQuickSlots'
                else if (InventoryGui_MakoMod.IsNull() && item != null && Player.m_localPlayer != null)
                {
                    if (!Makonfigs.quickMoveItemWithRightClickIsEnable)
                    {
                        //on ne dois pas executer normalement "UseItem" quand la grille concerné provient
                        //de EASQ a cause du type InventoryExtensions
                        Player.m_localPlayer.UseItem(grid.GetInventory(), item, true);
                        /*if (!StaticMembers.equipmentAndQuickSlotsGrids.Contains(grid.name))
                        {
                            Player.m_localPlayer.UseItem(grid.GetInventory(), item, true);
                        }
                        else
                        {
                            StaticMembers.method_Player_UseItem.Invoke(Player.m_localPlayer, grid.GetInventory().Extended(), item, true);
                        }*/
                    }
                }

                return false;
            }
        }

        [HarmonyPatch(typeof(InventoryGui), "OnSelectedItem", new Type[] { typeof(InventoryGrid), typeof(ItemData), typeof(Vector2i), typeof(Modifier) })]
        private class OnSelectedItem_Patch
        {
            private static Vector2i lastItemPos;
            private static Inventory lastInventory;
            private static bool keepSwitchedItem;
            /// <summary>
            /// 
            /// </summary>
            /// <param name="grid"></param>
            /// <param name="item">Item sur le quel on clique</param>
            /// <param name="pos"></param>
            /// <param name="mod"></param>
            private static bool Prefix(InventoryGrid grid, ItemData item, Vector2i pos, Modifier mod)
            {
                keepSwitchedItem = Makonfigs.keepSwitchedItemIsEnable && !InventoryGui_MakoMod.IsNull() && item != null && item != InventoryGui_MakoMod.m_dragItem;
                //pour garder l'item dans le curseur le temps de l'échange d'item
                if (keepSwitchedItem)
                {
                    lastItemPos = InventoryGui_MakoMod.m_dragItem.m_gridPos;
                    lastInventory = InventoryGui_MakoMod.m_dragInventory;
                }

                //on désactive le drop avec le shift clic pour éviter de drop un item

                //si pas item de quete
                if (!(InventoryGui_MakoMod.IsQuestItem() || (item != null && item.m_shared.m_questItem)) &&
                    //si quick move avec shift
                    (Makonfigs.interChangePlayerItemsIsEnable && Input.GetKey(Makonfigs.moveKey) ||
                    //si quick move avec click droit
                    Makonfigs.quickMoveItemWithRightClickIsEnable && Input.GetMouseButton(1)) &&
                    //que l'ont n'ai pas un truc a bouger et qu'un coffre n'est pas ouvert
                    InventoryGui_MakoMod.IsNull() && !InventoryGui.instance.IsContainerOpen())
                {
                    //du coup faire un move
                    //depuis la hotbar vers l'inventaire
                    //depuis l'inventaire vers la hotbar
                    InventoryFeatures.QuickMovePlayerHotBarItem(item, pos);
                    return false;
                }

                return true;
            }

            private static void Postfix(InventoryGui __instance, InventoryGrid grid, ItemData item, Vector2i pos, Modifier mod)
            {
                //prendre en compte plusieurs inventaires
                if (keepSwitchedItem)
                {
                    Inventory inventory = lastInventory;
                    ItemData itemToKeep = inventory.GetItemAt(lastItemPos);
                    if (itemToKeep != null)
                    { __instance.SetupDragItem(itemToKeep, inventory, itemToKeep.m_stack); }
                    keepSwitchedItem = false;
                }
            }
        }

        [HarmonyPatch(typeof(InventoryGui), "OnSplitOk")]
        [HarmonyPrefix]
        private static bool OnSplitOk(ref ItemData ___m_splitItem, ref Inventory ___m_splitInventory)
        {
            InventoryGui inventoryGui = InventoryGui.instance;

            Player local_player = Player.m_localPlayer;

            if (Input.GetKey(Makonfigs.moveKey))
            {
                ItemData itemAt = ___m_splitItem;
                int amount = (int)inventoryGui.m_splitDialog.m_splitSlider.value;
                Inventory targetInventory = InventoryFeatures.GetQuickMoveTarget(___m_splitInventory, itemAt);
                if (StorageWindow_Patch.IsOpen && (targetInventory == null || !targetInventory.CanAddItem(itemAt, amount)))
                {
                    ___m_splitItem = null;
                    ___m_splitInventory = null;
                    inventoryGui.HideSplitDialog();
                    return false;
                }

                itemAt.m_stack -= amount;

                //on supprime de l'inventaire le stack original si celui-ci est a 0
                if (itemAt.m_stack <= 0)
                {
                    if (___m_splitInventory.IsPlayerInstance())
                    { local_player.UnequipItem(itemAt); }

                    ___m_splitInventory.RemoveItem(itemAt);
                }

                ItemData newItem = itemAt.Clone();
                newItem.m_stack = amount;

                Inventory fakeInventory = new Inventory("", null, 1, 1);
                fakeInventory.AddItem(newItem);

                if (targetInventory != null)
                {
                    targetInventory.AddItem(newItem);

                    InventoryGui_MakoMod.CreateMoveItemEffect(inventoryGui);
                }
                else if (local_player.DropItem(fakeInventory, newItem, newItem.m_stack))
                { InventoryGui_MakoMod.CreateMoveItemEffect(inventoryGui); }
            }
            else
            { inventoryGui.SetupDragItem(___m_splitItem, ___m_splitInventory, (int)inventoryGui.m_splitDialog.m_splitSlider.value); }

            //InventoryFeatures.lastSplitInventoryGrid_instance = null;

            ___m_splitItem = null;
            ___m_splitInventory = null;
            inventoryGui.SetIsSplitDropping(true);
            inventoryGui.HideSplitDialog();

            return false;
        }

        [HarmonyPatch]
        private class SetupDragItem_Patch
        {
            private static MethodBase TargetMethod() => method_SetupDragItem;

            private static FieldInfo fieldEaqs_InUpdateContainerCall = null;
            private static MethodInfo methodEaqs_IsOneOfPlayersInventory = null;

            private static bool Prefix(ref GameObject ___m_dragGo, ref ItemData ___m_dragItem,
                ref Inventory ___m_dragInventory, ref int ___m_dragAmount, 
                ItemData item, Inventory inventory, ref int amount)
            {
                InventoryGui InventoryGui_instance = InventoryGui.instance;
                InventoryFeatures.lastInventoryDifferentInventory = inventory;


                if (Makonfigs.dropOneItemOutOfInventoryIsEnable && Input.GetMouseButton(1))// && InventoryFeatures.GetGridAndButton() == null)
                {
                    //permet de faire drop avec clic droit en dehors de l'inventaire
                    StackTrace stackTrace = new StackTrace();
                    if (stackTrace.GetFrames().Any(frame => method_UpdateItemDrag.CompareInfoByString(frame.GetMethod())))
                    { return false; }
                }

                if (Makonfigs.equipmentAndQuickSlotsIsPresent && EquipmentAndQuickSlotsCode(item))
                { return false; }


                //savoir quel type de click (droit ou gauche)
                if ((bool)___m_dragGo && (___m_dragAmount <= 0 || Makonfigs.lastClick == Click.Left || !InventoryGui.IsVisible()))
                {
                    GameObject.Destroy(___m_dragGo);
                    ___m_dragGo = null;
                    ___m_dragItem = null;
                    ___m_dragInventory = null;
                    ___m_dragAmount = 0;
                    Makonfigs.lastClick = Click.None;
                }
                if (item != null)
                {
                    ___m_dragGo = GameObject.Instantiate(InventoryGui_instance.m_dragItemPrefab, InventoryGui_instance.transform);
                    ___m_dragItem = item;
                    ___m_dragInventory = inventory;
                    ___m_dragAmount = amount;
                    InventoryGui_MakoMod.CreateMoveItemEffect(InventoryGui_instance);
                    if (!ZInput.IsTouchActive())
                    { UITooltip.HideTooltip(); }
                }

                return false;
            }

            private static bool EquipmentAndQuickSlotsCode(ItemData item)
            {
                return false;// flag eaqs

                if (fieldEaqs_InUpdateContainerCall == null)
                {
                    Type classType = AccessTools.TypeByName("EquipmentAndQuickSlots.InventoryGui_UpdateContainer_Patch");

                    fieldEaqs_InUpdateContainerCall = AccessTools.Field(classType, "InUpdateContainerCall");
                    methodEaqs_IsOneOfPlayersInventory = AccessTools.Method(classType, "IsOneOfPlayersInventory", new Type[] { typeof(Inventory) });
                }

                int InUpdateContainerCall = (int)fieldEaqs_InUpdateContainerCall.GetValue(null);

                if (InUpdateContainerCall > 0 && item == null && InventoryGui_MakoMod.m_dragInventory != null && IsOneOfPlayersInventory(InventoryGui_MakoMod.m_dragInventory))
                { return true; }
                return false;
            }

            private static bool IsOneOfPlayersInventory(Inventory inventory) => 
                (bool) methodEaqs_IsOneOfPlayersInventory.Invoke(null, inventory);
        }


        [HarmonyPatch(typeof(InventoryGui), nameof(InventoryGui.Show))]
        [HarmonyPrefix]
        private static void Show(ref InventoryGui __instance)
        {
            "Show InventoryGui".Log();

            InventoryFeatures.lastInventoryDifferentInventory = null;
            InventoryFeatures.ClearDictionaries();
        }



        // ====== ====== Récupérations des méthodes ====== ======


        //méthodes
        public static MethodBase method_UpdateItemDrag { get; set; } = AccessTools.Method(typeof(InventoryGui), "UpdateItemDrag");
        public static MethodInfo method_OnRightClickItem { get; set; } = AccessTools.Method(typeof(InventoryGui), "OnRightClickItem", new Type[] { typeof(InventoryGrid), typeof(ItemData), typeof(Vector2i) });
        public static MethodInfo method_SetupDragItem { get; set; } = AccessTools.Method(typeof(InventoryGui), "SetupDragItem", new Type[] { typeof(ItemData), typeof(Inventory), typeof(int) });
        public static MethodInfo method_SetActiveGroup { get; set; } = AccessTools.Method(typeof(InventoryGui), "SetActiveGroup", new Type[] { typeof(UIGroupHandler), typeof(bool) });
        public static MethodInfo method_HideSplitDialog { get; set; } = AccessTools.Method(typeof(InventoryGui), "HideSplitDialog");

        //champs


        //propriété
        private static PropertyInfo property_IsSplitDropping = AccessTools.Property(typeof(InventoryGui), "IsSplitDropping");

        #region méthodes récupéré
        public static void SetIsSplitDropping(this InventoryGui gui, bool value) => 
            property_IsSplitDropping.SetValue(gui, value);

        public static void SetupDragItem(this InventoryGui instance, ItemData item, Inventory inventory, int amount) => 
            method_SetupDragItem.Invoke(instance, item, inventory, amount);

        public static void SetActiveGroup(this InventoryGui instance, UIGroupHandler group, bool playSound = true) => 
            method_SetActiveGroup.Invoke(instance, group, playSound);

        public static void HideSplitDialog(this InventoryGui instance) =>
            method_HideSplitDialog.Invoke(instance);
        #endregion

    }
}
