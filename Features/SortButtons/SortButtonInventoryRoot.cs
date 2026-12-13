using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.WorldObject;
using CPCS_UnityEngine.Linq.Engine;
using HarmonyLib;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Text;
using System.Threading.Tasks;
using UnityEngine;
using UnityEngine.UI;
using CPCS_UnityEngine.UI;
using TMPro;
using MakoModInventoryTweaks.Patch;

namespace MakoModInventoryTweaks
{
    public class SortButtonInventoryRoot : MonoBehaviour
    {
        //position de EAQS avec le mod auga
        //quand les boutons sont fermé
        public static float posX_EAQSwithAugaClose;
        //quand les boutons sont ouverts
        public static float posX_EAQSwithAugaOpen;

        //position de SortButtonInventoryRoot avec le mod auga
        //quand les boutons sont fermé
        private static float posX_SBIRwithAugaClose;
        //quand les boutons sont ouverts
        private static float posX_SBIRwithAugaOpen;

        //les grid pour soit l'inventaire du Joueur / Coffre / autre (EAQS)
        public static readonly Dictionary<InventoryGrid, SortButtonInventoryRoot> sortButtonsInGrid_dict = new Dictionary<InventoryGrid, SortButtonInventoryRoot>();
        
        /// <summary>
        /// instance du toolTip du mode
        /// </summary>
        private static GameObject toolTip_instance;

        /// <summary>
        /// texte du toolTip du mode
        /// </summary>
        private static TMP_Text textOfToolTip_instance;
        private static readonly ButtonType[] buttonType = (ButtonType[])Enum.GetValues(typeof(ButtonType));
        private static readonly GameObject makoModIT_TextToolTip = GetMakoModIT_TextToolTipGO();
        private static readonly GameObject makoModIT_SortInventoryButtons = GetMakoModIT_SortInventoryButtonsGO();

        /// <summary>
        /// permet de savoir si le bouton 'buttonType.Filling' est en mode Stack ou non
        /// </summary>
        public bool isStackFill;
        public bool sortInAscendingDirection;

        //bouton pour cacher/affichier les boutons de trillage
        public GameObject hideShowButton { get; private set; }
        //parent des boutons de trillages
        public GameObject sortButtonsInventory { get; private set; }
        //dictionnaire contenant le lien entre buttonType et le bouton associé
        public Dictionary<ButtonType, SortButtonInventory> sortButtonsInventory_dict;

        public InventoryGrid inventoryGrid { get; private set; }
        public SortButtonInventory orderButton => sortButtonsInventory_dict[ButtonType.Order];
        public SortButtonInventory fillingButton => sortButtonsInventory_dict[ButtonType.Filling];
        public SortButtonInventory fillingModeButton => sortButtonsInventory_dict[ButtonType.FillingMode];

        private void Init(InventoryGrid inventoryGrid, Dictionary<ButtonType, SortButtonInventory> sortButtonInventories, GameObject hideShowButton, GameObject sortButtonsInventory)
        {
            this.inventoryGrid = inventoryGrid;
            sortButtonsInventory_dict = sortButtonInventories;
            this.hideShowButton = hideShowButton;
            this.sortButtonsInventory = sortButtonsInventory;
            sortInAscendingDirection = true;

            ResetMode();

            sortButtonsInGrid_dict.Add(inventoryGrid, this);

            //config par défaut
            //le trie de base est part stack
            fillingButton.isStackFill = true;
        }

        private void Update()
        {
            //on fais ca uniquement dans une instance, pas besoin de faire en boucle le même code sur plusieurs
            if(inventoryGrid != null && inventoryGrid.IsPlayerInstance() && toolTip_instance != null)
            {
                //on rend visible le toolTip quand on passe la souris sur l'un des boutons et que l'on peut interagir avec
                toolTip_instance.SetActive(CanEnableToolTip(out SortButtonInventory sbi) && sbi.button.interactable);

                if (toolTip_instance.activeInHierarchy)
                {
                    Vector2 mousePos = Input.mousePosition;

                    // petit décalage sinon on ne peut pas appuyer sur les boutons
                    toolTip_instance.transform.position = new Vector2(mousePos.x + 27, mousePos.y - 50);
                    SetTextToolTip(sbi);
                }
            }
        }

        public static void Reload()
        {
            "SortButtonInventoryRoot.Reload()".LogWarn();
            InventoryGui guid_instance = InventoryGui.instance;

            InventoryGrid grid = guid_instance.IsContainerOpen() ? guid_instance.ContainerGrid : guid_instance.m_playerGrid;
            $"grid => {grid.name}".Log();

            sortButtonsInGrid_dict[grid].sortButtonsInventory_dict[ButtonType.AscendingDescending].SortInventory(true);
        }

        public void ResetMode()
        {
            sortButtonsInventory_dict[ButtonType.Order].ResetMode();
            sortButtonsInventory_dict[ButtonType.Filling].ResetMode();
        }

        private bool CanEnableToolTip(out SortButtonInventory sbi)
        {
            foreach (SortButtonInventoryRoot sbir in sortButtonsInGrid_dict.Values)
            {
                foreach (SortButtonInventory button in sbir.sortButtonsInventory_dict.Values)
                {
                    if (sbir.sortButtonsInventory.activeInHierarchy && button.MouseIsAroundOrInside(1))
                    {
                        sbi = button;
                        return true;
                    }
                }
            }
            sbi = null;
            return false;
        }

        private void SetTextToolTip(SortButtonInventory sbi)
        {
            textOfToolTip_instance.text = sbi.GetVisualName();

            RectTransform rectTransform = toolTip_instance.GetRectTransform();
            rectTransform.sizeDelta = new Vector2(textOfToolTip_instance.preferredWidth + 30, rectTransform.sizeDelta.y);
        }
        #region static

        public static void AddSortButtons(InventoryGrid grid)
        {
            if(!Makonfigs.sortButtonsInventoryIsEnable)
            { return; }
            //creation de l'instance de l'overlay du mode
            if (toolTip_instance == null)
            {
                toolTip_instance = Instantiate(makoModIT_TextToolTip, InventoryGui.instance.m_playerGrid.GetComponentInFirstParentWithName<Transform>("Inventory_screen"));
                try
                { toolTip_instance.GetComponent<Image>().sprite = toolTip_instance.Parent().transform.GetComponentInFirstChildWithName<Image>("bkg").sprite; } 
                catch //en cas de crash on met l'image de base en marron
                { toolTip_instance.GetComponent<Image>().color = CPCS_Color.ColorFromRGBA(128, 81, 32, 128); }

                //on déplace l'instance toolTip pour la mettre devant les boutons
                toolTip_instance.transform.SetAsLastSibling();

                //on tente d'utiliser la même police que le poids
                try
                {
                    textOfToolTip_instance = Instantiate(Weight.textPrefab_TMP, toolTip_instance.transform);
                    textOfToolTip_instance.name = "TextMode";
                }
                catch
                {
                    GameObject go = new GameObject("TextMode");

                    textOfToolTip_instance = go.AddComponent<TMP_Text>();
                    textOfToolTip_instance.transform.SetParent(toolTip_instance.transform);
                }
                textOfToolTip_instance.text = "TextMode";
                textOfToolTip_instance.fontSize = 15;
                textOfToolTip_instance.alignment = TextAlignmentOptions.Center;// TextAnchor.MiddleCenter; 
                textOfToolTip_instance.color = CPCS_Color.ColorFromRGB(255, 161, 61);
                //on positionne le texte correctement
                RectTransform text_rectTransform = textOfToolTip_instance.GetRectTransform();
                text_rectTransform.pivot = new Vector2(0.5f, 0.5f);
                text_rectTransform.anchorMin = new Vector2(0, 0);
                text_rectTransform.anchorMax = new Vector2(1, 1);
                text_rectTransform.anchoredPosition = new Vector2(0, 0);
                //problème : on ne peux pas cliquer a cause de la rotation, je ne sais pas pourquoi
                text_rectTransform.rotation = Quaternion.Euler(0, 0, 0);

                //textOfToolTip_instance.gameObject.SetActive(false);
                
                toolTip_instance.SetActive(false);
            }

            //creation du gameobject contenant le bouton
            //MakoModIT_SortInventoryButtons
            //  -HideShowSortInventoryButtons
            //      -PosPlayerWithoutAugaMod
            //      -PosPlayerWithAugaMod
            //      -PosContainer
            //      -SortButtonsInventory
            //          -(les 4 boutons)
            GameObject makoModInventoryButtonsRoot = Instantiate(SortButtonInventoryRoot.makoModIT_SortInventoryButtons, grid.transform.parent);
            SortButtonInventoryRoot result_sortButtonInventoryRoot = makoModInventoryButtonsRoot.AddComponent<SortButtonInventoryRoot>();

            //bouton pour afficher/cacher les boutons de trillages
            Button hideShowSortInventoryButtons = makoModInventoryButtonsRoot.GetFirstChildWithName("HideShowSortInventoryButtons").GetComponent<Button>();
            hideShowSortInventoryButtons.onClick.AddListener(delegate { SortButtonInventoryRoot.HideShowSortButtonsInventory(hideShowSortInventoryButtons.gameObject); });

            //récupération des positions pour le placement des boutons de trillages
            Transform posPlayerWithoutAugaMod = makoModInventoryButtonsRoot.GetFirstChildWithName("PosPlayerWithoutAugaMod").transform;
            Transform posPlayerWithAugaMod = makoModInventoryButtonsRoot.GetFirstChildWithName("PosPlayerWithAugaMod").transform;
            Transform posContainer = makoModInventoryButtonsRoot.GetFirstChildWithName("PosContainer").transform;

            //récupération du parent des boutons de trillages
            GameObject sortButtonsInventory = makoModInventoryButtonsRoot.GetFirstChildWithName("SortButtonsInventory");
            Button[] sortButtons = sortButtonsInventory.GetComponentsInChildren<Button>();
            Dictionary<ButtonType, SortButtonInventory> sortButtonInventories = new Dictionary<ButtonType, SortButtonInventory>();

            //configuration des boutons
            sortButtons.ForEach(button =>
            {
                SortButtonInventory sortButton = button.gameObject.AddComponent<SortButtonInventory>();

                ButtonType buttonType = SortButtonInventoryRoot.buttonType.First(st => st.ToString() == button.name);
                sortButton.Init(buttonType, button, GetSprites(buttonType), result_sortButtonInventoryRoot);

                button.onClick.AddListener(sortButton.SortInventory);
                sortButtonInventories.Add(buttonType, sortButton);
            });


            //ajout de la correspondence du bouton a l'inventoryGrid dans le dictionnaire
            result_sortButtonInventoryRoot.Init(grid, sortButtonInventories, hideShowSortInventoryButtons.gameObject, sortButtonsInventory);

            //placement de l'objet contenant les boutons
            RectTransform rectTransformGrid = (RectTransform)grid.transform;
            Vector2 gridPos = rectTransformGrid.anchoredPosition;
            Rect rectGrid = rectTransformGrid.rect;

            int pos_y = 0;
            
            //position des boutons
            if (grid.IsPlayerInstance())
            {
                if(!Makonfigs.augaModIsPresent)
                { sortButtonsInventory.GetRectTransform().anchoredPosition = posPlayerWithoutAugaMod.GetRectTransform().anchoredPosition; }
                else
                {
                    pos_y = 120;
                    if(Makonfigs.equipmentAndQuickSlotsIsPresent)
                    {
                        sortButtonsInventory.GetRectTransform().anchoredPosition = posPlayerWithAugaMod.GetRectTransform().anchoredPosition;

                        posX_SBIRwithAugaClose = gridPos.x + rectGrid.width / 2 + 35;
                        posX_SBIRwithAugaOpen = posX_SBIRwithAugaClose + 20;
                    }
                    else
                    { sortButtonsInventory.GetRectTransform().anchoredPosition = posContainer.GetRectTransform().anchoredPosition; }
                }                
            }
            else
            {
                sortButtonsInventory.GetRectTransform().anchoredPosition = posContainer.GetRectTransform().anchoredPosition;
                pos_y = 120;
            }


            //on cache les boutons pas défaut
            sortButtonsInventory.SetActive(false);

            //on positionne le ROOT
            RectTransform rectMakoModRoot = makoModInventoryButtonsRoot.GetRectTransform();
            rectMakoModRoot.anchoredPosition = new Vector2(gridPos.x + rectGrid.width / 2 + 35, gridPos.y + pos_y);
        }

        private static GameObject GetMakoModIT_SortInventoryButtonsGO() =>
            (GameObject)AssetBundleManager.LoadAsset("MakoModIT_SortInventoryButtons");

        private static GameObject GetMakoModIT_TextToolTipGO() => 
            (GameObject)AssetBundleManager.LoadAsset("MakoModIT_TextToolTip");

        private static Sprite[] GetSprites(ButtonType buttonType)
        {

            List<Sprite> result = new List<Sprite>();

            switch (buttonType)
            {
                case ButtonType.Order:
                    //alphabet
                    result.Add(AssetBundleManager.LoadSprite("a"));
                    //nombre item
                    result.Add(AssetBundleManager.LoadSprite("ni"));
                    //nombre stack
                    result.Add(AssetBundleManager.LoadSprite("ns"));
                    //poids
                    result.Add(AssetBundleManager.LoadSprite("w"));
                    break;

                case ButtonType.Filling:
                    //stack
                    result.Add(AssetBundleManager.LoadSprite("s"));
                    //fill
                    result.Add(AssetBundleManager.LoadSprite("f"));
                    break;
            }

            return result.ToArray();
        }

        public static void DestroySortButtons(InventoryGrid grid)
        {
            if (!Makonfigs.sortButtonsInventoryIsEnable)
            { return; }

            try
            {
                $"Destroy({grid.name})".Log();
                Destroy(sortButtonsInGrid_dict[grid].hideShowButton);
                sortButtonsInGrid_dict.Remove(grid);
            }
            catch
            { "Can't DestroySortButtons".Log(); }
        }

        public static void RecreateSortButtons(InventoryGrid grid)
        {
            DestroySortButtons(grid);
            AddSortButtons(grid);
        }

        public static void HideShowSortButtonsInventory(GameObject hideShowButton)
        {
            KeyValuePair<InventoryGrid, SortButtonInventoryRoot> kvp = sortButtonsInGrid_dict.First(kv => kv.Value.hideShowButton == hideShowButton);

            GameObject sortButtonsInventory = kvp.Value.sortButtonsInventory;
            bool parentIsEnable = sortButtonsInventory.activeInHierarchy;
            sortButtonsInventory.SetActive(!parentIsEnable);

            if (kvp.Key.IsPlayerInstance() && Makonfigs.equipmentAndQuickSlotsIsPresent)
            {
                if(!Makonfigs.augaModIsPresent)
                { Makonfigs.equipmentAndQuickSlotsGO.SetActive(parentIsEnable); }
                else
                {
                    float posXeaqs = parentIsEnable ? posX_EAQSwithAugaClose : posX_EAQSwithAugaOpen;
                    RectTransform rectEaqs = Makonfigs.equipmentAndQuickSlotsGO.GetRectTransform();
                    rectEaqs.anchoredPosition = new Vector2(posXeaqs, rectEaqs.anchoredPosition.y);

                    float posXsbir = parentIsEnable ? posX_SBIRwithAugaClose : posX_SBIRwithAugaOpen;
                    RectTransform rectSbir = kvp.Value.GetRectTransform();
                    rectSbir.anchoredPosition = new Vector2(posXsbir, rectSbir.anchoredPosition.y);
                }                    
            }
        }

        public static void Reset()
        {
            textOfToolTip_instance = null;
            toolTip_instance = null;

            sortButtonsInGrid_dict.Clear();
        }
        #endregion
    }

    public static class AssetBundleManager
    {
        public static AssetBundle assetBundle { get; } = GetAssetBundle();

        private static AssetBundle GetAssetBundle()
        {
            string bundleName = "invtweaksbundle";
            Assembly resourceAssembly = Assembly.GetExecutingAssembly();

            string[] arr = resourceAssembly.GetManifestResourceNames();
            //arr.ForEach(s => CPCS.Log($"s => '{s}'"));

            string pathBundleName = arr.Single(str => str.EndsWith(bundleName));
            Stream stream = resourceAssembly.GetManifestResourceStream(pathBundleName);
            return AssetBundle.LoadFromStream(stream);
        }

        public static UnityEngine.Object LoadAsset(string name) =>
            assetBundle.LoadAsset(name);

        public static Sprite LoadSprite(string name)
        {
            Texture2D texture = (Texture2D)LoadAsset(name);
            return Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), Vector2.zero);
        }
    }
}
