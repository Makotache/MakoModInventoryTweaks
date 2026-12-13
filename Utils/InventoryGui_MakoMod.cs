using CPCS.Linq.System;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using static ItemDrop;
using TMPro;
using MakoModInventoryTweaks.Patch.Valheim;

namespace MakoModInventoryTweaks
{
    public static class InventoryGui_MakoMod
    {
        private readonly static FieldInfo field_m_dragAmount = AccessTools.Field(typeof(InventoryGui), "m_dragAmount");
        private readonly static FieldInfo field_m_dragGo = AccessTools.Field(typeof(InventoryGui), "m_dragGo");
        private readonly static FieldInfo field_m_dragInventory = AccessTools.Field(typeof(InventoryGui), "m_dragInventory");
        private readonly static FieldInfo field_m_dragItem = AccessTools.Field(typeof(InventoryGui), "m_dragItem");

        public static int m_dragAmount
        {
            get => (int)field_m_dragAmount.GetValue(InventoryGui.instance);
            set => field_m_dragAmount.SetValue(InventoryGui.instance, value);
        }

        public static GameObject m_dragGo
        {
            get => (GameObject)field_m_dragGo.GetValue(InventoryGui.instance);
			set => field_m_dragGo.SetValue(InventoryGui.instance, value);
        }

        public static Inventory m_dragInventory
        {
			get => (Inventory)field_m_dragInventory.GetValue(InventoryGui.instance);
			set => field_m_dragInventory.SetValue(InventoryGui.instance, value);
        }

        public static ItemData m_dragItem
        {
			get => (ItemData)field_m_dragItem.GetValue(InventoryGui.instance);
			set => field_m_dragItem.SetValue(InventoryGui.instance, value);
        }

        public static bool IsNull() => m_dragGo == null;

        public static bool IsQuestItem() => m_dragGo != null && m_dragItem.m_shared.m_questItem;

        public static void DragItemAmount(int dragAmount)
        {
            Transform t_dragGo = m_dragGo.transform;

            Image icon = t_dragGo.Find("icon").GetComponent<Image>();
			TMP_Text name = t_dragGo.Find("name").GetComponent<TMP_Text>();
			TMP_Text amount = t_dragGo.Find("amount").GetComponent<TMP_Text>();

            icon.sprite = m_dragItem.GetIcon();
            name.text = m_dragItem.m_shared.m_name;
            amount.text = (dragAmount > 1) ? dragAmount + "" : "";
            m_dragAmount = dragAmount;
        }

        public static void RemoveItem()
        {
            if(m_dragInventory.ContainsItem(m_dragItem))
            { m_dragInventory.RemoveItem(m_dragItem); }
            DisableDrag();
        }

        public static void DisableDrag() => InventoryGui.instance.SetupDragItem(null, null, 1);

        public static void CreateMoveItemEffect(MonoBehaviour monoPosition) =>
            InventoryGui.instance.m_moveItemEffects.Create(monoPosition.transform.position, Quaternion.identity);
    }
}
