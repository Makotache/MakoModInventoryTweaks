using CPCS.Linq.Collections;
using CPCS.Linq.System;
using CPCS_UnityEngine;
using CPCS_UnityEngine.Linq.Engine;
using CPCS_UnityEngine.Linq.WorldObject;
using CPCS_UnityEngine.UI;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Xml.Linq;
using UnityEngine;
using UnityEngine.UI;
using static InventoryGrid;
using static ItemDrop;
using MakoModInventoryTweaks.Patch;
using MakoModInventoryTweaks.Patch.Valheim;
using MakoModInventoryTweaks.Patch.StorageMaster;

namespace MakoModInventoryTweaks
{
    public static class InventoryFeatures
    {
        //dépose les items avec un clic gauche
        static bool testhaveReleaseLeftClickDown = false;
        public static bool haveReleaseLeftClickDown
        {
            get => testhaveReleaseLeftClickDown;
            set
            {
                testhaveReleaseLeftClickDown = value;
                $"haveReleaseLeftClickDown => {testhaveReleaseLeftClickDown}".Log();
            }
        }

        //public static bool haveReleaseLeftClickDown { get; set; } = false;
        public static Button firstButton_QuickMoveItem;
        public static int originalStackSizeWhenLeftDrag = 0;

        //split
        //public static InventoryGrid lastSplitInventoryGrid_instance { get; set; } = null;

        //drag souris
        public static (InventoryGrid grid, Vector2i pos) lastCoordDown = new ValueTuple<InventoryGrid, Vector2i>();
        public static Vector3 last_mousePosition;
        public static bool dragMouse => !last_mousePosition.ApproximatelyCoef(Input.mousePosition, 2);

        //drop item (mc => touche A)
        public static float delayDrop = -1;

        //permet de savoir où l'on a mis des items en restant appuyer sur un click et en faisant de drag avec le bouton et sa position
        public static Dictionary<InventoryGrid, List<InventoryElement>> elementButton_dict { get; } =
            new Dictionary<InventoryGrid, List<InventoryElement>>();

        public static Dictionary<InventoryGrid, List<(Vector2i pos, Button button)>> itemDropWhenRightDrag_dict { get; } =
            new Dictionary<InventoryGrid, List<ValueTuple<Vector2i, Button>>>();
        public static Dictionary<InventoryGrid, List<(Vector2i pos, int amount, ItemData item, Button button)>> itemDropWhenLeftDrag_dict { get; } =
            new Dictionary<InventoryGrid, List<ValueTuple<Vector2i, int, ItemData, Button>>>();

        private static Inventory p_realLastInventoryDifferentInventory = null;
        private static Inventory p_lastInventoryDifferentInventory = null;
        public static Inventory lastInventoryDifferentInventory
        {
            get => p_realLastInventoryDifferentInventory;
            set
            {
                if (value != p_lastInventoryDifferentInventory)
                {
                    p_realLastInventoryDifferentInventory = p_lastInventoryDifferentInventory;
                    p_lastInventoryDifferentInventory = value;
                }
                $"p_lastInventoryDifferentInventory => {p_lastInventoryDifferentInventory?.GetName()}".LogWarn();
            }
        }

        private static bool disableBeforeAfterCheckCode = false;
        public static bool deleteMessageHasBeenShown = false;


        public static void Update()
        {
            if (Makonfigs.storageMasterIsPresent && StorageWindow_Patch.IsOpen)
            { return; }

            //reset drag clic droit
            BreforeCheckVisible();

            if (InventoryGui.IsVisible())
            {
                InterChangeItemHotbarCursor();


                //drag + click droit maintenue pour poser un item un par un
                if (Makonfigs.putOneByOneDragItemIsEnable &&
                    !ItemDropWhenRightDragIsNull() && Input.GetMouseButton(1))
                {
                    PutOneByOneDragRightClick();
                }
                //appui sur move ET maintient clic gauche
                else if (dragMouse && Makonfigs.moveQuickSeveralStackIsEnable && (
                    Input.GetKey(Makonfigs.moveKey) && Input.GetMouseButton(0) ||
                    Makonfigs.quickMoveItemWithRightClickIsEnable && Input.GetMouseButton(1)))
                {
                    MoveQuickSeveralStack();
                }


                if (!InventoryGui_MakoMod.IsNull())
                {
                    if (!DeleteItemAction(InventoryGui_MakoMod.RemoveItem))
                    {
                        if (!Input.GetMouseButton(0) && InventoryGui_MakoMod.m_dragItem.m_stack == 0)
                        {
                            InventoryGui_MakoMod.RemoveItem();
                        }
                        else if (Input.GetMouseButtonUp(0))
                        {
                            //prépare click gauche drag
                            if (!haveReleaseLeftClickDown)
                            { haveReleaseLeftClickDown = true; }
                            else
                            {
                                (InventoryGrid grid, Vector2i pos) = GetGridAndButtonPos();

                                //poser le stack dans un slot
                                if (grid != null && lastCoordDown.grid == grid && lastCoordDown.pos == pos && itemDropWhenRightDrag_dict.ContainsKey(grid))
                                {
                                    ItemData itemAt = grid.GetInventory().GetItemAt(pos);
                                    grid.m_onSelected?.Invoke(grid, itemAt, pos, Modifier.Select);
                                }
                            }
                        }
                        else if (Input.GetMouseButtonDown(0))
                        {
                            (lastCoordDown.grid, lastCoordDown.pos) = GetGridAndButtonPos();
                        }
                        else if (Makonfigs.divideStackItemIsEnable &&
                            dragMouse && haveReleaseLeftClickDown && Input.GetMouseButton(0))
                        {
                            DivideStackItem();
                        }
                        else if (Input.GetMouseButtonUp(1) && Makonfigs.dropOneItemOutOfInventoryIsEnable)
                        {
                            DropOneItemOutOfInventory();
                        }
                    }

                }//!StaticMembers.InventoryGui_MakoMod.IsNull()
                else
                {
                    deleteMessageHasBeenShown = false;

                    //reload sort
                    if (Makonfigs.sortButtonsInventoryIsEnable && Input.GetKeyDown(Makonfigs.reloadSort))
                    {
                        SortButtonInventoryRoot.Reload();
                    }
                    //split with Wheel
                    else if (Makonfigs.getSplitWithWheelIsEnable && Input.GetMouseButtonDown(2))
                    {
                        (InventoryGrid grid, ItemData item) = GetGridAndItem();
                        if (item != null)
                        {
                            InventoryGui.instance.SetupDragItem(item, grid.GetInventory(), item.m_stack / 2);
                            "GetSplitWithWheel".Log();
                        }
                    }
                    //Gather
                    else if (Makonfigs.gatherIsEnable && Input.GetKeyDown(Makonfigs.gatherKey))
                    {
                        (InventoryGrid grid, Vector2i pos) = GetGridAndButtonPos();
                        if (grid != null)
                        {
                            ItemData itemAt = grid.GetInventory().GetItemAt(pos);
                            Gather(itemAt, grid.GetInventory());
                        }
                    }
                }


                //drop item
                if (Makonfigs.dropItemIsEnable && Input.GetKey(Makonfigs.dropItemKey) && Time.time > delayDrop)
                {
                    if (delayDrop == -1)
                    {
                        //delay avant de faire une pluie de drop
                        delayDrop = Time.time + 0.666f;
                    }
                    else
                    {
                        delayDrop = Time.time + 0.1f;
                    }

                    (InventoryGrid grid, ItemData item) = GetGridAndItem();
                    if (item != null)
                    {
                        int dropAmount = 1;
                        if (Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl))
                        {
                            dropAmount = item.m_stack;
                        }

                        item.Drop(grid.GetInventory(), dropAmount);
                    }
                }

                //move all items of same type
                if (Makonfigs.moveAllItemsOfSameTypeIsEnable && Input.GetKeyDown(Makonfigs.moveAllItemsOfSameTypeKey))
                {
                    MoveAllItemsOfSameType_pre();
                }
            }//InventoryGui.IsVisible()
            else
            {
                if (!InventoryGui_MakoMod.IsNull())
                { InventoryGui_MakoMod.DisableDrag(); }
            }

            AfterCheckVisible();
        }

        public static void BreforeCheckVisible()
        {
            if (disableBeforeAfterCheckCode && !InventoryGui.IsVisible())
            { return; }
            disableBeforeAfterCheckCode = false;

            ChangePriorityTarget();
            RemoveGridFromDictionaries();

            //reset drag clic droit
            if (Input.GetMouseButtonUp(1) && HaveItemInItemDropWhenRightDrag())
            {
                RightButtonVisualDrag(false);
                ClearItemDropWhenRightDrag();
                ClearItemStackCount0();
            }
        }

        public static void AfterCheckVisible()
        {
            if (disableBeforeAfterCheckCode)
            { return; }

            //reset mc drop
            if (!Input.GetMouseButton(0) && !Input.GetMouseButton(1) && Makonfigs.dropItemIsEnable &&
                delayDrop != -1 && Input.GetKeyUp(Makonfigs.dropItemKey))
            {
                delayDrop = -1;
            }

            //reset click gauche drag
            if (Input.GetMouseButtonUp(0) && HaveItemInItemDropWhenLeftDrag())
            {
                LeftButtonVisualDrag(false);
                ClearItemDropWhenLeftDrag();
                ClearItemStackCount0();
            }

            //reset bouton drag QuickMoveItem 
            if (firstButton_QuickMoveItem != null && (Input.GetMouseButtonUp(0) || !Input.GetKey(Makonfigs.moveKey)))
            {
                firstButton_QuickMoveItem = null;
            }

            last_mousePosition = Input.mousePosition;

            if (!InventoryGui.IsVisible())
            { disableBeforeAfterCheckCode = true; }
        }

        public static void InterChangeItemHotbarCursor()
        {
            for (int i = 1; i <= 8; i++)
            { 
                if(ZInput.GetButtonDown("Hotbar" + i))
                {
                    (InventoryGrid cursorGrid, Vector2i cursorPos, ItemData curosorItem) = GetGridAndPosItem();
                    Inventory cursorInventory = cursorGrid.GetInventory();
                    Vector2i horbarPos = new Vector2i(i - 1, 0);

                    //ca ne sert a rien de faire du calcul inutile
                    if (cursorInventory.IsPlayerInstance() && horbarPos == cursorPos)
                    { return; }


                    Player local_player = Player.m_localPlayer;

                    Inventory playerInv = local_player.GetInventory();
                    ItemData hotbarItem = playerInv.GetItemAt(horbarPos);

                    if (cursorInventory != playerInv)
                    { local_player.UnequipItem(hotbarItem); }

                    if (hotbarItem != null)
                    { cursorInventory.MoveItemToThisForce(playerInv, hotbarItem, cursorPos); }

                    if (curosorItem != null)
                    { playerInv.MoveItemToThisForce(cursorInventory, curosorItem, horbarPos); }

                    return;
                }
            }
        }

        #region Clic Supplémentaire
        /// <summary>
        /// Réparti équitablement le stack sélectionné sur différents slots
        /// le surplus est remis sur le curseur
        /// </summary>
        public static void DivideStackItem()
        {
            //ItemPoseWhenRightDrag_dict => contient : position et inventaire
            //ajouter dans le dicionnaire combien d'élément il y a dans le stack (1)
            //faire aussi une ref a l'item
            //!\ la valeur du stack total d'un item peu être différent de (1)

            //inventaire de  l'item, position dans l'inventaire, le nombre d'item, l'item 

            (InventoryGrid grid, InventoryElement elementButton, Vector2i pos) = GetGridButtonAndPos();

            if (!ContainsItemDropWhenLeftDragOrNull(grid, pos))
            {
                AddItemDropWhenLeftDrag(grid, elementButton);
                LeftButtonVisualDrag(true);
                "DivideStackItem".Log();
            }
        }

        /// <summary>
        /// Drop 1 item en dehors de l'inventaire lors d'un clic droit en dehors de l'inventaire
        /// </summary>
        private static void DropOneItemOutOfInventory()
        {
            GameObject parentOfInventory = InventoryGui.instance.m_playerGrid.GetFirstParentWithName("Inventory_screen");
            UIInputHandler[] uIInputHandlers = parentOfInventory.GetComponentsInChildren<UIInputHandler>();
            Vector2 mousePos = Input.mousePosition;


            for (int i = 0; i < uIInputHandlers.Length; i++)
            {
                if (uIInputHandlers[i].MouseIsAroundOrInside(40))
                { return; }
            }
            InventoryGui_MakoMod.m_dragItem.Drop(InventoryGui_MakoMod.m_dragInventory, 1);

            "DropOneItemOutOfInventory".Log();
        }

        /// <summary>
        /// Regoupe tous les stacks d'items du même type dans l'inventaire, si QuickMoveKey est enfoncé alors prend en compte l'autre inventaire
        /// </summary>
        public static void Gather(ItemData dragItem, Inventory mainInventory)
        {
            //ItemData dragItem = InventoryGui_MakoMod.m_dragItem;
            int freeSpace = dragItem.m_shared.m_maxStackSize - dragItem.m_stack;

            if (!dragItem.m_shared.m_questItem && freeSpace > 0)
            {
                Dictionary<Inventory, List<ItemData>> originalInventory_dict = new Dictionary<Inventory, List<ItemData>>();
                Dictionary<Inventory, List<ItemData>> copyInventory_dict = new Dictionary<Inventory, List<ItemData>>();

                //Inventory mainInventory = InventoryGui_MakoMod.m_dragInventory;

                List<Inventory> inventories = new List<Inventory>();
                inventories.Add(mainInventory);

                bool useOtherInventories = Input.GetKey(Makonfigs.moveKey);

                if (useOtherInventories)
                {
                    //on ne met pas tout d'un coup, car comme ca on met en premier l'inventaire principale
                    inventories.AddRange(from kvp in itemDropWhenRightDrag_dict
                                         where kvp.Key.gameObject.activeInHierarchy && kvp.Key.GetInventory() != null && kvp.Key.GetInventory() != mainInventory
                                         select kvp.Key.GetInventory()
                    );
                }

                inventories.ForEach(inv => originalInventory_dict.Add(inv, inv.GetItemsListOfInventory()));

                //récupère tout les items du même type que "dragItem"
                originalInventory_dict.ForEach(kvp => copyInventory_dict.Add(kvp.Key, kvp.Value.
                    Where(i => i != dragItem && i.m_shared.m_name == dragItem.m_shared.m_name).ToList()));


                //is on possède des items dans les inventaires
                if (copyInventory_dict.Sum(kvp => kvp.Value.Count) > 0)
                {
                    //on trie du plus petit au plus gros stack

                    //on fais le test sur l'inventaire principal
                    if (copyInventory_dict[mainInventory].Count > 0)
                    {
                        copyInventory_dict[mainInventory].SortStackInventoryOfSameType();
                    }

                    //on fais le test sur les autres inventaires
                    if (/*useOtherInventories &&*/ copyInventory_dict.Where(kvp => kvp.Key != mainInventory).Sum(kvp => kvp.Value.Count()) > 0)
                    {
                        copyInventory_dict.
                            Where(kvp => kvp.Key != mainInventory && kvp.Value.Count > 0).
                            ForEach(kvp => kvp.Value.SortStackInventoryOfSameType());
                    }

                    //on récupère les stacks d'items qui vont être affecté par le "Gather"
                    for (int i = 0; i < copyInventory_dict.Count; i++)
                    {
                        Inventory currentInventory = copyInventory_dict.ElementAt(i).Key;
                        List<ItemData> sameItem_inInventory = copyInventory_dict[currentInventory];

                        for (int u = 0; u < sameItem_inInventory.Count; u++)
                        {
                            ItemData tmpItem = sameItem_inInventory[u];

                            //si le stack de DRAG est plein, on met a jour le nombre d'item dans le dernier stack (il reste des items dedans) 
                            if (tmpItem.m_stack > freeSpace)
                            {
                                tmpItem.m_stack -= freeSpace;
                                freeSpace = 0;
                                break;
                            }

                            freeSpace -= tmpItem.m_stack;

                            //on supprime les stacks tombé a 0
                            currentInventory.RemoveItem(tmpItem);
                        }

                        if (freeSpace == 0)
                        {
                            break;
                        }
                    }



                    dragItem.m_stack = dragItem.m_shared.m_maxStackSize - freeSpace;
                    //InventoryGui_MakoMod.DragItemAmount(dragItem.m_stack);
                    "Gather".Log();
                }
            }
        }

        /// <summary>
        /// Échange rapide les items du joueur entre la hotbar et l'inventaire
        /// </summary>
        public static void QuickMovePlayerHotBarItem(ItemData itemToMove, Vector2i pos)
        {
            if (itemToMove == null)
            { return; }

            Inventory playerInventory = Player.m_localPlayer.GetInventory();
            int width = playerInventory.GetWidth();

            void Transfert(int index_height, ref Vector2i firstPosFree)
            {
                for (int index_width = 0; index_width < width; index_width++)
                {
                    ItemData item = playerInventory.GetItemAt(index_width, index_height);
                    //si l'emplacement est libre et que l'on as pas encore enregistré d'emplacement pour le déplacement
                    if (item == null && firstPosFree == CPCS_MakoModIT.NullVector2i)
                    {
                        //alors on récupère la position
                        firstPosFree = new Vector2i(index_width, index_height);
                    }
                    //si l'item est du même type que celui que l'on veux déplacer
                    else if (item != null && item.SameItemType(itemToMove))
                    {
                        //alors on déplace en fonction de l'espace disponible

                        int freeSpace = item.m_shared.m_maxStackSize - item.m_stack;
                        //si le stack de 'itemToMove' est supérieur a l'espace disponible
                        if (freeSpace < itemToMove.m_stack)
                        {
                            //alors on déplace ce que l'on peux
                            item.m_stack = item.m_shared.m_maxStackSize;
                            itemToMove.m_stack -= freeSpace;
                        }
                        else
                        {
                            //sinon on déplace tout
                            item.m_stack += itemToMove.m_stack;
                            itemToMove.m_stack = 0;
                        }
                    }
                }//for width
            }//fin Transfert

            //avant le tranfert vérifier si il reste de la place dans l'inventaire cible afin de fais le déplacement par la suite
            //pour fais la vérification, on dois d'abord savoir si on dois scanner l'inventaire ou la hotbar
            if (pos.y == 0)
            {
                int height = playerInventory.GetHeight();
                //le premier slot dispo pour le move
                Vector2i firstPosFree = CPCS_MakoModIT.NullVector2i;

                for (int index_height = 1; index_height < height; index_height++)
                { Transfert(index_height, ref firstPosFree); }
                //for height

                //si il reste items dans le stack alors on le met dans le slot libre s'il existe
                if (itemToMove.m_stack > 0 && firstPosFree != CPCS_MakoModIT.NullVector2i)
                { itemToMove.m_gridPos = firstPosFree; }
            }
            else //pos.y != 0
            {
                //le premier slot dispo pour le move
                Vector2i firstPosFree = CPCS_MakoModIT.NullVector2i;
                for (int index_width = 0; index_width < width; index_width++)
                { Transfert(0, ref firstPosFree); }

                //si il reste items dans le stack alors on le met dans le slot libre s'il existe
                if (itemToMove.m_stack > 0 && firstPosFree != CPCS_MakoModIT.NullVector2i)
                { itemToMove.m_gridPos = firstPosFree; }
            }

            if (itemToMove.m_stack == 0 && playerInventory.ContainsItem(itemToMove))
            { playerInventory.RemoveItem(itemToMove); }

            playerInventory.Changed();

            "InterChangePlayerItem".Log();
        }


        /// <summary>
        /// déplaces tous les items du même type 
        /// Soit PlayerGrid > autreGrid
        /// Soit autreGrid > PlayerGrid
        /// Soit autre > PlayerGrid (si autreGrid fermé sinon autre > autreGrid)
        /// </summary>
        public static void MoveAllItemsOfSameType_pre()
        {
            (InventoryGrid grid, ItemData item) = GetGridAndItem();
            if (item == null)
            { return; }

            //pour éviter d'avoir un truc bizarre
            if (item.SameItemType(InventoryGui_MakoMod.m_dragItem))
            { InventoryGui_MakoMod.DisableDrag(); }

            MoveAllItemsOfSameType_main(grid, item);
        }

        public static void MoveAllItemsOfSameType_main(InventoryGrid grid, ItemData originalItem)
        {
            "MoveAllItemsOfSameType_main".LogWarn();

            Inventory originalInventory = grid.GetInventory();

            string itemName = originalItem.m_shared.m_name;

            Inventory targetInventory = GetQuickMoveTarget(originalInventory, originalItem);

            if (targetInventory == null)
            { return; }

            //on fais le tranfert
            int height = targetInventory.GetHeight();
            int width = targetInventory.GetWidth();

            List<ItemData> sameItems = grid.GetItemsListOfInventory().GetItemsOfType(itemName);
            sameItems.SortListByPos();

            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    ItemData itemAt = targetInventory.GetItemAt(x, y);
                    //si l'item est du même type que celui que l'on veux déplacer
                    if (itemAt != null && itemAt.IsSameType(itemName))
                    {
                        ItemData itemToMove = sameItems.FirstOrDefault();

                        if (itemToMove == null)
                        { break; }


                        //alors on déplace en fonction de l'espace disponible
                        int freeSpace = itemAt.m_shared.m_maxStackSize - itemAt.m_stack;

                        //si le stack de 'itemToMove' est supérieur a l'espace disponible
                        if (freeSpace < itemToMove.m_stack)
                        {
                            //alors on déplace ce que l'on peux
                            itemAt.m_stack = itemAt.m_shared.m_maxStackSize;
                            itemToMove.m_stack -= freeSpace;
                        }
                        else
                        {
                            //sinon on déplace tout
                            itemAt.m_stack += itemToMove.m_stack;

                            sameItems.Remove(itemToMove);

                            if (originalInventory.ContainsItem(itemToMove))
                            { originalInventory.RemoveItem(itemToMove); }
                        }
                    }
                }//for width
            }//for height

            for (int i = 0; i < sameItems.Count; i++)
            {
                ItemData item = sameItems[i];

                if (targetInventory.AddItem(item) && originalInventory.ContainsItem(item))
                { originalInventory.RemoveItem(item); }
            }

            originalInventory.Changed();
            targetInventory.Changed();

            "MoveAllItemsOfSameType".Log();
        }

        /// <summary>
        /// Déplace tous les items sur les quels on passe la souris dessus tout en appuyant sur Click Gauche et Modifier.Move
        /// </summary>
        public static void MoveQuickSeveralStack()
        {
            //inventaire d'origine
            (InventoryGrid grid, InventoryElement elementButton) = GetGridButton();
            //CPCS.LogWarning("InventoryFeatures.MoveQuickSeveralStack() grid => " + grid.name);

            if (elementButton != null)
            {
                Button buttonIH = elementButton.GetComponent<Button>();

                if (firstButton_QuickMoveItem != buttonIH)
                {
                    Vector2i buttonPos = grid.GetButtonPos(elementButton.gameObject);
                    ItemData item = grid.GetInventory().GetItemAt(buttonPos);

                    if (item != null)//&& grid.GetInventory().CanAddItem(item)) //il faut comparer le/les inventaires cible
                    {
                        QuickMove(grid, item);
                        "MoveQuickSeveralStack".Log();
                    }


                    if (firstButton_QuickMoveItem == null)
                    { firstButton_QuickMoveItem = buttonIH; }

                    firstButton_QuickMoveItem.SetSelectionState(SelectionState.Normal);
                }
            }
        }

        public static void QuickMove(InventoryGrid grid, ItemData item)
        {
            Player localPlayer = Player.m_localPlayer;
            if (localPlayer.IsTeleporting() || item == null)
            {
                return;
            }

            InventoryGui inventoryGui = InventoryGui.instance;
            inventoryGui.SetActiveGroup(grid.m_uiGroup, playSound: false);

            if (item.m_shared.m_questItem)
            { return; }

            Inventory inventoryOriginal = grid.GetInventory();


            Inventory inventoryTarget = InventoryFeatures.GetQuickMoveTarget(inventoryOriginal, item);

            if (inventoryTarget == null)
            { return; }

            localPlayer.RemoveEquipAction(item);
            localPlayer.UnequipItem(item);

            inventoryTarget.MoveItemToThis(inventoryOriginal, item);



            InventoryGui_MakoMod.CreateMoveItemEffect(inventoryGui);
        }

        public static void PutOneByOne(InventoryGrid to, ItemData itemTargeted, Vector2i posTargeted)
        {
            ItemData dragItem = InventoryGui_MakoMod.m_dragItem;

            bool cheatedStateChanged = dragItem.m_cheated && !Achievements.IsCheatedAtAll();

            List<ItemData> m_inventory = to.GetItemsListOfInventory();

            bool change = false;

            //on ajoute un item à l'emplacement si
            //il y a un item a l'emplacement
            //le nom de l'item correspond
            //le stack n'est pas complet

            if (itemTargeted != null && itemTargeted.m_shared.m_name == dragItem.m_shared.m_name && itemTargeted.m_stack < itemTargeted.m_shared.m_maxStackSize)
            {
                //CPCS.Log("item != null && item.m_shared.m_name == item_drag.m_shared.m_name && item.m_stack < item.m_shared.m_maxStackSize");
                itemTargeted.m_stack += 1;

                change = true;
            }
            //sinon si il n'y a pas d'item, on crée
            else if (itemTargeted == null)
            {
                //CPCS.Log("if(item == null)");
                itemTargeted = dragItem.Clone();
                itemTargeted.m_gridPos = posTargeted;
                itemTargeted.m_stack = 1;

                m_inventory.Add(itemTargeted);

                InventoryGui_MakoMod.DragItemAmount(InventoryGui_MakoMod.m_dragAmount);
                change = true;
            }

            if (change)
            {
                dragItem.m_stack -= 1;
                InventoryGui_MakoMod.m_dragAmount -= 1;

                //on n'a plus d'item
                if (dragItem.m_stack <= 0)
                {
                    //on supprime l'item de l'inventaire
                    InventoryGui_MakoMod.m_dragInventory.RemoveItem(dragItem);
                    to.GetInventory().RemoveItem(dragItem);
                }

                InventoryGui_MakoMod.m_dragInventory.Changed(true, cheatedStateChanged);
                to.GetInventory().Changed(true, cheatedStateChanged);

                //permet de palier si on fais clic droit sur le meme stack (car sinon ca duplique)
                if (InventoryGui_MakoMod.m_dragAmount == 0)
                {
                    //on enlève l'item du curseur
                    InventoryGui_MakoMod.DisableDrag();
                }


                AddItemDropWhenRightDrag(to, posTargeted);
            }
        }

        /// <summary>
        /// Dépose 1 item par 1 item avec un clic droit maintenue
        /// </summary>
        public static void PutOneByOneDragRightClick()
        {
            (InventoryGrid grid, InventoryElement elementButton, Vector2i pos) = GetGridButtonAndPos();

            //True si le dictionnaire des items posé avec un drag clic droit ne contient pas la Position du Bouton ou n'est pas null
            if (pos != CPCS_MakoModIT.NullVector2i && !itemDropWhenRightDrag_dict[grid].Any(tv => tv.pos == pos))
            {
                grid.OnRightDown(elementButton.GetComponent<UIInputHandler>());

                RightButtonVisualDrag(true);
                "PutOneByOneDragRightClick".Log();
            }
        }

        #endregion

        #region Element -> les slots
        /// <returns>La position du bouton donné</returns>
        public static Vector2i GetButtonPos(InventoryElement button)
        {
            if (button == null)
            { return CPCS_MakoModIT.NullVector2i; }

            return button.Position;
        }

        /// <summary>
        /// Retourne le bouton sur lequel est positionné la souris en fonction de la grid
        /// </summary>
        private static InventoryElement GetButton(InventoryGrid grid) =>
            GetAllButtons(grid).FirstOrDefault(vt => vt.MouseIsAroundOrInside(1));


        private static InventoryElement GetButton(InventoryGrid grid, Vector2i pos)
        {
            List<InventoryElement> elements = GetAllButtons(grid);
            lastInventoryDifferentInventory = grid.GetInventory();
            return elements.FirstOrDefault(vt => vt.Position == pos);
        }

        /// <summary>
        /// Retourne tous les boutons en fonction de la grid
        /// </summary>
        private static List<InventoryElement> GetAllButtons(InventoryGrid grid)
        {
            if (grid == null)
            { return new List<InventoryElement>(); }

            InventoryElement[] buttons = grid.GetComponentsInChildren<InventoryElement>();

            if (elementButton_dict[grid].Count != buttons.Length)
            {
                $"Fill ElementButton_dict for => {grid.name}".Log();
                buttons.ForEach(btn =>
                    elementButton_dict[grid].Add(btn)
                );
            }
            return elementButton_dict[grid];
        }

        public static void ClearItemStackCount0()
        {
            void ClearInv(InventoryGrid grid)
            {
                if (grid.GetInventory() != null)
                {
                    List<ItemData> m_inventory = grid.GetItemsListOfInventory();
                    m_inventory.Where(item => item.m_stack == 0).ToList().ForEach(item => grid.GetInventory().RemoveItem(item));
                }
            }

            itemDropWhenRightDrag_dict.ForEach(kvp => ClearInv(kvp.Key));
        }

        public static (InventoryGrid grid, Vector2i pos) GetGridAndButtonPos()
        {
            (InventoryGrid grid, InventoryElement elementButton) = GetGridButton();
            Vector2i pos = GetButtonPos(elementButton);
            return (grid, pos);
        }

        /// <summary>
        /// On récupère la grid dans lequel se trouve la souris avec le bouton associé
        /// </summary>
        public static (InventoryGrid grid, InventoryElement elementButton) GetGridButton()
        {
            if (!Makonfigs.fixInventoryFeaturesInteractIsEnable)
            {
                foreach (InventoryGrid grid in itemDropWhenRightDrag_dict.Keys)
                {
                    if (grid != null && grid.gameObject.activeInHierarchy && grid.MouseIsAroundOrInside(1))
                    {
                        InventoryElement elementButton = GetButton(grid);
                        if (elementButton != null)
                        {
                            lastInventoryDifferentInventory = grid.GetInventory();
                            return (grid, elementButton);
                        }
                    }
                }
            }

            //si le premier scan n'a pas fonctionné alors on utillise le 2 eme
            foreach (InventoryGrid grid in itemDropWhenRightDrag_dict.Keys)
            {
                if (grid != null && grid.gameObject.activeInHierarchy)
                {
                    InventoryElement elementButton = GetButton(grid);
                    if (elementButton != null)
                    {
                        lastInventoryDifferentInventory = grid.GetInventory();
                        return (grid, elementButton);
                    }
                }
            }

            //normalement on ne devrais jamais arrivé la
            return (null, null);
        }

        public static (InventoryGrid grid, Vector2i pos, ItemData item) GetGridAndPosItem()
        {
            (InventoryGrid grid, InventoryElement elementButton, ItemData item) = GetGridButtonAndItem();
            return (grid, elementButton.Position, item);
        }

        public static (InventoryGrid grid, ItemData item) GetGridAndItem()
        {
            (InventoryGrid grid, _, ItemData item) = GetGridButtonAndItem();
            return (grid, item);
        }

        public static (InventoryGrid grid, InventoryElement elementButton, ItemData item) GetGridButtonAndItem()
        {
            (InventoryGrid grid, InventoryElement elementButton) = GetGridButton();
            ItemData item = null;

            if (elementButton != null)
            { item = grid.GetInventory().GetItemAt(GetButtonPos(elementButton)); }

            return (grid, elementButton, item);
        }

        public static (InventoryGrid grid, InventoryElement elementButton, Vector2i pos) GetGridButtonAndPos()
        {
            (InventoryGrid grid, InventoryElement elementButton) = GetGridButton();

            return (grid, elementButton, GetButtonPos(elementButton));
        }

        public static void ClearDictionaries()
        {
            InventoryGrid containerGrid = itemDropWhenRightDrag_dict.FirstOrDefault(kvp => kvp.Key.name == "ContainerGrid").Key;
            if (containerGrid != null)
            { SortButtonInventoryRoot.DestroySortButtons(containerGrid); }

            itemDropWhenRightDrag_dict.Clear();
            itemDropWhenLeftDrag_dict.Clear();
            elementButton_dict.Clear();
        }

        public static void AddGridIntoDictionary(InventoryGrid gridToAdd)
        {
            if (itemDropWhenRightDrag_dict.ContainsKey(gridToAdd))
            {
                if (gridToAdd.name == "ContainerGrid")
                { SortButtonInventoryRoot.RecreateSortButtons(gridToAdd); }

                itemDropWhenRightDrag_dict[gridToAdd].Clear();
                itemDropWhenLeftDrag_dict[gridToAdd].Clear();
                elementButton_dict[gridToAdd].Clear();
            }
            else
            {
                itemDropWhenRightDrag_dict.Add(gridToAdd, new List<ValueTuple<Vector2i, Button>>());
                itemDropWhenLeftDrag_dict.Add(gridToAdd, new List<ValueTuple<Vector2i, int, ItemData, Button>>());
                elementButton_dict.Add(gridToAdd, new List<InventoryElement>());
            }
        }

        public static void RemoveGridFromDictionaries()
        {
            itemDropWhenRightDrag_dict.Remove(kvp => kvp.Key == null);
            itemDropWhenLeftDrag_dict.Remove(kvp => kvp.Key == null);
            elementButton_dict.Remove(kvp => kvp.Key == null);
        }
        #endregion

        #region Methode du dictionary pour la gestion de l'inventaire
        #region Clic Droit
        /// <summary>
        /// Vides les list des items en drag avec clic droit
        /// </summary>
        public static void ClearItemDropWhenRightDrag() =>
            itemDropWhenRightDrag_dict.ForEach(kvp => kvp.Value.Clear());

        /// <summary>
        /// On enregistre les slots qui sont affectés en fonction de la <paramref name="grid"/> et de sa <paramref name="pos"/>, on stock au passage le bouton associé
        /// </summary>
        public static void AddItemDropWhenRightDrag(InventoryGrid grid, Vector2i pos)
        {
            if (itemDropWhenRightDrag_dict[grid].Count == 0)
            { itemDropWhenRightDrag_dict.Where(kvp => kvp.Key != grid).ForEach(kvp => kvp.Value.Add((CPCS_MakoModIT.NullVector2i, null))); }

            Button btn = GetButton(grid, pos).GetComponent<Button>();
            itemDropWhenRightDrag_dict[grid].Add((pos, btn));
        }

        /// <returns>True aucun item n'a été posé avec un drag clic droit</returns>
        public static bool ItemDropWhenRightDragIsNull() =>
            CountStackItemInItemDropWhenRightDrag() == 0;

        /// <returns>True si des items sont posé avec un drag clic droit</returns>
        public static bool HaveItemInItemDropWhenRightDrag() =>
            CountStackItemInItemDropWhenRightDrag() > 0;

        /// <returns>la quantité de stack d'items posé avec un drag clic droit</returns>
        private static int CountStackItemInItemDropWhenRightDrag() =>
            itemDropWhenRightDrag_dict.Values.Sum(list => list.Where(vt => vt.pos != CPCS_MakoModIT.NullVector2i).Count());

        /// <summary>
        /// Définis le rendu des boutons des slots en fonction de <paramref name="highlightMode"/>
        /// </summary>
        public static void RightButtonVisualDrag(bool highlightMode)
        {
            for (int i = 0; i < itemDropWhenRightDrag_dict.Count; i++)
            {
                foreach ((Vector2i, Button button) vt in itemDropWhenRightDrag_dict.ElementAt(i).Value)
                {
                    if (vt.button != null)
                    { vt.button.SetSelectionState(highlightMode ? SelectionState.Highlighted : SelectionState.Normal); }
                }
            }
        }
        #endregion

        #region Clic Gauche
        /// <summary>
        /// Vides les list des items en drag avec clic gauche
        /// </summary>
        public static void ClearItemDropWhenLeftDrag()
        {
            itemDropWhenLeftDrag_dict.ForEach(kvp => kvp.Value.Clear());

            originalStackSizeWhenLeftDrag = 0;
        }

        /// <summary>
        /// On enregistre les slots qui sont affectés en fonction de la <paramref name="grid"/> et de sa <paramref name="pos"/>, on stock au passage le bouton associé
        /// </summary>
        private static void AddItemDropWhenLeftDrag(InventoryGrid grid, InventoryElement elementButton)
        {
            if (itemDropWhenLeftDrag_dict[grid].Count == 0)
            { originalStackSizeWhenLeftDrag = InventoryGui_MakoMod.m_dragItem.m_stack; }

            if (InventoryGui_MakoMod.m_dragItem.m_stack == 0 && itemDropWhenLeftDrag_dict[GetOriginalInventoryLeftGrid()][0].amount == 1)
            { return; }

            if (elementButton.Position == CPCS_MakoModIT.NullVector2i)
            { return; }

            ItemData newItem = grid.GetInventory().GetItemAt(elementButton.Position);
            //meme item (slot et inventaire) OU pas le même type d'item OU le stack est plein
            if (newItem != null && (InventoryGui_MakoMod.m_dragItem == newItem || newItem.m_shared.m_name != InventoryGui_MakoMod.m_dragItem.m_shared.m_name ||
                newItem.m_stack == newItem.m_shared.m_maxStackSize))
            { return; }

            int totalStackItem = CountStackItemInItemDropWhenLeftDrag();
            //le nombre de stack différent est égal au nombre d'item a répartir
            if (totalStackItem == originalStackSizeWhenLeftDrag)
            { return; }


            bool cheatedStateChanged = InventoryGui_MakoMod.m_dragItem.m_cheated && !Achievements.IsCheatedAtAll();

            if (newItem == null)
            {
                newItem = InventoryGui_MakoMod.m_dragItem.Clone();
                newItem.m_gridPos = elementButton.Position;
                newItem.m_stack = 0;

                List<ItemData> m_inventory = grid.GetItemsListOfInventory();

                m_inventory.Add(newItem);
            }

            if (itemDropWhenLeftDrag_dict[grid].Count == 0)
            {
                itemDropWhenLeftDrag_dict.Where(kvp => kvp.Key != grid).ForEach(kvp => kvp.Value.Add((CPCS_MakoModIT.NullVector2i, 0, null, null)));
                //itemDropWhenLeftDrag_dict[DifferentGrid(grid)].Add((CPCS.NullVector2i, 0, null, null));
            }

            Button btn = elementButton.GetComponent<Button>();
            itemDropWhenLeftDrag_dict[grid].Add((elementButton.Position, 0, newItem, btn));

            (int amount, int rest) count = GetCountItemToPutInStackLeftDrag();

            totalStackItem++;

            for (int i = 0; i < totalStackItem; i++)
            {
                (Vector2i pos, int amount, ItemData item, Button button) vt = GetValueTupleLeftDrag(i);

                int amountItem = vt.amount;
                ItemData item = vt.item;

                int orignalItemCount = item.m_stack - amountItem;
                int freeSpace = item.m_shared.m_maxStackSize - orignalItemCount;

                //on ajoute le nombre d'item dans le stack
                if (freeSpace >= count.amount)
                {
                    item.m_stack = orignalItemCount + count.amount;
                    amountItem = count.amount;
                }
                //rajouter le reste dans le curseur
                else //if(freeSpace < count.Item1)
                {
                    item.m_stack += freeSpace;
                    amountItem = freeSpace;
                    count.rest += count.amount - freeSpace;
                }

                //montant d'item ayant été ajouté
                vt.amount = amountItem;

                SetValueTupleLeftDrag(i, vt);
            }

            //quand le stack est équilibré sur plusieurs stack et que ca colle avec le nombre d'item
            //alors l'item ne s'affiche plus sur le curseur => sur minecraft
            //moi je vais le garder afficher avec 0 en compteur
            InventoryGui_MakoMod.DragItemAmount(count.rest);
            InventoryGui_MakoMod.m_dragItem.m_stack = count.rest;
            grid.GetInventory().Changed(true, cheatedStateChanged);
            //itemPoseWhenLeftDrag_dict.DebugLog();

            //le nombre de stack différent est égal au nombre d'item a répartir
            if (totalStackItem == originalStackSizeWhenLeftDrag)
            { InventoryGui_MakoMod.RemoveItem(); }
        }

        /// <returns>True si des items sont posé avec un drag clic gauche</returns>
        public static bool HaveItemInItemDropWhenLeftDrag() =>
            CountStackItemInItemDropWhenLeftDrag() > 0;


        /// <returns>True si le dictionnaire des items posé avec un drag clic gauche contient la <paramref name="pos"/> ou est null</returns>
        public static bool ContainsItemDropWhenLeftDragOrNull(InventoryGrid grid, Vector2i pos) =>
            pos == CPCS_MakoModIT.NullVector2i || itemDropWhenLeftDrag_dict[grid].Where(vt => vt.pos == pos).ToList().Count > 0;


        /// <returns>La quantité de Stack d'item lors d'un drag avec clic gauche</returns>
        public static int CountStackItemInItemDropWhenLeftDrag() =>
            itemDropWhenLeftDrag_dict.Values.Sum(list => list.Where(CPCS_MakoModIT.vector2iNullNoExist).Count());

        /// <returns>Le nombre a mettre dans chaque slots, et le reste</returns>
        public static (int, int) GetCountItemToPutInStackLeftDrag()
        {
            int itemCount = CountStackItemInItemDropWhenLeftDrag();

            int countPerStack = Mathf.FloorToInt((float)originalStackSizeWhenLeftDrag / (float)itemCount);
            int countRest = originalStackSizeWhenLeftDrag - countPerStack * itemCount;

            return (countPerStack, countRest);
        }

        /// <param name="index">Index de l'item par raport à l'ensemble du dictionnaire</param>
        /// <returns>Le value tuple contenant les informations de l'item à <paramref name="index"/> spécifié</returns>
        public static ValueTuple<Vector2i, int, ItemData, Button> GetValueTupleLeftDrag(int index)
        {
            int posSerachIndex = 0;
            foreach (List<(Vector2i pos, int, ItemData, Button)> invGrid in itemDropWhenLeftDrag_dict.Values)
            {
                //récupération de la taille max de la list d'item de la grid en enlevant la position fantome si elle existe
                int countStackInv = invGrid.Count(CPCS_MakoModIT.vector2iNullNoExist);

                //si ce que l'on cherche ce trouve dans cette liste
                if (index < posSerachIndex + countStackInv)
                {
                    //si cette liste possède une position fantome, alors on fais le décalage
                    int removeNullValue = invGrid.Count(CPCS_MakoModIT.vector2iNullExist);
                    return invGrid[index - posSerachIndex + removeNullValue];
                }
                posSerachIndex += countStackInv;
            }

            return (CPCS_MakoModIT.NullVector2i, 0, null, null);
        }

        /// <returns>Le value tuple contenant les informations de l'item à <paramref name="index"/>spécifié</returns>

        /// <summary>
        /// 
        /// </summary>
        /// <param name="index">Index de l'item par raport à l'ensemble du dictionnaire</param>
        /// <param name="value"></param>
        public static void SetValueTupleLeftDrag(int index, ValueTuple<Vector2i, int, ItemData, Button> value)
        {
            int posSerachIndex = 0;
            foreach (List<(Vector2i pos, int, ItemData, Button)> invGrid in itemDropWhenLeftDrag_dict.Values)
            {
                //récupération de la taille max de la list d'item de la grid en enlevant la position fantome si elle existe
                int countStackInv = invGrid.Count(CPCS_MakoModIT.vector2iNullNoExist);

                //si ce que l'on cherche ce trouve dans cette liste
                if (index < posSerachIndex + countStackInv)
                {
                    //si cette liste possède une position fantome, alors on fais le décalage
                    int removeNullValue = invGrid.Count(CPCS_MakoModIT.vector2iNullExist);

                    invGrid[index - posSerachIndex + removeNullValue] = value;
                    return;
                }
                posSerachIndex += countStackInv;
            }
        }

        /// <summary>
        /// Définis le rendu des boutons des slots en fonction de <paramref name="highlightMode"/>
        /// </summary>
        public static void LeftButtonVisualDrag(bool highlightMode)
        {
            for (int i = 0; i < itemDropWhenLeftDrag_dict.Count; i++)
            {
                foreach ((Vector2i, int, ItemData, Button button) vt in itemDropWhenLeftDrag_dict.ElementAt(i).Value)
                {
                    if (vt.button != null)
                    { vt.button.SetSelectionState(highlightMode ? SelectionState.Highlighted : SelectionState.Normal); }
                }
            }
        }

        /// <returns>La grid à l'origine du transfère d'item avec le drag clic gauche (ce pourquoi on utilise CPCS.NullVector2i)</returns>
        public static InventoryGrid GetOriginalInventoryLeftGrid()
        {
            foreach (KeyValuePair<InventoryGrid, List<(Vector2i pos, int, ItemData, Button)>> kvp in itemDropWhenLeftDrag_dict)
            {
                if (kvp.Value.Count > 0 && kvp.Value[0].pos != CPCS_MakoModIT.NullVector2i)
                { return kvp.Key; }
            }

            //normalement on ne devrais jamais arrivé la
            return null;
        }

        #endregion

        public static void Reset()
        {
            //lastSplitInventoryGrid_instance = null;
            originalStackSizeWhenLeftDrag = 0;

            haveReleaseLeftClickDown = false;
            firstButton_QuickMoveItem = null;

            delayDrop = -1;

            elementButton_dict.Clear();

            itemDropWhenRightDrag_dict.Clear();
            itemDropWhenLeftDrag_dict.Clear();
        }
        #endregion;

        #region methode de trie
        public static void SortListByPos(this List<ItemData> items)
        {
            items.DeepSort(new ComparatorListItemsPos());
        }

        public static void SortStackInventoryOfSameType(this List<ItemData> inventory, bool descending = false)
        {
            if (inventory == null && inventory.Count == 0)
            {
                return;
            }

            List<ItemData> result_sorted = new List<ItemData>();

            result_sorted.Add(inventory[0]);

            for (int i = 1; i < inventory.Count; i++)
            {
                ItemData itemUnSorted = inventory[i];

                for (int u = 0; u < result_sorted.Count; u++)
                {
                    ItemData itemSorted = result_sorted[u];

                    bool lstBoundReached = u + 1 == result_sorted.Count;

                    if (lstBoundReached ||
                        (itemUnSorted.m_stack <= itemSorted.m_stack) ||
                        (itemSorted.m_stack <= itemUnSorted.m_stack && itemUnSorted.m_stack < result_sorted[u + 1].m_stack))
                    {
                        if (lstBoundReached)
                        {
                            if (itemUnSorted.m_stack < itemSorted.m_stack)
                            {
                                result_sorted.Insert(u, itemUnSorted);
                            }
                            else
                            {
                                result_sorted.Add(itemUnSorted);
                            }
                        }
                        else if (itemUnSorted.m_stack <= itemSorted.m_stack)
                        {
                            result_sorted.Insert(u, itemUnSorted);
                        }
                        else
                        {
                            result_sorted.Insert(u + 1, itemUnSorted);
                        }

                        break;
                    }
                }
            }

            inventory.Clear();
            inventory.AddRange(result_sorted);

            if (descending)
            {
                inventory.Reverse();
            }
        }

        public static void GatherAllItemsOfInventory(this Inventory inventory, bool playerInventory = false)
        {
            List<ItemData> itemsInInventory = new List<ItemData>(inventory.GetItemsListOfInventory());

            itemsInInventory.RemovePlayerHotBarItem(playerInventory);

            Dictionary<string, List<ItemData>> dict = itemsInInventory.GetDictionaryOfItemsByType();

            //traitement sur chaque éléments du dictionnaire 
            for (int indexDict = 0; indexDict < dict.Count; indexDict++)
            {
                List<ItemData> items = dict.ElementAt(indexDict).Value;

                //on fais un rassemblement que si on plusieurs item du même type
                if (items.Count > 1)
                {
                    int m_maxStackSize = items[0].m_shared.m_maxStackSize;
                    //pour rassembler les items, on doit avoir plus d'un n'étant par remplis
                    if (items.Where(i => i.m_stack != m_maxStackSize).Count() > 1)
                    {
                        (int nbStack, int rest) = items.CountTotalStackOfSameItem();
                        //on replis les premiers stacks
                        items.GetRange(0, nbStack).ForEach(i => i.m_stack = m_maxStackSize);

                        //si on a un reste de stack
                        if (rest > 0)
                        {
                            //on l'ajoute dans un autre stack
                            items[nbStack].m_stack = rest;
                            //et on compte +1 le noùbre de stack traiter
                            nbStack += 1;
                        }

                        //0 -> full
                        //1 -> full
                        //2 -> semi-full
                        //3 -> vide => nbStack = 3 && indexItemToRemove = 3
                        //4 -> vide

                        //et son supprime le surplus d'item vide
                        for (int indexItemToRemove = items.Count - 1; indexItemToRemove >= nbStack; indexItemToRemove--)
                        {
                            //inventory.RemoveItem(items[indexItemToRemove]);
                            items.RemoveAt(indexItemToRemove);
                        }
                    }
                }
            }

            List<ItemData> stored = new List<ItemData>();
            dict.ForEach(kv => stored.AddRange(kv.Value));


            if (playerInventory)
            { inventory.GetItemsListOfInventory().ReplaceAll(stored, i => i.m_gridPos.y != 0); }
            else
            { inventory.GetItemsListOfInventory().ReplaceAll(stored); }
        }

        public static List<ItemData> SortOrder(InventoryGrid grid, int mode, bool sortInAscendingDirection, List<ItemData> partOfType = null)
        {
            //on utilise la liste 'partOfType' que si on a des éléments dedans
            List<ItemData> unsorted_m_inventory = new List<ItemData>(partOfType ?? grid.GetItemsListOfInventory());
            //regouper les stacks si du même item (ex 1 stack de bois de 30 et un autre de 15, on dois les fussioner pour avoir un stack de 45

            unsorted_m_inventory.RemovePlayerHotBarItem(grid.IsPlayerInstance());

            if (unsorted_m_inventory.Count == 0)
            {
                return new List<ItemData>();
            }

            Dictionary<string, List<ItemData>> inventory_dict = unsorted_m_inventory.GetDictionaryOfItemsByType();
            //on ordonne correctement les items
            inventory_dict.DeepSort(new ComparatorSortInventory(mode));

            //on ordonne la durabilité des items, utilisé pour les items non stackable
            inventory_dict.Values.ToArray().ForEach(items => items.DeepSort(new ComparatorItemsDurability()));

            //on ordonne le niveau des items, utilisé pour les items non stackable
            inventory_dict.Values.ToArray().ForEach(items => items.DeepSort(new ComparatorItemsQuality()));


            List<ItemData> stored = new List<ItemData>();
            //rangement des items
            inventory_dict.ForEach(kvp => stored.AddRange(kvp.Value));

            if (!sortInAscendingDirection)
            {
                stored.Reverse();
            }

            return stored;
        }

        #region Filling

        public static List<ItemData> FillByFilling(InventoryGrid grid, int modeFilling, Dictionary<string, List<ItemData>> inventory_dict, int rowCount, int columnCount, int freeSpace, List<string> baseStructureFilling)
        {

            //le traitement est différent pour 1 item que pour plus d'1 item
            int countType = baseStructureFilling.Distinct().Count();
            if (countType == 1)
            {
                List<ItemData> items = inventory_dict.ElementAt(0).Value;
                FillSlots(items, modeFilling, columnCount);
            }
            else
            {
                List<string> selectedMode = GenerateModesStructure(grid)[modeFilling];

                for (int row_index = 0; row_index < baseStructureFilling.Count; row_index++)
                {
                    //récupération de l'item en fonction de son nom
                    string itemName = baseStructureFilling[row_index];
                    List<ItemData> items = inventory_dict[itemName];
                    FillSlots(items, selectedMode.Count(str => str == itemName), columnCount);
                }
            }


            List<ItemData> stored = new List<ItemData>();
            //rangement des items
            inventory_dict.ForEach(kv => stored.AddRange(kv.Value));
            return stored;
        }

        private static void FillSlots(List<ItemData> items, int rowCount, int columnCount)
        {
            //pour chaque ligne
            for (int row_index = items.Count / columnCount; row_index < rowCount; row_index++)
            {
                //pour chaque colonne
                for (int column_index = items.Count - row_index * columnCount; column_index < columnCount; column_index++)
                {
                    //récuère un essemble d'item dans le quel on peux enlever 1 d'item pour l'ajouter dans un emplacement vide
                    ItemData[] itemBank = items.Where(i => i.m_stack - 1 > 0).ToArray();

                    if (itemBank.Length > 0)
                    {
                        ItemData lastItem = itemBank.Last();
                        lastItem.m_stack -= 1;

                        ItemData newItem = lastItem.Clone();
                        newItem.m_stack = 1;
                        items.Add(newItem);
                    }
                    else
                    {
                        //on génère des éléments null pour créer des emplacements vide
                        ItemData fake = items[0].Clone();
                        fake.m_stack = -1;
                        items.Add(fake);
                        //items.Add(null);
                        //break;
                    }
                }
            }
        }

        /// <summary>
        /// Génère les différentes structure de chaque 'Mode' 
        /// </summary>
        /// <returns></returns>
        public static List<List<string>> GenerateModesStructure(InventoryGrid grid)
        {
            List<List<string>> result = new List<List<string>>();
            if (!SortButtonInventory.CanUseFillingMode(grid, out Dictionary<string, List<ItemData>> inventory_dict, out int rowCount,
                out int columnCount, out int freeSpace, out List<string> baseStructureFilling))
            {
                return result;
            }

            //config 0
            result.Add(baseStructureFilling);
            //freeSpace => veux dire qu'on peux doubler les lignes autant de fois que la valeur de 'freeSpace'
            //ca veux dire aussi 'freeSpace' si >= 2 alors on peut doubler plusieurs items différents
            if (freeSpace == 0)
            {
                return result;
            }

            //le traitement est différent pour 1 item que pour plus d'1 item
            int countType = baseStructureFilling.Distinct().Count();
            if (countType == 1)
            {
                List<ItemData> items = inventory_dict.ElementAt(0).Value;
                //exemple
                //27 items
                int totalItem = items.CountTotalItem();
                //  6   = 27 / 4
                int maxForThisItem = totalItem / columnCount;
                //  6   !=   27 / 4(= 6.75)
                if (maxForThisItem != (float)totalItem / columnCount)
                {
                    //alors il y a une virgule après le nom
                    maxForThisItem++;
                }

                for (int indexRow = 0; indexRow < maxForThisItem; indexRow++)
                {
                    List<string> config = new List<string>();
                    string name = baseStructureFilling[0];
                    config.AddRange(SizeDuplicateMethod(name, indexRow + 1));
                    //on ajoute la config généré
                    result.Add(config);
                }//for
            }
            else
            {
                //key = taille du double (nombre de ligne)
                //value = le nombre de fois que le doublon est utilisé
                (int maxDoublon, int sizeCountDupicate) = GetDuplicates(baseStructureFilling.Count, freeSpace);

                int indexDecreasing = 0;
                int[] arrPrevValue = new int[baseStructureFilling.Count];
                //on défini notre tableau dans ca config initial
                //pour 10 lignes et 4 items => 7 1 1 1 
                arrPrevValue.Fill(1);
                arrPrevValue[0] = maxDoublon;

                //boucle sur toutes les possibilité
                for (int indexCountDuplicate = 0; indexCountDuplicate < sizeCountDupicate; indexCountDuplicate++)
                {
                    List<string> config = new List<string>();
                    //pour chaque type d'item
                    for (int indexItem = 0; indexItem < baseStructureFilling.Count; indexItem++)
                    {
                        string name = baseStructureFilling[indexItem];
                        //on défini le nombre de ligne a remplir
                        config.AddRange(SizeDuplicateMethod(name, arrPrevValue[indexItem]));
                    }
                    //on ajoute la config généré
                    result.Add(config);

                    if (indexCountDuplicate + 1 < sizeCountDupicate)
                    {
                        //on passe a la config suivante
                        SwitchValue(arrPrevValue, ref indexDecreasing);
                    }
                }//for

                result = result.DeepDistinct(new ComparatorListMode());


                // enlever les config où il n'y a pas assez d'item
                //pour faire plusieurs lignes
                inventory_dict.ForEach(kvp =>
                {
                    //nom de l'item a tester
                    string testedItem = kvp.Value[0].GetLocalizedName();
                    int totalItem = kvp.Value.CountTotalItem();
                    //  6   = 27 / 4
                    int maxForThisItem = totalItem / columnCount;
                    //  6   !=   27 / 4(= 6.75)
                    if (maxForThisItem != (float)totalItem / columnCount)
                    {
                        //alors il y a une virgule après le nom
                        maxForThisItem++;
                    }
                    //supprime toutes les config ayant ou le nombre de ligne est supérieur au nombre de lign possible a générer
                    //pour le type d'item spécifié
                    result.Remove(config => config.Count(str => str == testedItem) > maxForThisItem);
                });
            }//else countType > 1

            return result;
        }

        /// <summary>
        /// Créer un nombre de ligne pour un item 'name' en fonction de 'sizeCountDupicateM'
        /// </summary>
        private static List<string> SizeDuplicateMethod(string name, int sizeCountDupicate)
        {
            List<string> res = new List<string>();
            //bloucle le nombre de ligne du doublon
            for (int indexSizeDuplicate = 0; indexSizeDuplicate < sizeCountDupicate; indexSizeDuplicate++)
            {
                res.Add(name);
            }
            return res;
        }
        /// <summary>
        /// Permet de changer le nombre de ligne que l'on doit faire avec les items
        /// </summary>
        /// <param name="indexDecreasing">Index de l'item sur lequel on fait la réduction de '-1' pour le nombre de ligne</param>
        private static void SwitchValue(int[] arrSwitchValue, ref int indexDecreasing)
        {
            //exemple 1
            //indexDecreasing = 3
            //on a ca
            //5 3 1 1 3
            //et on veux ca
            //5 2 4 1 1
            //donc faire
            //5 3(-1) 1(+1 +valeurfin) 1 3(=1) => valuefin = 'le dernier nombre -1'

            //-1 pour correspondre index et taille, -1 car le max pour 'indexDecreasing' c'est l'index précédant la fin du talbeau
            //uniquement si c'est le dernier index de 'indexDecreasing '
            if (arrSwitchValue[indexDecreasing] == 1 && indexDecreasing == arrSwitchValue.Length - 2)
            {
                //récupération de la première valeur qui est > 1
                //en partant de la droite vers la gauche en ignorant l'item le plus a droite
                indexDecreasing = GetIndexOfFirstSuperiorTo1Inverse(arrSwitchValue);
                //=> indexDecreasing = 1
                arrSwitchValue[indexDecreasing] -= 1;
                //=> 5 2 1 1 3

                int endValue = arrSwitchValue[arrSwitchValue.Length - 1] - 1;
                arrSwitchValue[arrSwitchValue.Length - 1] = 1;
                //                        le 1 de base + le 1 de l'item précédant + valeurfin
                indexDecreasing++;
                arrSwitchValue[indexDecreasing] = 1 + 1 + endValue;
                //=> 5 2 4 1 1
            }


            //exemple 2
            //indexDecreasing = 2
            //on a ca
            //5 2 4 1 1
            //et on veux ca
            //5 2 3 2 1
            //puis ca
            //5 2 3 1 2


            else //if (arrSwitchValue[indexDecreasing] > 1)
            {
                arrSwitchValue[indexDecreasing] -= 1;
                //=> 5 2 3 1 1
                arrSwitchValue[indexDecreasing + 1] += 1;
                //=> 5 2 3 2 1
                //0 < 3 -2 
                //0 < 1
                if (indexDecreasing < arrSwitchValue.Length - 2)
                {
                    indexDecreasing++;
                }
                //indexDecreasing = 3
            }
        }

        /// <returns>la première valeur qui est > 1 en partant de la droite vers la gauche en ignorant l'item le plus a droite</returns>
        private static int GetIndexOfFirstSuperiorTo1Inverse(int[] arrInt)
        {
            for (int result_index = arrInt.Length - 2; result_index >= 0; result_index--)
            {
                if (arrInt[result_index] > 1)
                {
                    return result_index;
                }
            }
            return -1;
        }

        /// <returns>Retourne la valeur du 'nombre d'item - 1' pour obtenir le doublon suivant</returns>
        private static int PreviousValue(int indexItem3, int itemCount, int[] prevValArr)
        {
            int result;
            if (itemCount > 3)
            {
                int tmp = PreviousValue(indexItem3, itemCount - 1, prevValArr);
                int prevValue = prevValArr[itemCount - 3 - 1];

                result = tmp + prevValue;
                //'-3' car on a 3 items et '-1' pour l'item précédant
                prevValArr[itemCount - 3 - 1] = result;
            }
            else
            {
                result = indexItem3;
            }
            return result;
        }

        /// <returns>
        /// (maxDoublon = nombre de ligne max, sizeCountDupicate = le nombre de possibilité total)</returns>
        private static (int maxDoublon, int sizeCountDupicate) GetDuplicates(int itemCount, int freeRowCount)
        {
            //index 0 => pour 4 items
            //index 1 => pour 5 items
            //index 2 => pour 6 items
            //contient les valeurs précédante de chaque suit d'item contenant un nombre d'item inférieur a l'item voulu
            //par exemple, pour connaitre le doublon suivant le doubon '4' pour 5 item
            //on a donc 1 index a utiliser : 0 pour 4 items
            //car pour connaitre la valeur nécessaire pour le doublon suivant '4' pour 5 item
            //on a besoin de passer par la valeur précédante de 4 items
            int[] prevValArr = null;
            if (itemCount > 3)
            {
                prevValArr = new int[itemCount - 3];
                prevValArr.Fill(1);
            }

            //on se base sur cette valeur pour faire les calcules car elle s'incrémente de 1 par item que l'on traite
            //s'utilise avec 'prevValArr'
            int indexItem3 = 2;

            //le nombre de fois qu'un doublon existe
            int duplicateCount = 1;

            int result_sizeCountDupicate = 0;
            int result_maxDoublon = freeRowCount + 1;

            for (int doublon = result_maxDoublon; doublon > 0; doublon--)
            {
                //on additionne les duplicas
                result_sizeCountDupicate += duplicateCount;

                if (itemCount > 2)
                {
                    duplicateCount = PreviousValue(indexItem3, itemCount, prevValArr);
                }

                indexItem3++;
            }
            return (result_maxDoublon, result_sizeCountDupicate);
        }

        #endregion filling


        #endregion

        #region type d'item
        public static string[] GetTypesOfItems(this List<ItemData> items)
        {
            List<string> result = new List<string>();

            for (int i = 0; i < items.Count; i++)
            {
                string type = items[i].m_shared.m_name;
                if (!result.Contains(type))
                {
                    result.Add(type);
                }
            }

            return result.ToArray();
        }

        public static List<ItemData> GetItemsOfType(this List<ItemData> items, string type)
        {
            return items.Where(i => i.m_shared.m_name == type).ToList();
        }

        public static Dictionary<string, List<ItemData>> GetDictionaryOfItemsByType(this List<ItemData> items)
        {
            string[] itemTypes = items.GetTypesOfItems();
            Dictionary<string, List<ItemData>> dict_result = new Dictionary<string, List<ItemData>>();
            itemTypes.ForEach(it => dict_result.Add(it, items.GetItemsOfType(it)));

            return dict_result;
        }
        #endregion

        #region nombre d'item
        public static int CountTotalItem(this List<ItemData> items)
        {
            return items.Sum(item => item.m_stack);
        }

        public static (int nbStack, int rest) CountTotalStackOfSameItem(this List<ItemData> items)
        {
            if (items.Count == 0)
            {
                return (0, 0);
            }

            int m_maxStackSize = items[0].m_shared.m_maxStackSize;
            int countTotalItem = CountTotalItem(items);

            int nbstack = Mathf.FloorToInt(countTotalItem / m_maxStackSize);
            int rest = countTotalItem - nbstack * m_maxStackSize;

            return (nbstack, rest);
        }
        #endregion

        /// <summary>
        /// Si l'inventaire est celui du joueur, alors on ne prend pas en compte les élément de la hotBar
        /// </summary>
        /// <param name="items"></param>
        /// <param name="isPlayerInventory"></param>
        public static void RemovePlayerHotBarItem(this List<ItemData> items, bool isPlayerInventory)
        {
            if (isPlayerInventory)
            {
                items.Remove(item => item.m_gridPos.y == 0);
            }
        }

        public static void ChangePriorityTarget()
        {
            if (Makonfigs.priorityTargetKeyIsDown/*Input.GetKeyDown(Makonfigs.priorityTargetKey)*/)
            {
                PriorityTarget[] farvoritePriorityTargetOrder = Makonfigs.farvoritePriorityTargetOrder;
                int posCurrent = farvoritePriorityTargetOrder.IndexOf(Makonfigs.currentPriorityTarget);

                $"posCurrent => {posCurrent}".LogWarn();
                if (posCurrent == -1 || posCurrent == farvoritePriorityTargetOrder.Length - 1)
                {
                    Makonfigs.currentPriorityTarget = farvoritePriorityTargetOrder[0];
                    posCurrent = 1;
                }
                else
                {
                    Makonfigs.currentPriorityTarget = farvoritePriorityTargetOrder[posCurrent + 1];
                    posCurrent += 2;
                }

                Player.m_localPlayer.Message(MessageHud.MessageType.Center, Makonfigs.currentPriorityTarget.ToString().Replace("_", " > ") + $" ({posCurrent})");
            }
        }

        internal static void ForgetQuickMoveTarget()
        {
            p_lastInventoryDifferentInventory = null;
            p_realLastInventoryDifferentInventory = null;
        }

        public static Inventory GetQuickMoveTarget(Inventory originalInventory, ItemData originalItem)
        {
            "GetQuickMoveTarget".LogWarn();
            Inventory result_targetInventory;

            //si inventaire d'origine n'est pas le joueur
            //alors on le vise
            if (!originalInventory.IsPlayerInstance())
            { return Player.m_localPlayer.GetInventory(); }

            Inventory[] storage = StorageWindow_Patch.IsOpen ? StorageWindow_Patch.QuickMoveTargets().ToArray() : null;
            Inventory last = lastInventoryDifferentInventory;
            if (storage != null && !storage.Contains(last)) last = null;

            //SameType
            if (Makonfigs.currentPriorityTarget.ContainsInt16(0x_100))
            {
                result_targetInventory = GetFirstInventoryWithMostOfItemType(originalInventory, originalItem, storage);
                
                if (result_targetInventory != null)
                { return result_targetInventory; }

                //Targeted
                if (Makonfigs.currentPriorityTarget.ContainsInt16(0x_020))
                {
                    //si une interaction passé a eu lieu
                    //si le dernier inventaire n'est pas celui du joueur
                    //si on peux au moins mettre 1 item
                
                    if (last != null && !last.IsPlayerInstance() && last.CanAddItem(originalItem, 1))
                    { return last; }
                }
            }
            //Targeted
            else //if (Makonfigs.currentPriorityTarget.ContainsInt16(0x_200))
            {
                //si une interaction passé a eu lieu
                //si le dernier inventaire n'est pas celui du joueur
                //si on peux au moins mettre 1 item

                if (last != null && !last.IsPlayerInstance() && last.CanAddItem(originalItem, 1))
                { return last; }

                //SameType
                if (Makonfigs.currentPriorityTarget.ContainsInt16(0x_010))
                {
                    result_targetInventory = GetFirstInventoryWithMostOfItemType(originalInventory, originalItem, storage);

                    if (result_targetInventory != null)
                    { return result_targetInventory; }
                }
            }

            //Random
            if (Makonfigs.currentPriorityTarget.ContainsInt16(0x_005))
            {
                var targets = storage ?? itemDropWhenLeftDrag_dict.Keys.Where(grid => grid != null && grid.gameObject.activeInHierarchy).Select(grid => grid.GetInventory());
                result_targetInventory = targets.FirstOrDefault(
                    inv => inv != null && inv != originalInventory && inv != last &&
                    inv.CanAddItem(originalItem, 1));

                return result_targetInventory;
            }

            return null;
        }

        private static Inventory GetFirstInventoryWithMostOfItemType(Inventory originalInventory, ItemData originalItem, Inventory[] storage)
        {
            Inventory[] allDifferentInventories = storage ?? itemDropWhenRightDrag_dict.Keys
                .Where(grid => grid != null && grid.gameObject.activeInHierarchy).Select(grid => grid.GetInventory())
                .Where(inv => inv != null && inv != originalInventory).Distinct().ToArray();

            Inventory inventory_withMostItem = null;
            List<ItemData> best_listItem = null;
            int best_countItem = 0;

            allDifferentInventories.ForEach(inv =>
            {
                if (!inv.CanAddItem(originalItem, 1))
                { return; }

                List<ItemData> items = inv.GetAllItems();

                int tmp_count = items.Where(item => item.SameItemType(originalItem)).Sum(item => item.m_stack);


                if (tmp_count <= best_countItem)
                { return; }


                best_listItem = items;
                best_countItem = tmp_count;
                inventory_withMostItem = inv;
            });

            best_listItem?.SortListByPos();

            return inventory_withMostItem;
        }

        /// <summary>
        /// Supprime un item lors de l'appuie sur la touche de suppression
        /// </summary>
        /// <param name="deleteAction"></param>
        /// <returns>True si l'action a été fais</returns>
        public static bool DeleteItemAction(Action deleteAction)
        {
            if (Input.GetKeyDown(Makonfigs.deleteKey))
            {
                if (!deleteMessageHasBeenShown)
                {
                    deleteMessageHasBeenShown = true;
                    Player.m_localPlayer.Message(MessageHud.MessageType.Center, "Again to confirm Delete");
                }
                else
                {
                    deleteAction();
                    deleteMessageHasBeenShown = false;
                    return true;
                }
            }
            else if (Input.anyKey && !Input.GetKey(Makonfigs.deleteKey))
            { deleteMessageHasBeenShown = false; }

            return false;
        }
    }
}
