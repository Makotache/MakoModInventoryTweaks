using CPCS.Linq.System;
using CPCS_UnityEngine.Linq.WorldObject;
using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEngine;
using UnityEngine.UI;
using static ItemDrop;
using MakoModInventoryTweaks.Patch.Valheim;

namespace MakoModInventoryTweaks
{
    public static class Weight
    {
        //instance pour le poids
        private static GameObject hotKeyBar = null;
        private static int autoFontSize = 0;
        private static TMP_Text weightText_TMP { get; set; }
        private static Text weightText_AugaLite { get; set; }
        public static TMP_Text textPrefab_TMP { get; set; }
        public static Text textPrefab_AugaLite { get; set; }

        //taille du visuel d'un slot
        private static RectTransform hotKeyBar_rect;
        public static RectTransform element_rect;

        public static void Update()
        {
            //on met a jour la position du text du poids et sa valeur

            //on définis le text concernant le poids que si,
            //on ne l'a pas défini et que l'instance de HUD est existant
            if (weightText_TMP == null)
            {
                //LogHudHierarchy();
                InitWeight();
            }
            if (weightText_TMP != null)
            {
                if (Makonfigs.weightIsEnable)
                { UpdateWeight(); }
                else
                { weightText_TMP.gameObject.SetActive(false); }
            }
        }

        private static void InitWeight()
        {

            //récupération de l'instance du HUD
            Hud hud_instance = Hud.instance;

            //récupération de HotKeyBar
            hotKeyBar = hud_instance.GetFirstChildWithName("HotKeyBar");

            if (Makonfigs.weightIsEnable && weightText_TMP == null && hotKeyBar != null)
            {
                hotKeyBar_rect = (RectTransform)hotKeyBar.transform;

                //creation du text 
                if (Makonfigs.augaModIsPresent)
                {
                    textPrefab_TMP = hud_instance.GetFirstChildWithName("HealthTextCenter", includeInactive: true).GetComponent<TMP_Text>();    
                }
                //si pas auga
                else
                {
                    //textPrefab = hud_instance.GetComponentInFirstChildWithName<TMP_Text>("health", true, true, true);
                    TMP_Text[] childrens = hud_instance.GetComponentsInChildren<TMP_Text>();
                    foreach (TMP_Text child in childrens)
                    {
                        if (child.name.Equals("health", true, true))
                        {
                            textPrefab_TMP = child;
                            break;
                        }
                    }
                }


                GameObject tmp_weight = new GameObject("MakoModIT_Weight");

                if (Makonfigs.augaLiteModIsPresent)
                {
                    //textPrefab_AugaLite = hud_instance.GetFirstChildWithName("HealthTextCenter", includeInactive: true).GetComponent<Text>();
                    Text[] childrens = hud_instance.GetComponentsInChildren<Text>();
                    foreach (Text child in childrens)
                    {
                        //child.name.LogWarn();
                        if (child.name == "HealthTextCenter")
                        {
                            textPrefab_AugaLite = child;
                            break;
                        }
                    }

                    weightText_AugaLite = GameObject.Instantiate(textPrefab_AugaLite, hotKeyBar.transform);
                    autoFontSize = (int)textPrefab_TMP.fontSize;

                    weightText_AugaLite.supportRichText = true;
                    weightText_AugaLite.rectTransform.rotation = Quaternion.identity;
                    weightText_AugaLite.rectTransform.anchoredPosition = Vector2.zero;
                    weightText_AugaLite.alignment = TextAnchor.MiddleCenter;

                    weightText_AugaLite.horizontalOverflow = HorizontalWrapMode.Overflow;
                    weightText_AugaLite.verticalOverflow = VerticalWrapMode.Overflow;
                    weightText_AugaLite.resizeTextForBestFit = false;
                }


                weightText_TMP = GameObject.Instantiate(textPrefab_TMP, hotKeyBar.transform);
                autoFontSize = (int)textPrefab_TMP.fontSize;

                weightText_TMP.rectTransform.rotation = Quaternion.identity;
                weightText_TMP.rectTransform.anchoredPosition = Vector2.zero;
                weightText_TMP.alignment = TextAlignmentOptions.Center;

                weightText_TMP.textWrappingMode = TextWrappingModes.NoWrap;
                weightText_TMP.overflowMode = TextOverflowModes.Overflow;
                weightText_TMP.enableAutoSizing = false;


                /*return;
                //sert a remplacer la méthode lors d'un click droit sur les slots du mod 'equipmentAndQuickSlots'
                if (InventoryFeatures.itemDropWhenRightDrag_dict.Any(kvp => kvp.Key.name == "QuickSlotGrid"))
                {
                    "Replace EAQS QuickSlotGrid.m_onRightClick method".Log();
                    InventoryGrid quickSlotGrid = InventoryFeatures.itemDropWhenRightDrag_dict.First(kvp => kvp.Key.name == "QuickSlotGrid").Key;

                    quickSlotGrid.m_onRightClick = (grid, item, pos) =>
                    {
                        InventoryGui_Patch.method_OnRightClickItem.Invoke(InventoryGui.instance, grid, item, pos);
                    };
                }*/
            }
        }

        /// <summary>
        /// récupération des information de position pour le text
        /// </summary>
        private static void UpdateWeight()
        {
            float x_poids_text = 0;
            Player player_instance = Player.m_localPlayer;

            //on ne défini le texte que si l'instance est bonne
            if (player_instance != null && InventoryGui.instance.m_playerGrid != null)
            {
                //récupération de la largeur de l'emplacement des items
                float element_width = element_rect.rect.width;

                //récupération de la largeur de la hotbar
                float hotKeyBar_width = hotKeyBar_rect.rect.width;

                //on multiplie le "nombre d'espace" par la "position max" de l'item de la hotbar
                //(par "position max" on entend l'item le plus a droite)
                int pos_max_item = PosMaxItemHotbar();

                //CPCS.Log("pos_max_item => " +pos_max_item);
                //divise "HotKeyBar_width" par 2 
                //  ->car les coordonée d'origine (Vector2(0, 0)) sont au centre du panel "HotKeyBar"
                //  ->sauf si le mod "Auga" existe
                //on ajoute 45 pour le décalage du Text en lui meme
                //x_poids_text = (pos_max_item * (element_width + 5)) - (StaticMembers.augaModIsPresent ? 0 : hotKeyBar_width / 2) + 45;
                x_poids_text = Makonfigs.weightMoreSpace + (pos_max_item * (element_width + 5)) - (hotKeyBar_width / 2) + 45;

                //on cache le texte que si l'inventaire est ouvert et que l'index max de la hotbar est 8
                // on repositione le texte si on a PAS
                // ouvert l'inventaire et
                if (!InventoryGui.IsVisible())
                {
                    float maxWeight = player_instance.GetMaxCarryWeight();
                    player_instance.GetInventory().UpdateTotalWeight();

                    //récupération du poids total
                    float currentWeight = player_instance.GetInventory().GetTotalWeight();

                    if (Makonfigs.weightRoundWeightIsEnable)
                    {
                        maxWeight = Mathf.CeilToInt(maxWeight);
                        currentWeight = Mathf.CeilToInt(currentWeight);
                    }
                    else
                    {
                        maxWeight = (float)Math.Round(maxWeight, 2);
                        currentWeight = (float)Math.Round(currentWeight, 2);
                    }

                    string weight_text;
                    //on fait clignoter le poids si sa valeur dépasse le poids max
                    if (currentWeight > maxWeight)
                    {
                        if (Mathf.Sin(Time.time * 10f) > 0f)
                        {
                            weight_text = "<color=red>" + currentWeight + "</color>/" + maxWeight;
                        }
                        else
                        {
                            weight_text = currentWeight + "/" + maxWeight;
                        }
                    }
                    else
                    {
                        weight_text = currentWeight + "/" + maxWeight;
                    }

                    int fontSize = Makonfigs.weightFontSize > 0 ? Makonfigs.weightFontSize : autoFontSize;
                    if (Makonfigs.augaLiteModIsPresent)
                    {
                        weightText_AugaLite.color = Makonfigs.weightColor;
                        weightText_AugaLite.fontStyle = FontStyle.Normal;
                        weightText_AugaLite.fontSize = fontSize;

                        weightText_AugaLite.text = weight_text;

                        weightText_AugaLite.gameObject.SetActive(true);                    
                    }

                    weightText_TMP.color = Makonfigs.weightColor;
                    weightText_TMP.fontStyle = Makonfigs.weightFontStyle;
                    weightText_TMP.fontSizeMin = fontSize;
                    weightText_TMP.fontSizeMax = fontSize;
                    weightText_TMP.fontSize = fontSize;

                    weightText_TMP.text = weight_text;

                    weightText_TMP.gameObject.SetActive(weightText_AugaLite == null);
                }
                else // on cache donc le texte
                {
                    if (Makonfigs.augaLiteModIsPresent)
                    { weightText_AugaLite.gameObject.SetActive(false); }
                    else
                    { weightText_TMP.gameObject.SetActive(false); }
                }
            }

            if (Makonfigs.augaLiteModIsPresent)
            { weightText_AugaLite.rectTransform.anchoredPosition = new Vector2(x_poids_text, 0); }
            else
            { weightText_TMP.rectTransform.anchoredPosition = new Vector2(x_poids_text, 0);}
        }

        /// <summary>
        /// récupération de la position max dans la hotbar
        /// </summary>
        private static int PosMaxItemHotbar()
        {
            int result = 0;
            bool au_moins_un_item = false;

            List<ItemData> m_items = new List<ItemData>();
            Player.m_localPlayer.GetInventory().GetBoundItems(m_items);

            foreach (ItemData item in m_items)
            {
                if (item.m_gridPos.x >= result)
                {
                    result = item.m_gridPos.x;
                    au_moins_un_item = true;
                }
            }

            if (au_moins_un_item)
            {
                result++;
            }

            return result;
        }

        public static void Reset()
        {
            hotKeyBar = null;
            autoFontSize = 0;
            weightText_TMP = null;
            textPrefab_TMP = null;
            weightText_AugaLite = null;
            textPrefab_AugaLite = null;
            element_rect = null;
            hotKeyBar_rect = null;
        }

        private static bool alreadyLoggedHierarchy = true;
        private static void LogHudHierarchy()
        {
            if (Hud.instance != null && alreadyLoggedHierarchy)
            {
                Hud.instance.GetAllHierarchy().ToString().LogWarn();
                alreadyLoggedHierarchy = false;
            }
        }

        public static void Disable()
        {
            if (weightText_TMP != null)
            {
                weightText_TMP.gameObject.SetActive(false);
            }

            if (weightText_AugaLite != null)
            {
                weightText_AugaLite.gameObject.SetActive(false);
            }
        }
    }
}
