using BepInEx.Configuration;
using CPCS.Linq.Collections;
using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.Engine;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using TMPro;
using UnityEngine;
using static ItemDrop;
using static UnityEngine.EventSystems.EventTrigger;
using static UnityEngine.UI.GridLayoutGroup;

namespace MakoModInventoryTweaks
{
    public static class Makonfigs
    {
        //autre
        private static ConfigEntry<bool> modIsEnabledConfig;
        private static ConfigEntry<int> nexusIDConfig;
        private static ConfigEntry<bool> loggingConfig;
        public static bool modIsEnabled => modIsEnabledConfig.Value;
        public static int nexusID => nexusIDConfig.Value;
        public static bool logging => loggingConfig.Value;

        //touches
        private static ConfigEntry<KeyCode> dropItemKeyConfig;
        private static ConfigEntry<KeyCode> gatherKeyConfig;
        private static ConfigEntry<KeyCode> moveAllItemsOfSameTypeKeyConfig;
        private static ConfigEntry<KeyCode> moveKeyConfig;
        private static ConfigEntry<KeyCode> splitKeyConfig;
        private static ConfigEntry<KeyCode> deleteKeyConfig;
        private static ConfigEntry<KeyboardShortcut> priorityTargetKeyConfig;

        public static KeyCode dropItemKey => dropItemKeyConfig.Value;
        public static KeyCode gatherKey => gatherKeyConfig.Value;
        public static KeyCode moveAllItemsOfSameTypeKey => moveAllItemsOfSameTypeKeyConfig.Value;
        public static KeyCode moveKey => moveKeyConfig.Value;
        public static KeyCode splitKey => splitKeyConfig.Value;
        public static KeyCode deleteKey => deleteKeyConfig.Value;
        public static bool priorityTargetKeyIsDown => priorityTargetKeyConfig.Value.IsDown();

        //poids
        private static ConfigEntry<bool> weightIsEnableConfig;
        private static ConfigEntry<bool> weightRoundWeightIsEnableConfig;
        private static ConfigEntry<int> weightMoreSpaceConfig;
        private static ConfigEntry<int> weightFontSizeConfig;
        private static ConfigEntry<FontStyles> weightFontStyleConfig;
        private static ConfigEntry<Color> weightColorConfig;
        public static bool weightIsEnable => weightIsEnableConfig.Value;
        public static bool weightRoundWeightIsEnable => weightRoundWeightIsEnableConfig.Value;
        public static int weightMoreSpace => weightMoreSpaceConfig.Value;
        public static int weightFontSize => weightFontSizeConfig.Value;
        public static FontStyles weightFontStyle => weightFontStyleConfig.Value;
        public static Color weightColor => weightColorConfig.Value;

        //fonctionalité de l'inventaire avec la souris
        private static ConfigEntry<bool> divideStackItemIsEnableConfig;
        private static ConfigEntry<bool> dropItemIsEnableConfig;
        private static ConfigEntry<bool> dropOneItemOutOfInventoryIsEnableConfig;
        private static ConfigEntry<bool> gatherIsEnableConfig;
        private static ConfigEntry<bool> getSplitWithWheelIsEnableConfig;
        private static ConfigEntry<bool> interChangePlayerItemsIsEnableConfig;
        private static ConfigEntry<bool> keepSwitchedItemIsEnableConfig;
        private static ConfigEntry<bool> moveAllItemsOfSameTypeIsEnableConfig;
        private static ConfigEntry<bool> moveQuickSeveralStackIsEnableConfig;
        private static ConfigEntry<PickupIntoHotbar> pickupIntoHotbarConfig;
        private static ConfigEntry<bool> putOneByOneClickItemIsEnableConfig;
        private static ConfigEntry<bool> putOneByOneDragItemIsEnableConfig;
        private static ConfigEntry<bool> quickMoveAtTopLeftIsEnableConfig;
        private static ConfigEntry<bool> quickMoveItemWithRightClickIsEnableConfig;
        private static ConfigEntry<bool> switchHorbarItemIsEnableConfig;

        public static bool divideStackItemIsEnable => divideStackItemIsEnableConfig.Value;
        public static bool dropItemIsEnable => dropItemIsEnableConfig.Value;
        public static bool dropOneItemOutOfInventoryIsEnable => dropOneItemOutOfInventoryIsEnableConfig.Value;
        public static bool gatherIsEnable => gatherIsEnableConfig.Value;
        public static bool getSplitWithWheelIsEnable => getSplitWithWheelIsEnableConfig.Value;
        public static bool interChangePlayerItemsIsEnable => interChangePlayerItemsIsEnableConfig.Value;
        public static bool keepSwitchedItemIsEnable => keepSwitchedItemIsEnableConfig.Value;
        public static bool moveAllItemsOfSameTypeIsEnable => moveAllItemsOfSameTypeIsEnableConfig.Value;
        public static bool moveQuickSeveralStackIsEnable => moveQuickSeveralStackIsEnableConfig.Value;
        public static PickupIntoHotbar pickupIntoHotbar => pickupIntoHotbarConfig.Value;
        public static bool putOneByOneClickItemIsEnable => putOneByOneClickItemIsEnableConfig.Value;
        public static bool putOneByOneDragItemIsEnable => putOneByOneDragItemIsEnableConfig.Value;
        public static bool quickMoveAtToLeftIsEnable => quickMoveAtTopLeftIsEnableConfig.Value;
        public static bool quickMoveItemWithRightClickIsEnable => quickMoveItemWithRightClickIsEnableConfig.Value;
        public static bool horbarSwitchItemIsEnable => switchHorbarItemIsEnableConfig.Value;
        


        //autre fonctionalité de l'inventaire
        private static ConfigEntry<bool> fixInventoryFeaturesInteractIsEnableConfig;
        private static ConfigEntry<AmountTextOneItemLeft> amountTextOneItemLeftConfig;
        private static ConfigEntry<string> favoritePriorityTargetOrderConfig;
        private static ConfigEntry<PriorityTarget> currentPriorityTargetConfig;
        public static bool fixInventoryFeaturesInteractIsEnable => fixInventoryFeaturesInteractIsEnableConfig.Value;
        public static AmountTextOneItemLeft amountTextOneItemLeft => amountTextOneItemLeftConfig.Value;
        //public static PriorityTarget[] allPriorityTargetOrder => PriorityOrderStrToList(favoritePriorityTargetOrderConfig.Value).Select(vt => vt.piority).ToArray();
        public static PriorityTarget[] farvoritePriorityTargetOrder => PriorityOrderStrToList(favoritePriorityTargetOrderConfig.Value).Where(vt => vt.enable).Select(vt => vt.piority).ToArray();
        public static PriorityTarget currentPriorityTarget
        {
            get => currentPriorityTargetConfig.Value;
            set => currentPriorityTargetConfig.Value = value;
        }

        //boutons de trie
        public static ConfigEntry<bool> sortButtonsInventoryIsEnableConfig;
        private static ConfigEntry<KeyCode> decreaseModeKeyConfig;
        private static ConfigEntry<KeyCode> multiplyModeKeyConfig;
        private static ConfigEntry<KeyCode> reloadSortConfig;
        public static bool sortButtonsInventoryIsEnable => sortButtonsInventoryIsEnableConfig.Value;
        public static KeyCode decreaseModeKey => decreaseModeKeyConfig.Value;
        public static KeyCode multiplyModeKey => multiplyModeKeyConfig.Value;
        public static KeyCode reloadSort => reloadSortConfig.Value;


        //compatibilité
        private static ConfigEntry<bool> forceItemIsEquipmentsIsEnableConfig;
        private static ConfigEntry<bool> morePlayerSlotIsEnableConfig;
        public static bool forceItemIsEquipmentsIsEnable => forceItemIsEquipmentsIsEnableConfig.Value;
        public static bool morePlayerSlotIsEnable => morePlayerSlotIsEnableConfig.Value;


        //le dernier clic utilisé
        public static Click lastClick { get; set; } = Click.None;

        //savoir si certain Mod sont présent
        public static bool augaModIsPresent = false;
        public static bool augaLiteModIsPresent = false;
        public static bool equipmentAndQuickSlotsIsPresent = false;
        public static bool storageMasterIsPresent = false;
        public static bool octoPackIsPresent = false;

        //GameObject de 'EquipmentAndQuickSlots'
        public static GameObject equipmentAndQuickSlotsGO { get; set; }
        public static InventoryGrid equipmentAndQuickSlotsGrid_instance { get; set; }

        //le joueur est arrivé
        public static bool playerHasArrived;
        #region Configs
        public static void InitConfig()
        {
            MakoModInventoryTweaks instance = MakoModInventoryTweaks.instance;
            Other(instance);
            Keys(instance);

            InventoryFeaturesWithMouse(instance);
            InventoryFeaturesOther(instance);

            SortButtonsInventory(instance);
            Weight(instance);

            Compatibility(instance);
        }

        private static void Other(MakoModInventoryTweaks instance)
        {
            //ModIsEnabled
            modIsEnabledConfig = instance.Config.Bind("Other config", "Enabled", true, "Enable this mod.");

            //NexusID
            nexusIDConfig = instance.Config.Bind("Other config", "NexusID", 2004, "Nexus mod ID for updates.");

            //Logging
            loggingConfig = instance.Config.Bind("Other config", "Logging", false, "Enable logging.");
        }

        private static void Keys(MakoModInventoryTweaks instance)
        {
            KeyCode tmp = CPCS_System.IsFrenchKeyboardLayout() ? KeyCode.A : KeyCode.Q;
            //Drop item
            dropItemKeyConfig = instance.Config.Bind("Key move item", "Drop item", tmp, "Throw item pointed by the mouse.");

            //Gather
            gatherKeyConfig = instance.Config.Bind("Key move item", "Gather stack item", KeyCode.G, "Gather items of same type.");

            //Move all items of same type
            moveAllItemsOfSameTypeKeyConfig = instance.Config.Bind("Key move item", "Move all items of same type", KeyCode.T, "Move all items of same type pointed by the mouse.");

            //Move one stack
            moveKeyConfig = instance.Config.Bind("Key move item", "Move one stack quickly", KeyCode.LeftShift, "Move one stack of item quickly.");

            //Split
            splitKeyConfig = instance.Config.Bind("Key move item", "Split stack item", KeyCode.LeftControl, "Split item stack.");

            //Toggle priority destination
            priorityTargetKeyConfig = instance.Config.Bind("Key move item", "Priority target", new KeyboardShortcut(KeyCode.LeftAlt, KeyCode.LeftControl), "Change target priority for Quick Stack inventory transfers.");

            //Delete
            deleteKeyConfig = instance.Config.Bind("Key move item", "Delete item", KeyCode.Delete, "Delete stack in cursor.");
        }

        private static void InventoryFeaturesWithMouse(MakoModInventoryTweaks instance)
        {
            //Drop item
            dropItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Drop item", true,
                "Enable : when you use the 'Drop item key' then you drop the item pointed by the mouse, and if you hold the 'Control' key it will drop the whole stack.");

            //Drop one item out of inventory
            dropOneItemOutOfInventoryIsEnableConfig = instance.Config.Bind("Inventory Features", "Drop one item out of inventory", true,
                "Enable : when you right click outside the inventory you will throw the current selected item.");

            //Drag and drop equally
            divideStackItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Drag and drop equally", true,
                "Enable : select items then drop them equally while draging and holding Left Click.");

            //Gather item
            gatherIsEnableConfig = instance.Config.Bind("Inventory Features", "Gather item", true,
                "Enable : select items then gather them in current inventory while using Gather key. Hold 'Quick move' for gather in both inventory.");

            //Get split with wheel 
            getSplitWithWheelIsEnableConfig = instance.Config.Bind("Inventory Features", "Get split with wheel", true,
                "Enable : get half stack pointed with mouse when using wheel click.");

            //Inter change player items 
            interChangePlayerItemsIsEnableConfig = instance.Config.Bind("Inventory Features", "Interchange player item", true,
                "Enable : allows items to be moved between the inventory and the hotbar and disables the throwing of items on the ground with 'Quick move'.");

            //Keep swiched item
            keepSwitchedItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Keep switched item", false,
                "Enable : when you switch items you keep new selected item in selection.");

            //Move all items of same type
            moveAllItemsOfSameTypeIsEnableConfig = instance.Config.Bind("Inventory Features", "Move all items of same type", true,
                "Enable : move all items of same type pointed by the mouse when press 'Move all items'.");

            //Move several stack quickly
            moveQuickSeveralStackIsEnableConfig = instance.Config.Bind("Inventory Features", "Move several stack quickly", true,
                "Enable : move several stack of item quickly with 'Quick move' Key and hold Left Click.");

            //Put One By One Drag Item
            putOneByOneDragItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Drag and drop one by one while holding", true,
                "Enable : select items then drop them one by one while draging and holding Right Click.");

            //Put One By One Click Item
            putOneByOneClickItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Drag and drop one by one with simple click", true,
                "Enable : select items then drop them one by one while using Right Click. If 'false', disable \"Drag and drop one by one while holding\".");
            putOneByOneClickItemIsEnableConfig.Value = putOneByOneDragItemIsEnable && putOneByOneClickItemIsEnable;

            //Quick move at top left
            quickMoveAtTopLeftIsEnableConfig = instance.Config.Bind("Inventory Features", "Quick move at top left", true,
                "Enable : when you move items quicky, it move at top left of inventory.");

            //Quick move item with right click
            quickMoveItemWithRightClickIsEnableConfig = instance.Config.Bind("Inventory Features", "Quick move item with right click", false,
                "Enable : you can move quickly items with Right Click, this disable 'use item' in inventory.");

            //Quick move item with right click
            switchHorbarItemIsEnableConfig = instance.Config.Bind("Inventory Features", "Switch hotbar item", false,
                "Enable : Switch hotbar item with slot at cursor position in inventory.");
        }

        private static void InventoryFeaturesOther(MakoModInventoryTweaks instance)
        {
            //Amount text one item left
            amountTextOneItemLeftConfig = instance.Config.Bind("Inventory Features", "Amount text one item left", AmountTextOneItemLeft.JustOne,
                "For example with wood : " +
                "\n- Set to Default : show '1/50'." +
                "\n- Set to JustOne : show '1'." +
                "\n- Set to None : no text.");

            //Pickup into Hotbar
            pickupIntoHotbarConfig = instance.Config.Bind("Inventory Features", "Pickup into Hotbar", PickupIntoHotbar.EquipmentOnly,
                "Enable : when picking up items from the ground or from a chest : \n" +
                "- EquipmentOnly : only equipment is allowed to moved in hotbar (this is the defaut config of the mod).\n" +
                "- None : no items can be moved in hotbar.\n" +
                "- AllItems : all items can be moved in hotbar (this is Valheim's defaut config).\n");

            //Fix inventory features interact
            fixInventoryFeaturesInteractIsEnableConfig = instance.Config.Bind("Inventory Features", "Fix inventory features interact",
                false, "Enable : can resolves some issues when interacting with inventory.");


            favoritePriorityTargetOrderConfig = instance.Config.Bind("Inventory Features", "Favorite priorities target order",
                string.Join(";", defaultFavoriteOrder.Select(vt => vt.piority + "," + vt.enable)),
                new ConfigDescription("Order used to loop through favorite priority targets.\n" +
                "- SameType : Sends items to the inventory containing the most items of the same type.\n" +
                "- Targeted : Sends items to the last interacted inventory.\n" +
                "- Random : Sends items to a random inventory when no other priority can be used.\n", null,
                    new ConfigurationManagerAttributes { CustomDrawer = DrawFavoritePriorityOrder, HideDefaultButton = true }
                )
            );

            currentPriorityTargetConfig = instance.Config.Bind("Inventory Features", "Current priority target selected",
                PriorityTarget.SameType_Targeted_Random, "Refers to 'Favorite priorities target order'.\n" +
                "Automatically change when you press the 'Priority target' key."
            );
        }

        private static (PriorityTarget piority, bool enable)[] defaultFavoriteOrder =
        {
            (PriorityTarget.SameType, true),
            (PriorityTarget.SameType_Targeted, true),
            (PriorityTarget.SameType_Targeted_Random, true),
            (PriorityTarget.SameType_Random, true),
            (PriorityTarget.Targeted, true),
            (PriorityTarget.Targeted_SameType, true),
            (PriorityTarget.Targeted_SameType_Random, true),
            (PriorityTarget.Targeted_Random, true)
        };
        private static List<(PriorityTarget piority, bool enable)> PriorityOrderStrToList(string str)
        {
            List<(PriorityTarget piority, bool enable)> result = new List<(PriorityTarget piority, bool enable)>();

            str.Split(';').ForEach(str_vt =>
            {
                string[] split_str_vt = str_vt.Split(',');

                PriorityTarget priority;

                if (!Enum.TryParse(split_str_vt[0], out priority))
                { return; }

                bool enable;

                if (!bool.TryParse(split_str_vt[1], out enable))
                { return; }

                result.Add((priority, enable));
            });

            return result;
        }
        private static void DrawFavoritePriorityOrder(ConfigEntryBase entry)
        {
            List<(PriorityTarget piority, bool enable)> order = PriorityOrderStrToList(entry.BoxedValue.ToString());

            foreach ((PriorityTarget piority, bool enable) vt in defaultFavoriteOrder)
            {
                if (!order.Any(order_vt => order_vt.piority == vt.piority))
                { order.Add(vt); }
            }

            bool changed = false;


            GUILayout.BeginVertical();

            GUILayout.BeginHorizontal();

            GUILayout.Space(220); // Largeur du label
            GUILayout.FlexibleSpace();
            GUI.contentColor = new Color32(255, 211, 118, 255);
            if (GUILayout.Button("Reset", GUILayout.Width(64)))
            {
                order = defaultFavoriteOrder.ToList();
                changed = true;
            }
            GUI.contentColor = Color.white;

            GUILayout.EndHorizontal();

            for (int i = 0; i < order.Count; i++)
            {
                GUILayout.BeginHorizontal();

                GUILayout.Label(order[i].piority.ToString().Replace("_", " > "), GUILayout.Width(220));

                bool previonsEnable = order[i].enable;
                order[i] = (order[i].piority, GUILayout.Toggle(previonsEnable, "Enable"));
                if (previonsEnable != order[i].enable)
                { changed = true; }

                if (GUILayout.Button("▲", GUILayout.Width(30)) && i > 0)
                {
                    (order[i - 1], order[i]) = (order[i], order[i - 1]);
                    changed = true;
                }

                if (GUILayout.Button("▼", GUILayout.Width(30)) && i < order.Count - 1)
                {
                    (order[i + 1], order[i]) = (order[i], order[i + 1]);
                    changed = true;
                }

                GUILayout.EndHorizontal();
            }
            GUILayout.Space(5);
            GUILayout.EndVertical();

            if (changed)
            { entry.BoxedValue = string.Join(";", order.Select(vt => vt.piority + "," + vt.enable)); }
        }

        private static void SortButtonsInventory(MakoModInventoryTweaks instance)
        {
            //Sort buttons inventory 
            sortButtonsInventoryIsEnableConfig = instance.Config.Bind("Sort buttons inventory", "Enabled", true,
                "Enable : show sort buttons for sort items in inventory.");

            //Decrease mode key
            decreaseModeKeyConfig = instance.Config.Bind("Sort buttons inventory", "Decrease mode key", KeyCode.LeftShift, "Decrease Filling sort mode.");

            //Multiply mode key
            multiplyModeKeyConfig = instance.Config.Bind("Sort buttons inventory", "Multiply mode key", KeyCode.LeftControl, "Increase or Decrease Filling sort mode by 10.");

            //Reload Sort
            reloadSortConfig = instance.Config.Bind("Sort buttons inventory", "Reload Sort", KeyCode.R, "Reload inventory with configurated sort.");
        }

        private static void Weight(MakoModInventoryTweaks instance)
        {
            //Weight
            weightIsEnableConfig = instance.Config.Bind("Weight", "Visible", false, "Enable : at top left corner you can see your weight without open your inventory.");

            //Round weight
            weightRoundWeightIsEnableConfig = instance.Config.Bind("Weight", "Round weight", true, "Enable : round viewable weight.");

            //More space
            weightMoreSpaceConfig = instance.Config.Bind("Weight", "More space", 10, "Add more space between weight text and last slot of hotkey Bar.");

            //Font size
            weightFontSizeConfig = instance.Config.Bind("Weight", "Font Size", -1, "Weight text size. (use '-1' for auto-size)");
            //si la taille définis n'est pas correcte
            if (weightFontSize == 0 || weightFontSize < -1)
            {
                //alors on la remet par défaut
                weightFontSizeConfig.Value = -1;
            }

            //Bold
            weightFontStyleConfig = instance.Config.Bind("Weight", "Font Style", FontStyles.Normal, "Weight text font style.");

            //Color
            weightColorConfig = instance.Config.Bind("Weight", "Color", Color.yellow, "Weight text color.");
        }

        private static void Compatibility(MakoModInventoryTweaks instance)
        {
            //Force IsItemEquipments
            forceItemIsEquipmentsIsEnableConfig = instance.Config.Bind("Compatibility", "Force IsItemEquipments", true, "Use when item added into player inventory, some mod can affect normal item placement and this can help. Disable this if some issue appear.");

            //More player slot
            morePlayerSlotIsEnableConfig = instance.Config.Bind("Compatibility", "More player slot", true, "Use another way to get slot item. Change it if some issue appear.");
        }


        public static void Reset()
        {
            //player_instance = null;
            //inventoryGui_instance = null;
            //playerInventoryGrid_instance = null;

            lastClick = Click.None;

            equipmentAndQuickSlotsGO = null;
            equipmentAndQuickSlotsGrid_instance = null;

            playerHasArrived = false;
        }
        #endregion
    }
}
