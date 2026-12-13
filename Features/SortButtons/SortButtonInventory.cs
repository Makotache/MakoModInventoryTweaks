using CPCS.Linq.System;
using CPCS.Linq.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using static ItemDrop;
using UnityEngine.UI;
using CPCS_UnityEngine.Linq.WorldObject;
using MakoModInventoryTweaks.Patch;
using MakoModInventoryTweaks.Patch.Valheim;

namespace MakoModInventoryTweaks
{
    public class SortButtonInventory : MonoBehaviour
    {
        public ButtonType buttonType { get; private set; }
        //les différentes images pour le même bouton
        private Sprite[] _sprites;
        //l'image du bouton
        private Image _imageButton;

        private InventoryGrid _inventoryGrid => _sortButtonInventoryRoot.inventoryGrid;
        private SortButtonInventoryRoot _sortButtonInventoryRoot;
        public Button button { get; private set; }
        //Type de trie
        //  -(0) alphabétique
        //  -(1) nombre d'item
        //  -(2) nombre de stack
        //Type de Remplissage
        //  -(0) ligne N°1
        //  -(1) ligne N°2
        //  etc..
        public int mode { get; private set; } = 0;
        public bool isStackFill
        {
            get => _sortButtonInventoryRoot.isStackFill;
            set
            {
                _sortButtonInventoryRoot.isStackFill = value;

                _imageButton.sprite = _sprites[isStackFill ? 0 : 1];
                _sortButtonInventoryRoot.fillingModeButton.button.interactable = !isStackFill;
            }
        }
        private bool sortInAscendingDirection
        {
            get
            { return _sortButtonInventoryRoot.sortInAscendingDirection; }
            set
            {
                transform.rotation = sortInAscendingDirection ? Quaternion.Euler(0, 0, 180) : Quaternion.Euler(0, 0, 0);
                _sortButtonInventoryRoot.sortInAscendingDirection = value;
            }
        }

        /// <summary>
        /// Initialise un bouton pour le systeme de trie
        /// </summary>
        /// <param name="buttonType">Type de bouton de trillage</param>
        /// <param name="button">La ref du bouton en question</param>
        /// <param name="sprites">Les différentes images pour le même bouton</param>
        /// <param name="sortButtonInventoryRoot">le controlleur des boutons</param>
        public void Init(ButtonType buttonType, Button button, Sprite[] sprites, SortButtonInventoryRoot sortButtonInventoryRoot)
        {
            _sortButtonInventoryRoot = sortButtonInventoryRoot;

            this.button = button;
            _sprites = sprites;
            this.buttonType = buttonType;
            if (_sprites.Length > 0)
            {
                _imageButton = button.GetComponent<Image>();
                _imageButton.sprite = _sprites[0];
            }


            if (buttonType == ButtonType.FillingMode)
            { button.interactable = false; }
        }

        private int CalculeMaxMode()
        {
            if (buttonType == ButtonType.Order)
            { return 3; }

            //buttonType.Filling
            int result = InventoryFeatures.GenerateModesStructure(_inventoryGrid).Count - 1;
            return Mathf.Clamp(result, 0 , result);
        }

        public void ResetMode() =>
            mode = 0;

        /// <summary>
        /// Ne se fais executer que par 'buttonType.FillingModeZQ' et 'buttonType.Order'
        /// </summary>
        private void ChangeMode()
        {
            //on inverse le mode si appuie sur 'Shift'
            bool decreaseIsHold = Input.GetKey(Makonfigs.decreaseModeKey);
            bool multiplyIsHold = Input.GetKey(Makonfigs.multiplyModeKey);
            int tmp = decreaseIsHold ? -1 : 1;
            tmp *= multiplyIsHold ? 10 : 1;
            mode += tmp;

            int maxMode = CalculeMaxMode();
            //on fais -1 si c'est 'buttonType.Filling' et l'inventaire du joueur
            //maxMode += _buttonType == ButtonType.Filling && _inventoryGrid.IsPlayerInstance() ? -1 : 0;

            if (mode == -1)
            { mode = maxMode; }
            //si le mode dépasse le nombre d'odre de trie
            //ou si le mode dépasse le nombre de ligne
            else if (mode > maxMode)
            { ResetMode(); }

            ("mode => " + mode).Log();
        }

        public string GetVisualName()
        {
            string result = "";
            switch (buttonType)
            {
                case ButtonType.Order:
                    string[] orderNames = new string[] { "Alphabetical", "Number of Items", "Number of Stacks", "Weight" };
                    result = orderNames[mode];
                    break;

                case ButtonType.Filling:
                    result = isStackFill ? "By Stacks" : "By Filling";
                    break;

                case ButtonType.FillingMode:
                    if (CanUseFillingMode(out int countItem))
                    { result = "Mode " + _sortButtonInventoryRoot.fillingButton.mode; }
                    else
                    {
                        if(countItem == 0)
                        { result = "There are no item"; }
                        else
                        { result = "Too many items of different types"; }
                    }
                    break;

                case ButtonType.AscendingDescending:
                    result = sortInAscendingDirection ? "Ascending" : "Descending";
                    break;
            }

            return result;
        }


        #region méthode de trie
        public void SortInventory() => SortInventory(false);
        public void SortInventory(bool reload)
        {
            ("_buttonType => " + (reload ? buttonType.ToString() : "reload")).Log();

            //avant tout on regroupe tous les items du même type
            //de cette manière on pourra partir sur de bonne base pour faires les différents système de trie
            _inventoryGrid.GetInventory().GatherAllItemsOfInventory(_inventoryGrid.IsPlayerInstance());

            if(!reload)
            {
                //action a faire en fonction du type du bouton
                switch (buttonType)
                {
                    case ButtonType.Order:
                        //on change le mode de buttonType.Order
                        ChangeMode();
                        //on change l'image en fonction du mode
                        _imageButton.sprite = _sprites[mode];
                        break;

                    case ButtonType.Filling:
                        ResetMode();
                        //on interchange le style de remplissage
                        isStackFill = !isStackFill;
                        break;

                    case ButtonType.FillingMode:
                        //on change le mode de buttonType.Filling
                        _sortButtonInventoryRoot.fillingButton.ChangeMode();
                        break;

                    case ButtonType.AscendingDescending:
                        sortInAscendingDirection = !sortInAscendingDirection;
                        break;
                }
            }

            //on met en ordre
            SortByOrder();

            if(!isStackFill)
            {
                // afficher en texte du ToolTip quand y'a trop d'item "Too many items of different types"
                FillByFilling();
            }


            _inventoryGrid.GetInventory().Changed();
            "Inventory is sorted".Log();
        }


        private void SortByOrder()
        {
            List<ItemData> stored = InventoryFeatures.SortOrder(_inventoryGrid, _sortButtonInventoryRoot.orderButton.mode, sortInAscendingDirection); ;

            Replace(stored, _inventoryGrid.IsPlayerInstance());
        }

        #region filling
        private void FillByFilling()
        {
            if (CanUseFillingMode(_inventoryGrid, out Dictionary<string, List<ItemData>> inventory_dict, out int rowCount, 
                out int columnCount, out int freeSpace, out List<string> baseStructureFilling))
            {
                int modeFilling = _sortButtonInventoryRoot.fillingButton.mode;
                List<ItemData> stored = InventoryFeatures.FillByFilling(_inventoryGrid, modeFilling, 
                    inventory_dict, rowCount, columnCount, freeSpace, baseStructureFilling);
                
                Replace(stored, _inventoryGrid.IsPlayerInstance());
            }
        }
        
        private bool CanUseFillingMode(out int baseStructureFillingCount)
        {
            bool result = CanUseFillingMode(_inventoryGrid, out Dictionary<string, List<ItemData>> inventory_dict, 
                out int rowCount, out int columnCount, out int freeSpace, out List<string> baseStructureFilling);

            baseStructureFillingCount = baseStructureFilling.Count;

            return result;
        }

        public static bool CanUseFillingMode(InventoryGrid grid, out Dictionary<string, List<ItemData>> inventory_dict, out int rowCount,
            out int columnCount, out int freeSpace, out List<string> baseStructureFilling)
        {
            bool playerInventory = grid.IsPlayerInstance();

            //Récupération de l'inventaire
            List<ItemData> m_inventory = new List<ItemData>(grid.GetItemsListOfInventory());

            //si c'est l'inventaire du joueur, on ne prend pas en compte la HotBar
            m_inventory.RemovePlayerHotBarItem(playerInventory);

            //nombre de ligne de l'inventaire
            rowCount = grid.GetHeight() - (playerInventory ? 1 : 0);
            //nombre de colonne de l'inventaire
            columnCount = grid.GetWidth();


            inventory_dict = m_inventory.GetDictionaryOfItemsByType();

            //Une liste des nom des différente ligne d'item a généré de base, prend en compte les lignes double quand la quantité d'item est élevé
            baseStructureFilling = new List<string>();
            //permet de savoir que si on dois prévoir plusieurs ligne pour un item, et du coup l'ajoute au nombre de type (qui est le nombre de ligne minimum)
            foreach (List<ItemData> items in inventory_dict.Values)
            {
                (int nbStack, int rest) = items.CountTotalStackOfSameItem();
                int totalStack = nbStack + (rest > 0 ? 1 : 0);
                baseStructureFilling.Add(items[0].m_shared.m_name);
                if (totalStack > columnCount)
                {
                    //on dois prendre une ligne de plus dans le calcule
                    baseStructureFilling.Add(items[0].m_shared.m_name);
                }
            }

            freeSpace = rowCount - baseStructureFilling.Count;

            return freeSpace >= 0 && baseStructureFilling.Count > 0;
        }
        #endregion

        /// <summary>
        /// On remet les items de l'inventaire dans leur emplacements
        /// </summary>
        private void Replace(List<ItemData> stored, bool playerInventory)
        {
            int x = 0;
            int y = playerInventory ? 1 : 0;

            int maxX = _inventoryGrid.GetInventory().GetWidth();

            for (int i = 0; i < stored.Count; i++)
            {
                ItemData item = stored[i];

                stored[i].m_gridPos = new Vector2i(x, y);

                x++;
                if (x == maxX)
                {
                    y++;
                    x = 0;
                }
            }

            stored.RemoveAll(i => i.m_stack == -1);

            if (playerInventory)
            { _inventoryGrid.GetItemsListOfInventory().ReplaceAll(stored, i => i.m_gridPos.y != 0); }
            else
            { _inventoryGrid.GetItemsListOfInventory().ReplaceAll(stored); }
        }
        #endregion
    }
}
