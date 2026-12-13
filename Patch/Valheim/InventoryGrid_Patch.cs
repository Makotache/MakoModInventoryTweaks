using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.WorldObject;
using HarmonyLib;
using JetBrains.Annotations;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using System.Xml.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static InventoryGrid;
using static ItemDrop;
using static MeleeWeaponTrail;
using static Version;

namespace MakoModInventoryTweaks.Patch.Valheim
{
    public static class InventoryGrid_Patch
    {
        public static void Load()
        {
            InventoryFeatures.AddGridIntoDictionary(InventoryGui.instance.m_playerGrid);
            Weight.element_rect = (RectTransform)InventoryGui.instance.m_playerGrid.m_elementPrefab.transform;
        }

        //récupération de l'instance "InventoryGrid"
        [HarmonyPatch(typeof(InventoryGrid), nameof(InventoryGrid.OnEnable))]
        [HarmonyPrefix]
        private static void InventoryGrid_OnEnable(ref InventoryGrid __instance)
        {
            $"Load InventoryGrid named : '{__instance.name}'".Log();

            //on récupère l'instances des inventoryGrids pour la gestion des items dans l'inventaire
            InventoryFeatures.AddGridIntoDictionary(__instance);
        }

        [HarmonyPatch]
        private class OnRightDown_Patch
        {
            private static MethodBase TargetMethod() => method_OnRightDown;

            private static void Prefix(UIInputHandler element, Inventory ___m_inventory, InventoryGrid __instance)
            {
                Makonfigs.lastClick = Click.Right;

                if (Makonfigs.quickMoveItemWithRightClickIsEnable &&
                    InventoryGui_MakoMod.IsNull() && !InventoryFeatures.dragMouse)
                {
                    InventoryFeatures.haveReleaseLeftClickDown = false;
                    "InventoryFeatures.haveReleaseLeftClickDown - OnRightDown".LogWarn();

                    //on execute InventoryGrid.GetButtonPos()
                    //avec en parametre 'go'
                    Vector2i buttonPos = __instance.GetButtonPos(element.gameObject);

                    ItemData itemAt = ___m_inventory.GetItemAt(buttonPos);

                    __instance.m_onSelected?.Invoke(__instance, itemAt, buttonPos, Modifier.Move);
                }
            }
        }

        [HarmonyPatch]
        private class OnLeftDown_Patch
        {
            private static MethodBase TargetMethod() => method_OnLeftDown;

            /// <summary>
            /// Permet de changer les touches pour le transfert d'item
            /// </summary>
            private static bool Prefix(UIInputHandler clickHandler, Inventory ___m_inventory, InventoryGrid __instance)
            {
                InventoryFeatures.lastInventoryDifferentInventory = __instance.GetInventory();

                Makonfigs.lastClick = Click.Left;
                bool quickMove = Input.GetKey(Makonfigs.moveKey);

                if (InventoryGui_MakoMod.IsNull() || (quickMove && !InventoryFeatures.dragMouse) ||
                    !InventoryFeatures.itemDropWhenRightDrag_dict.ContainsKey(__instance))
                {
                    GameObject go = clickHandler.gameObject;
                    InventoryFeatures.haveReleaseLeftClickDown = false;
                    "InventoryFeatures.haveReleaseLeftClickDown - OnLeftDown".LogWarn();

                    //pos item
                    Vector2i buttonPos = __instance.GetButtonPos(go);

                    ItemData itemAt = ___m_inventory.GetItemAt(buttonPos);
                    Modifier arg = Modifier.Select;


                    if (quickMove)
                    {
                        InventoryFeatures.QuickMove(__instance, itemAt);
                        return false;
                    }
                    else if (Input.GetKey(Makonfigs.splitKey))
                    { arg = Modifier.Split; }

                    __instance.m_onSelected?.Invoke(__instance, itemAt, buttonPos, arg);
                }

                return false;
            }
        }


        [HarmonyPatch(typeof(InventoryGrid), "UpdateGui", new Type[] { typeof(Player), typeof(ItemData) })]
        [HarmonyPostfix]
        /// <summary>
        /// Permet d'enlever le text pour 1 item exemple '1/50' 
        /// </summary>
        private static void UpdateGui(Player player, ItemData dragItem, InventoryGrid __instance)
        {
            if (Makonfigs.amountTextOneItemLeft != AmountTextOneItemLeft.Default)
            {
                //verification sinon il y a une faible possibilié de faire un bug de dupli ou crash, ce n'est arrivé que rarement, je n'ai pas beaucoup de retour
                Inventory inventory = __instance.GetInventory();
                if (inventory != null)
                {
                    List<ItemData> items = inventory.GetItemsListOfInventory();

                    int items_Count = items.Count;
                    for (int i = 0; i < items_Count; i++)
                    {
                        ItemData item = items[i];
                        if (item.m_shared.m_maxStackSize > 1 && item.m_stack == 1)
                        {
                            item.GetAmountText(__instance).text = Makonfigs.amountTextOneItemLeft == AmountTextOneItemLeft.JustOne ? "1" : "";
                            //element.m_amount.text = "";
                        }
                    }
                }
            }
        }

        // ====== ====== Récupérations des méthodes ====== ======


        //méthodes
        public static MethodInfo method_GetButtonPos { get; set; } = AccessTools.Method(typeof(InventoryGrid), "GetButtonPos", new Type[] { typeof(GameObject) });
        public static MethodInfo method_GetElement { get; set; } = AccessTools.Method(typeof(InventoryGrid), "GetElement", new Type[] { typeof(int), typeof(int), typeof(int) });
        public static MethodInfo method_OnLeftDown { get; set; } = AccessTools.Method(typeof(InventoryGrid), "OnLeftDown", new Type[] { typeof(UIInputHandler) });
        public static MethodInfo method_OnRightDown { get; set; } = AccessTools.Method(typeof(InventoryGrid), "OnRightDown", new Type[] { typeof(UIInputHandler) });


        //champs
        private static FieldInfo field_m_amount = AccessTools.Field(typeof(InventoryElement), "m_amount");
        private static FieldInfo field_m_width = AccessTools.Field(typeof(InventoryGrid), "m_width");
        private static FieldInfo field_m_height = AccessTools.Field(typeof(InventoryGrid), "m_height");

        #region méthodes récupéré
        public static void OnRightDown(this InventoryGrid instance, UIInputHandler element) => 
            method_OnRightDown.Invoke(instance, element);
        

        public static List<ItemData> GetItemsListOfInventory(this InventoryGrid grid) => 
            grid.GetInventory().GetItemsListOfInventory();
        

        public static Vector2i GetButtonPos(this InventoryGrid instance, GameObject go)
        {
            InventoryFeatures.lastInventoryDifferentInventory = instance.GetInventory();
            return (Vector2i)method_GetButtonPos.Invoke(instance, go);
        }

        public static int GetHeight(this InventoryGrid grid) => 
            (int)field_m_height.GetValue(grid);        


        public static int GetWidth(this InventoryGrid grid) => 
            (int)field_m_width.GetValue(grid);        


        public static TMP_Text GetAmountText(this ItemData item, InventoryGrid grid)
        {
            //utiliser la reflection pour récupéré la ref du texte
            //ceci sera le plus simple pour récupéré le
            //InventoryGrid.GetElement(int x, int y, __instance.GetWidth())
            //Element

            object element = method_GetElement.Invoke(grid, item.m_gridPos.x, item.m_gridPos.y, grid.GetWidth());
            return (TMP_Text)field_m_amount.GetValue(element);
        }
        #endregion
    }
}